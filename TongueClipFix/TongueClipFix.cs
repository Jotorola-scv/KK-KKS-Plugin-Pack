// Tongue Clip Fix
// Tongue-out mouth shapes (舌ペロ 20, 舌出し口開け 24 "Tongue Out", or any pattern whose tongue shape sticks out of
// the mouth on this head) are blended linearly by every source: the game's mouth pattern change, MMDD morphs
// such as ぺろっ (written through KKPE), and KKPE / Timeline blendshape keys. Face and tongue then move together,
// and on many head mods the tongue reaches past the lips before they have opened and pokes through the lower lip
// and chin.
//
// After the game, KKPE (and so MMDD) and KKPE Canine Link have written the mouth weights for the frame, this plugin
// reads how far the tongue-out shapes are on (p, 0..1). While p is between 0 and 1 it re-times them:
//   - the face, teeth, fangs and nose line reach the tongue-out shape early (by p = Mouth lead),
//   - the mouth is held at least "Extra mouth open" of the head's own あ 大 shape while the tongue passes the lips,
//   - the tongue itself only moves from p = Tongue start to 1.
// Going back (p falling) runs the same curve, so the tongue goes in before the mouth closes. At p = 0 or 1, and on
// heads without a tongue-out shape, nothing is changed. Blends of the game's own mouth change into or out of a
// tongue-out pattern also get a longer blend time so the motion can be seen.
//
// MMDD and KKPE also add mouth shapes on top of each other (あ 100% + え 50%). The game never does: its pattern weights
// always sum to 1. The tongue then moves by both shapes at once and goes through the lower lip even though neither shape
// sticks out. So every frame the tongue's ordinary shapes are scaled down to a sum of at most 1 (Tongue stack limit),
// minus whatever the tongue-out shapes already use.
using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using FBSAssist;
using HarmonyLib;
using UnityEngine;

namespace TongueClipFix
{
    [BepInPlugin(GUID, PluginName, Version)]
    public class TongueClipFixPlugin : BaseUnityPlugin
    {
        public const string GUID = "jotorola.tongueclipfix";
        public const string PluginName = "Tongue Clip Fix";
        public const string Version = "1.2.0";
        internal const string KKPEGuid = "com.joan6694.kkplugins.kkpe";
        internal const string CanineLinkGuid = "jotorola.kkpecaninelink";

        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<float> TransitionTime;
        internal static ConfigEntry<float> MouthLead;
        internal static ConfigEntry<float> TongueStart;
        internal static ConfigEntry<float> ExtraOpen;
        internal static ConfigEntry<int> ExtraOpenPattern;
        internal static ConfigEntry<bool> LimitStack;
        internal static ConfigEntry<float> StackLimit;
        internal static BepInEx.Logging.ManualLogSource Log;

        private void Awake()
        {
            Log = Logger;
            Enabled = Config.Bind("General", "Enabled", true,
                "While a tongue-out shape is partly on (game mouth change, MMDD morph, KKPE / Timeline key), open the mouth first and bring the tongue out last, so it does not poke through the lips.");
            TransitionTime = Config.Bind("General", "Transition time", 0.3f,
                new ConfigDescription("Seconds the game's own mouth pattern change takes when it goes into or out of a tongue-out pattern. The game uses 0.15 for every mouth change; other changes keep 0.15.",
                    new AcceptableValueRange<float>(0.05f, 2f)));
            MouthLead = Config.Bind("Timing", "Mouth lead", 0.5f,
                new ConfigDescription("Tongue-out progress at which the face, teeth and fangs are already fully in the tongue-out shape.",
                    new AcceptableValueRange<float>(0.1f, 1f)));
            TongueStart = Config.Bind("Timing", "Tongue start", 0.45f,
                new ConfigDescription("Tongue-out progress at which the tongue starts to come out (it is fully out at 1).",
                    new AcceptableValueRange<float>(0f, 0.9f)));
            ExtraOpen = Config.Bind("Timing", "Extra mouth open", 0.6f,
                new ConfigDescription("Minimum opening (weight of the head's own open-mouth shape) held while the tongue passes the lips. 0 = off.",
                    new AcceptableValueRange<float>(0f, 1f)));
            ExtraOpenPattern = Config.Bind("Timing", "Extra open pattern", 26,
                new ConfigDescription("Mouth pattern whose open shape is used for the extra opening (26 = あ 大).",
                    new AcceptableValueRange<int>(0, 60)));
            LimitStack = Config.Bind("Stacking", "Limit stacked tongue shapes", true,
                "When several mouth shapes are added together (MMDD あ + え, KKPE), keep the tongue from moving by all of them at once and going through the lower lip. The face is not changed.");
            StackLimit = Config.Bind("Stacking", "Tongue stack limit", 1f,
                new ConfigDescription("Largest total weight of the tongue's mouth shapes. 1 = the same as one full mouth shape, which is all the game itself ever uses.",
                    new AcceptableValueRange<float>(0.5f, 2f)));
            var harmony = Harmony.CreateAndPatchAll(typeof(Hooks), GUID);
            // KK: ChangeFace(Dictionary<int, float>, bool); KKS: ChangeFace(bool). Both have a "blend" parameter.
            harmony.Patch(AccessTools.Method(typeof(FBSBase), "ChangeFace"),
                postfix: new HarmonyMethod(typeof(Hooks), nameof(Hooks.ChangeFacePostfix)));
        }
    }

    internal static class Hooks
    {
        private const float GameBlendTime = 0.15f;

        private static readonly AccessTools.FieldRef<FBSBase, Dictionary<int, float>> BackFace =
            AccessTools.FieldRefAccess<FBSBase, Dictionary<int, float>>("dictBackFace");
        private static readonly AccessTools.FieldRef<FBSBase, Dictionary<int, float>> NowFace =
            AccessTools.FieldRefAccess<FBSBase, Dictionary<int, float>>("dictNowFace");
        private static readonly AccessTools.FieldRef<FBSBase, TimeProgressCtrl> BlendTime =
            AccessTools.FieldRefAccess<FBSBase, TimeProgressCtrl>("blendTimeCtrl");

        private sealed class HeadInfo
        {
            public FBSTargetInfo[] Targets;
            public Mesh TongueMesh;
            public int TongueTarget = -1;
            public bool[] IsTongueOut;       // per mouth pattern
            public int[] OutPatterns;        // patterns with IsTongueOut
            public bool[] IsOrdinary;        // per tongue blend shape: moves the tongue and is not a tongue-out shape
            public bool[] UseOpen;           // per entry of OutPatterns: the tongue-out shape is the pattern's Open (else Close)
        }

        private static readonly Dictionary<FBSBase, HeadInfo> Cache = new Dictionary<FBSBase, HeadInfo>();
        private static float[] progress = new float[8];
        private static bool loggedFallback;
        private static bool failed;

        // Patched in Awake. The game's mouth change: give blends into or out of a tongue-out pattern a longer time;
        // every other mouth change keeps 0.15 s.
        internal static void ChangeFacePostfix(FBSBase __instance, bool blend)
        {
            if (!(__instance is FBSCtrlMouth)) return;
            var timer = BlendTime(__instance);
            if (timer == null || !blend || timer.GetProgressRate() >= 1f) return;
            bool tongue = false;
            if (TongueClipFixPlugin.Enabled.Value)
            {
                var info = GetInfo(__instance);
                if (info != null)
                {
                    float d = TongueAmount(info, NowFace(__instance)) - TongueAmount(info, BackFace(__instance));
                    tongue = Mathf.Abs(d) > 0.5f;
                }
            }
            timer.SetProgressTime(tongue ? TongueClipFixPlugin.TransitionTime.Value : GameBlendTime);
        }

        // Runs after the game (FBS), KKPE's blendshape overrides (which MMDD blend morphs and Timeline also use)
        // and KKPE Canine Link have written this frame's weights.
        [HarmonyPostfix]
        [HarmonyPriority(Priority.Last)]
        [HarmonyAfter(TongueClipFixPlugin.KKPEGuid, TongueClipFixPlugin.CanineLinkGuid)]
        [HarmonyPatch(typeof(FaceBlendShape), "LateUpdate")]
        private static void FaceLateUpdatePostfix(FaceBlendShape __instance)
        {
            if (!TongueClipFixPlugin.Enabled.Value || failed) return;
            var mouth = __instance.MouthCtrl;
            if (mouth == null) return;
            try
            {
                Apply(mouth);
            }
            catch (Exception e)
            {
                TongueClipFixPlugin.Log.LogError("Disabled for this session: " + e);
                failed = true;
            }
        }

        private static void Apply(FBSBase mouth)
        {
            var info = GetInfo(mouth);
            if (info == null) return;
            var tongueSmr = info.Targets[info.TongueTarget].GetSkinnedMeshRenderer();
            if (tongueSmr == null) return;
            float tongueOut = info.OutPatterns.Length > 0 ? RetimeTongueOut(info, tongueSmr) : 0f;
            if (TongueClipFixPlugin.LimitStack.Value) LimitStacked(info, tongueSmr, tongueOut);
        }

        // Scale the ordinary tongue shapes so that, with the tongue-out shapes, they do not exceed the limit.
        private static void LimitStacked(HeadInfo info, SkinnedMeshRenderer tongueSmr, float tongueOut)
        {
            var ordinary = info.IsOrdinary;
            float sum = 0f;
            for (int s = 0; s < ordinary.Length; s++)
            {
                if (!ordinary[s]) continue;
                float w = tongueSmr.GetBlendShapeWeight(s);
                if (w > 0f) sum += w;
            }
            float limit = Mathf.Max(0f, TongueClipFixPlugin.StackLimit.Value - tongueOut) * 100f;
            if (sum <= limit + 0.1f) return;
            float scale = limit / sum;
            for (int s = 0; s < ordinary.Length; s++)
            {
                if (!ordinary[s]) continue;
                float w = tongueSmr.GetBlendShapeWeight(s);
                if (w > 0f) tongueSmr.SetBlendShapeWeight(s, w * scale);
            }
        }

        // Returns how far the tongue is out after the re-timing (0..1).
        private static float RetimeTongueOut(HeadInfo info, SkinnedMeshRenderer tongueSmr)
        {
            var targets = info.Targets;
            var tonguePtn = targets[info.TongueTarget].PtnSet;
            int tongueCount = info.TongueMesh.blendShapeCount;

            // How far each tongue-out shape is on.
            int n = info.OutPatterns.Length;
            if (progress.Length < n) progress = new float[n];
            float total = 0f;
            for (int i = 0; i < n; i++)
            {
                int s = ShapeOf(tonguePtn[info.OutPatterns[i]], info.UseOpen[i]);
                float w = s >= 0 && s < tongueCount ? Mathf.Clamp01(tongueSmr.GetBlendShapeWeight(s) / 100f) : 0f;
                // Two patterns can share one tongue shape; count it once.
                for (int j = 0; j < i; j++)
                {
                    if (ShapeOf(tonguePtn[info.OutPatterns[j]], info.UseOpen[j]) == s) { w = 0f; break; }
                }
                progress[i] = w;
                total += w;
            }
            if (total <= 0.002f || total >= 0.998f) return Mathf.Clamp01(total);

            float lead = TongueClipFixPlugin.MouthLead.Value;
            float tongue = SmoothStep(Mathf.Min(TongueClipFixPlugin.TongueStart.Value, 0.95f), 1f, total);
            float face = SmoothStep(0f, lead, total);
            float extra = TongueClipFixPlugin.ExtraOpen.Value * SmoothStep(0f, lead, total) * (1f - SmoothStep(0.85f, 1f, total));
            int extraPtn = TongueClipFixPlugin.ExtraOpenPattern.Value;

            // Tongue: scale the tongue-out shapes down to the delayed curve.
            float scale = tongue / total;
            for (int i = 0; i < n; i++)
            {
                if (progress[i] <= 0f) continue;
                int s = ShapeOf(tonguePtn[info.OutPatterns[i]], info.UseOpen[i]);
                tongueSmr.SetBlendShapeWeight(s, progress[i] * scale * 100f);
            }

            // Face, teeth, fangs, nose line: at least the leading curve, and held open while the tongue passes the lips.
            for (int t = 0; t < targets.Length; t++)
            {
                if (t == info.TongueTarget) continue;
                var ptn = targets[t].PtnSet;
                var smr = targets[t].GetSkinnedMeshRenderer();
                if (ptn == null || smr == null || smr.sharedMesh == null) continue;
                int count = smr.sharedMesh.blendShapeCount;
                for (int i = 0; i < n; i++)
                {
                    if (progress[i] <= 0f || info.OutPatterns[i] >= ptn.Length) continue;
                    int s = ShapeOf(ptn[info.OutPatterns[i]], info.UseOpen[i]);
                    if (s < 0 || s >= count) continue;
                    float want = face * (progress[i] / total) * 100f;
                    if (smr.GetBlendShapeWeight(s) < want) smr.SetBlendShapeWeight(s, want);
                }
                if (extra > 0f && extraPtn < ptn.Length)
                {
                    int s = ptn[extraPtn].Open;
                    if (s >= 0 && s < count && smr.GetBlendShapeWeight(s) < extra * 100f) smr.SetBlendShapeWeight(s, extra * 100f);
                }
            }
            return tongue;
        }

        private static int ShapeOf(FBSTargetInfo.CloseOpen ptn, bool open)
        {
            return open ? ptn.Open : ptn.Close;
        }

        private static float SmoothStep(float e0, float e1, float x)
        {
            if (e1 <= e0) return x >= e1 ? 1f : 0f;
            x = Mathf.Clamp01((x - e0) / (e1 - e0));
            return x * x * (3f - 2f * x);
        }

        private static float TongueAmount(HeadInfo info, Dictionary<int, float> face)
        {
            float sum = 0f;
            foreach (var kv in face)
            {
                if (kv.Key >= 0 && kv.Key < info.IsTongueOut.Length && info.IsTongueOut[kv.Key]) sum += kv.Value;
            }
            return sum;
        }

        private static HeadInfo GetInfo(FBSBase fbs)
        {
            HeadInfo info;
            if (Cache.TryGetValue(fbs, out info))
            {
                if (info.Targets == fbs.FBSTarget && (info.TongueTarget < 0 || TongueMeshOf(info) == info.TongueMesh))
                    return info.TongueTarget < 0 ? null : info;
            }
            if (Cache.Count > 64) Prune();
            info = Build(fbs);
            Cache[fbs] = info;
            return info.TongueTarget < 0 ? null : info;
        }

        private static Mesh TongueMeshOf(HeadInfo info)
        {
            var smr = info.Targets[info.TongueTarget].GetSkinnedMeshRenderer();
            return smr == null ? null : smr.sharedMesh;
        }

        private static void Prune()
        {
            var dead = new List<FBSBase>();
            foreach (var kv in Cache)
            {
                var t = kv.Value.Targets;
                if (t == null || t.Length == 0 || t[0].GetSkinnedMeshRenderer() == null) dead.Add(kv.Key);
            }
            foreach (var k in dead) Cache.Remove(k);
        }

        private static HeadInfo Build(FBSBase fbs)
        {
            var info = new HeadInfo { Targets = fbs.FBSTarget };
            var targets = fbs.FBSTarget;
            if (targets == null) return info;
            for (int i = 0; i < targets.Length; i++)
            {
                var smr = targets[i].GetSkinnedMeshRenderer();
                if (smr == null || smr.sharedMesh == null) continue;
                var mesh = smr.sharedMesh;
                string first = mesh.blendShapeCount > 0 ? mesh.GetBlendShapeName(0) : "";
                if (smr.name.IndexOf("tang", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    first.IndexOf("kuti_sita", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    info.TongueTarget = i;
                    info.TongueMesh = mesh;
                    break;
                }
            }
            if (info.TongueTarget < 0 || targets[info.TongueTarget].PtnSet == null)
            {
                info.TongueTarget = -1;
                return info;
            }

            var ptns = targets[info.TongueTarget].PtnSet;
            info.IsTongueOut = new bool[ptns.Length];
            var useOpen = new bool[ptns.Length];
            float[] travel;
            float[] protrusion = ShapeProtrusion(info.TongueMesh, out travel);
            if (protrusion != null)
            {
                var per = new float[ptns.Length];
                for (int j = 0; j < ptns.Length; j++)
                {
                    float c = Get(protrusion, ptns[j].Close), o = Get(protrusion, ptns[j].Open);
                    per[j] = Mathf.Max(c, o);
                    useOpen[j] = o >= c;
                }
                var sorted = (float[])per.Clone();
                Array.Sort(sorted);
                float median = sorted[sorted.Length / 2];
                float limit = median + 0.09f * info.TongueMesh.bounds.size.z;
                for (int j = 0; j < ptns.Length; j++) info.IsTongueOut[j] = per[j] > limit;
            }
            else
            {
                if (!loggedFallback)
                {
                    TongueClipFixPlugin.Log.LogInfo("Tongue mesh data not readable; using patterns 20 and 24 as tongue-out.");
                    loggedFallback = true;
                }
                for (int j = 0; j < ptns.Length; j++) useOpen[j] = true;
                if (ptns.Length > 20) info.IsTongueOut[20] = true;
                if (ptns.Length > 24) info.IsTongueOut[24] = true;
            }
            var outList = new List<int>();
            var openList = new List<bool>();
            for (int j = 0; j < ptns.Length; j++)
            {
                if (!info.IsTongueOut[j]) continue;
                outList.Add(j);
                openList.Add(useOpen[j]);
            }
            info.OutPatterns = outList.ToArray();
            info.UseOpen = openList.ToArray();

            // Ordinary shapes: every tongue shape that moves it noticeably (the neutral ones do not), except tongue-out.
            info.IsOrdinary = new bool[info.TongueMesh.blendShapeCount];
            float still = 0.05f * info.TongueMesh.bounds.size.z;
            for (int s = 0; s < info.IsOrdinary.Length; s++)
                info.IsOrdinary[s] = travel != null ? travel[s] > still : ptns.Length == 0 || (s != ptns[0].Close && s != ptns[0].Open);
            for (int i = 0; i < info.OutPatterns.Length; i++)
            {
                int s = ShapeOf(ptns[info.OutPatterns[i]], info.UseOpen[i]);
                if (s >= 0 && s < info.IsOrdinary.Length) info.IsOrdinary[s] = false;
            }
            return info;
        }

        private static float Get(float[] a, int i)
        {
            return i >= 0 && i < a.Length ? a[i] : 0f;
        }

        // How far forward (+Z, the face direction in KK head meshes) each blend shape moves the tongue tip.
        // travel: the furthest any tongue vertex moves in each shape.
        private static float[] ShapeProtrusion(Mesh mesh, out float[] travel)
        {
            travel = null;
            try
            {
                var verts = mesh.vertices;
                int n = mesh.vertexCount;
                if (verts == null || verts.Length != n || n == 0) return null;
                float baseMax = float.MinValue;
                for (int v = 0; v < n; v++) if (verts[v].z > baseMax) baseMax = verts[v].z;
                var delta = new Vector3[n];
                var dn = new Vector3[n];
                var dt = new Vector3[n];
                var result = new float[mesh.blendShapeCount];
                var moved = new float[result.Length];
                for (int s = 0; s < result.Length; s++)
                {
                    int frames = mesh.GetBlendShapeFrameCount(s);
                    if (frames <= 0) continue;
                    mesh.GetBlendShapeFrameVertices(s, frames - 1, delta, dn, dt);
                    float max = float.MinValue;
                    for (int v = 0; v < n; v++)
                    {
                        float z = verts[v].z + delta[v].z;
                        if (z > max) max = z;
                        float d = delta[v].magnitude;
                        if (d > moved[s]) moved[s] = d;
                    }
                    result[s] = max - baseMax;
                }
                travel = moved;
                return result;
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
