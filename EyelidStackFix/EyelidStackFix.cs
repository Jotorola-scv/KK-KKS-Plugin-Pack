// Eyelid Stack Fix
// The game's eye pattern weights always sum to 1. MMDD, KKPE and Timeline add eye shapes on top of each other instead
// (wink 100% + a blink residue + ｷﾘｯ 66%), so the upper lid goes past the lower one, the lashes sink behind the cheek
// skin and the lower lashes end up on the upper lid. This happens on every head.
//
// After the game, KKPE (and so MMDD / Timeline) have written the frame's weights, this plugin adds up how far all active
// shapes close each eye. How far one shape closes an eye is measured on the head's own mesh (distance between upper and
// lower lid points), so it works for any head and any shape order. Only when an eye would be closed by more than 100%
// are the closing shapes scaled back to exactly closed, on the face and on the matching shapes of the eyeline, eyeballs
// and tears.
//
// Second problem, same cause: the eyeline is a separate mesh lying just in front of the skin, and head authors only keep
// it in front for one shape at a time. Mixed shapes (blink 17% + angry 66%, not over-closed at all) can let small patches
// of skin through. No weights can cure that, so while shapes are mixed the eyeline is pushed forward by a fraction of a
// millimetre, with a blend shape this plugin adds to a copy of the eyeline mesh.
using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using FBSAssist;
using HarmonyLib;
using UnityEngine;

namespace EyelidStackFix
{
    [BepInPlugin(GUID, PluginName, Version)]
    public class EyelidStackFixPlugin : BaseUnityPlugin
    {
        public const string GUID = "jotorola.eyelidstackfix";
        public const string PluginName = "Eyelid Stack Fix";
        public const string Version = "1.1.1";

        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<float> MaxClosure;
        internal static ConfigEntry<float> PushAmount;
        internal static ConfigEntry<bool> PushAlways;
        internal static BepInEx.Logging.ManualLogSource Log;

        private void Awake()
        {
            Log = Logger;
            Enabled = Config.Bind("General", "Enabled", true,
                "When several eye shapes are added together (MMDD wink + blink, KKPE, Timeline), keep the eyelids from closing past each other.");
            MaxClosure = Config.Bind("General", "Max closure", 1f,
                new ConfigDescription("How far stacked shapes may close an eye. 1 = exactly closed, as in the head's own closed-eye shape. Lower it a little if a head still clips.",
                    new AcceptableValueRange<float>(0.8f, 1.2f)));
            PushAmount = Config.Bind("Eyeline", "Forward push", 0.6f,
                new ConfigDescription("Millimetres the eyeline is moved forward while several eye shapes are mixed, so the skin does not show through it. 0 = off.",
                    new AcceptableValueRange<float>(0f, 3f)));
            PushAlways = Config.Bind("Eyeline", "Always push", false,
                "Also push the eyeline when only one eye shape is used. For heads or face sliders that clip even then.");
            Harmony.CreateAndPatchAll(typeof(Hooks), GUID);
        }
    }

    internal static class Hooks
    {
        private sealed class Head
        {
            public FBSTargetInfo[] Targets;
            public SkinnedMeshRenderer Face;
            public Mesh Mesh;
            public LidPairs Pairs;          // null: closure comes from the shape names
            public string[] Names;
            public int[] Candidates;        // face shapes that may move the eyelids
            public bool[] Known;            // closure below is filled in (measured when a shape is first used)
            public float[] C0, C1;
            public SkinnedMeshRenderer[] Others;
            public Mesh[] OtherMeshes;
            public bool[] IsEyeline;        // [other renderer]
            public int[] PushShape;         // [other renderer] index of the added push shape, -1 = not added yet, -2 = cannot
            public bool[] Moves;            // face shape moves the eye area at all (def_op usually does not)
            public bool Pushed;
            public int[][] Map;             // [other renderer][face shape] = its shape, or -1
            public Vector3[] Delta, Dn, Dt; // measuring buffers
        }

        private static readonly Dictionary<FBSBase, Head> Cache = new Dictionary<FBSBase, Head>();
        private static int[] active = new int[32];
        private static float[] w = new float[32], c0 = new float[32], c1 = new float[32], scale = new float[32];
        private static bool failed;

        // Last of all postfixes: KKPE applies its blendshape overrides (MMDD, Timeline) in its own postfix.
        [HarmonyPostfix]
        [HarmonyPriority(Priority.Last)]
        [HarmonyAfter("com.joan6694.kkplugins.kkpe", "jotorola.kkpecaninelink")]
        [HarmonyPatch(typeof(FaceBlendShape), "LateUpdate")]
        private static void FaceLateUpdatePostfix(FaceBlendShape __instance)
        {
            if (failed) return;
            var eyes = __instance.EyesCtrl;
            if (eyes == null) return;
            try
            {
                if (!EyelidStackFixPlugin.Enabled.Value)
                {
                    Head old;
                    if (Cache.TryGetValue(eyes, out old) && old.Pushed && Alive(old)) Push(old, 0f);
                    return;
                }
                var head = Get(eyes);
                if (head != null) Apply(head);
            }
            catch (Exception e)
            {
                EyelidStackFixPlugin.Log.LogError("Disabled for this session: " + e);
                failed = true;
            }
        }

        private static void Apply(Head h)
        {
            int n = 0;
            float sum = 0f, max = 0f;   // shapes that move the eye area, as they are finally shown
            for (int i = 0; i < h.Candidates.Length; i++)
            {
                int s = h.Candidates[i];
                float weight = h.Face.GetBlendShapeWeight(s);
                if (weight <= 0.01f) continue;
                if (!h.Known[s]) Measure(h, s);
                if (h.C0[s] == 0f && h.C1[s] == 0f)
                {
                    if (h.Moves[s]) Add(weight, ref sum, ref max);
                    continue;
                }
                if (n == active.Length) Grow();
                active[n] = s; w[n] = weight * 0.01f; c0[n] = h.C0[s]; c1[n] = h.C1[s];
                n++;
            }
            bool scaled = n >= 2 && StackRule.Solve(w, c0, c1, scale, n, EyelidStackFixPlugin.MaxClosure.Value);
            // Counted after scaling: a wink scaled away by a full blink leaves a single shape, which needs no push.
            for (int i = 0; i < n; i++)
                if (h.Moves[active[i]]) Add(w[i] * 100f * (scaled ? Mathf.Min(scale[i], 1f) : 1f), ref sum, ref max);
            // Fades in over the first 10% of a second shape, so the eyeline never jumps.
            float mix = EyelidStackFixPlugin.PushAlways.Value ? 1f : Mathf.Clamp01((sum - max) / 10f);
            float push = EyelidStackFixPlugin.PushAmount.Value * mix;
            if (push > 0f || h.Pushed) Push(h, push);

            if (!scaled) return;
            for (int i = 0; i < n; i++)
            {
                if (scale[i] >= 1f) continue;
                h.Face.SetBlendShapeWeight(active[i], w[i] * 100f * scale[i]);
                for (int o = 0; o < h.Others.Length; o++)
                {
                    int s = h.Map[o][active[i]];
                    if (s < 0 || h.Others[o] == null) continue;
                    float ow = h.Others[o].GetBlendShapeWeight(s);
                    if (ow > 0f) h.Others[o].SetBlendShapeWeight(s, ow * scale[i]);
                }
            }
        }

        private static void Add(float weight, ref float sum, ref float max)
        {
            sum += weight;
            if (weight > max) max = weight;
        }

        private const string PushName = "jotorola_eyeline_push";

        private static void Push(Head h, float mm)
        {
            for (int o = 0; o < h.Others.Length; o++)
            {
                if (!h.IsEyeline[o] || h.Others[o] == null) continue;
                if (h.PushShape[o] == -1) h.PushShape[o] = mm > 0f ? AddPushShape(h, o) : -1;
                if (h.PushShape[o] >= 0) h.Others[o].SetBlendShapeWeight(h.PushShape[o], mm * 100f);
            }
            h.Pushed = mm > 0f;
        }

        // Gives the renderer a copy of its mesh with one more blend shape at the end (weight 100 = 1 mm forward), so the
        // existing shape numbers stay valid for the game, KKPE and Timeline.
        private static int AddPushShape(Head h, int o)
        {
            var smr = h.Others[o];
            var mesh = smr.sharedMesh;
            int count = mesh.blendShapeCount;
            for (int s = count - 1; s >= 0; s--) if (mesh.GetBlendShapeName(s) == PushName) return s;
            if (!mesh.isReadable) return -2;
            int n = mesh.vertexCount;
            var normals = mesh.normals;
            var delta = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                // Forward, leaning outwards with the surface, so the outer corner is also covered from the side.
                var dir = Vector3.forward;
                if (normals.Length == n && normals[i].z > 0f) dir = (normals[i].normalized + dir).normalized;
                delta[i] = dir * 0.001f;
            }
            var copy = UnityEngine.Object.Instantiate(mesh);
            copy.name = mesh.name;
            copy.AddBlendShapeFrame(PushName, 100f, delta, null, null);
            var weights = new float[count];
            for (int s = 0; s < count; s++) weights[s] = smr.GetBlendShapeWeight(s);
            smr.sharedMesh = copy;
            for (int s = 0; s < count; s++) smr.SetBlendShapeWeight(s, weights[s]);
            h.OtherMeshes[o] = copy;
            return count;
        }

        private static void Grow()
        {
            int size = active.Length * 2;
            Array.Resize(ref active, size);
            Array.Resize(ref w, size); Array.Resize(ref c0, size); Array.Resize(ref c1, size); Array.Resize(ref scale, size);
        }

        private static void Measure(Head h, int s)
        {
            h.Known[s] = true;
            bool moves = true;
            h.Moves[s] = true;
            if (h.Delta != null)
            {
                ReadDelta(h, s);
                float far = 0f;
                for (int i = 0; i < h.Delta.Length; i++) far = Mathf.Max(far, h.Delta[i].sqrMagnitude);
                h.Moves[s] = far > 1e-6f;   // more than 1 mm
                if (h.Pairs != null)
                {
                    h.C0[s] = h.Pairs.Closure(h.Delta, 0);
                    h.C1[s] = h.Pairs.Closure(h.Delta, 1);
                    return;
                }
                moves = far > 1e-8f;
            }
            if (moves) ShapeNames.Guess(h.Names[s], out h.C0[s], out h.C1[s]);
        }

        private static void ReadDelta(Head h, int s)
        {
            h.Mesh.GetBlendShapeFrameVertices(s, h.Mesh.GetBlendShapeFrameCount(s) - 1, h.Delta, h.Dn, h.Dt);
        }

        private static Head Get(FBSBase eyes)
        {
            Head h;
            if (Cache.TryGetValue(eyes, out h) && h.Targets == eyes.FBSTarget && Alive(h)) return h.Face == null ? null : h;
            Prune();
            h = Build(eyes);
            Cache[eyes] = h;
            return h.Face == null ? null : h;
        }

        private static bool Alive(Head h)
        {
            if (ReferenceEquals(h.Face, null)) return true;   // built without a usable face: do not retry every frame
            if (h.Face == null || h.Face.sharedMesh != h.Mesh) return false;
            for (int i = 0; i < h.Others.Length; i++)
                if (h.Others[i] != null && h.Others[i].sharedMesh != h.OtherMeshes[i]) return false;
            return true;
        }

        private static void Prune()
        {
            var dead = new List<FBSBase>();
            foreach (var kv in Cache) if (ReferenceEquals(kv.Value.Face, null) || kv.Value.Face == null) dead.Add(kv.Key);
            foreach (var k in dead) Cache.Remove(k);
        }

        private static Head Build(FBSBase eyes)
        {
            var h = new Head { Targets = eyes.FBSTarget };
            if (h.Targets == null) return h;
            int ft = -1;
            for (int i = 0; i < h.Targets.Length; i++)
            {
                var smr = h.Targets[i].GetSkinnedMeshRenderer();
                if (smr == null || smr.sharedMesh == null || smr.sharedMesh.blendShapeCount == 0) continue;
                if (smr.name.IndexOf("cf_O_face", StringComparison.OrdinalIgnoreCase) >= 0) { ft = i; break; }
            }
            if (ft < 0) return h;
            var face = h.Targets[ft].GetSkinnedMeshRenderer();
            var mesh = h.Mesh = face.sharedMesh;
            int count = mesh.blendShapeCount;
            h.Names = new string[count];
            h.Known = new bool[count];
            h.Moves = new bool[count];
            h.C0 = new float[count];
            h.C1 = new float[count];
            var cand = new List<int>();
            int closed = -1;
            for (int s = 0; s < count; s++)
            {
                h.Names[s] = mesh.GetBlendShapeName(s);
                if (ShapeNames.NotEye(h.Names[s])) continue;
                cand.Add(s);
                if (closed < 0 && ShapeNames.Suffix(h.Names[s]) == "def_cl") closed = s;
            }
            h.Candidates = cand.ToArray();
            var facePtn = h.Targets[ft].PtnSet;
            if (closed < 0 && facePtn != null && facePtn.Length > 0) closed = facePtn[0].Close;

            if (mesh.isReadable)
            {
                int n = mesh.vertexCount;
                h.Delta = new Vector3[n]; h.Dn = new Vector3[n]; h.Dt = new Vector3[n];
                if (closed >= 0 && closed < count)
                {
                    ReadDelta(h, closed);
                    h.Pairs = LidPairs.Find(mesh.vertices, h.Delta);
                }
            }

            var others = new List<SkinnedMeshRenderer>();
            var meshes = new List<Mesh>();
            var maps = new List<int[]>();
            for (int i = 0; i < h.Targets.Length; i++)
            {
                var smr = h.Targets[i].GetSkinnedMeshRenderer();
                if (i == ft || smr == null || smr == face || smr.sharedMesh == null || smr.sharedMesh.blendShapeCount == 0) continue;
                others.Add(smr);
                meshes.Add(smr.sharedMesh);
                maps.Add(MapShapes(h, facePtn, smr.sharedMesh, h.Targets[i].PtnSet));
            }
            h.Others = others.ToArray();
            h.OtherMeshes = meshes.ToArray();
            h.Map = maps.ToArray();
            h.IsEyeline = new bool[others.Count];
            h.PushShape = new int[others.Count];
            for (int i = 0; i < others.Count; i++)
            {
                h.IsEyeline[i] = others[i].name.IndexOf("eyeline", StringComparison.OrdinalIgnoreCase) >= 0;
                h.PushShape[i] = -1;
            }
            h.Face = face;
            EyelidStackFixPlugin.Log.LogDebug("Head " + mesh.name + " (" + mesh.vertexCount + " vertices): " +
                (h.Pairs != null ? "eyelids measured, " + h.Pairs.Count(0) + "+" + h.Pairs.Count(1) + " lid pairs" : "eyelids not found, using shape names"));
            return h;
        }

        // Same shape on another mesh: by name first (heads may order shapes differently), then by the game's pattern table.
        private static int[] MapShapes(Head h, FBSTargetInfo.CloseOpen[] facePtn, Mesh mesh, FBSTargetInfo.CloseOpen[] ptn)
        {
            var map = new int[h.Names.Length];
            var byName = new Dictionary<string, int>();
            for (int s = 0; s < mesh.blendShapeCount; s++)
            {
                string name = mesh.GetBlendShapeName(s);
                string key = ShapeNames.Suffix(name);
                if (!ShapeNames.NotEye(name) && !byName.ContainsKey(key)) byName[key] = s;
            }
            for (int s = 0; s < map.Length; s++)
            {
                int o;
                map[s] = !ShapeNames.NotEye(h.Names[s]) && byName.TryGetValue(ShapeNames.Suffix(h.Names[s]), out o) ? o : -1;
            }
            if (facePtn == null || ptn == null) return map;
            for (int j = 0; j < facePtn.Length && j < ptn.Length; j++)
            {
                Link(map, facePtn[j].Close, ptn[j].Close, mesh.blendShapeCount);
                Link(map, facePtn[j].Open, ptn[j].Open, mesh.blendShapeCount);
            }
            return map;
        }

        private static void Link(int[] map, int from, int to, int count)
        {
            if (from >= 0 && from < map.Length && map[from] < 0 && to >= 0 && to < count) map[from] = to;
        }
    }
}
