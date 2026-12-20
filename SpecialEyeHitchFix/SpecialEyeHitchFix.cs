// Special Eye Hitch Fix
// ChaControl.ChangeGagEyesMaterial (called by ChangeEyesPtn for the special eyes: はぅ ><, なごみ, spirals...) ends with
// Resources.UnloadUnusedAssets(). That walks every loaded object, so in a big Studio scene each switch to a special eye
// freezes the game for about a second, e.g. in the middle of MMDD playback. The call is not needed there: the eye
// textures are few and are reused. Only this one call is skipped; every other unload (loading, outfits) still runs.
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace SpecialEyeHitchFix
{
    [BepInPlugin(GUID, PluginName, Version)]
    public class SpecialEyeHitchFixPlugin : BaseUnityPlugin
    {
        public const string GUID = "jotorola.specialeyehitchfix";
        public const string PluginName = "Special Eye Hitch Fix";
        public const string Version = "1.0.0";

        private static ConfigEntry<bool> enabledEntry;
        private static BepInEx.Logging.ManualLogSource log;

        private void Awake()
        {
            log = Logger;
            enabledEntry = Config.Bind("General", "Enabled", true,
                "Skip the full resource cleanup the game runs every time a character switches to a special eye (><, spirals...), which freezes big scenes for about a second.");
            Harmony.CreateAndPatchAll(typeof(SpecialEyeHitchFixPlugin), GUID);
        }

        [HarmonyTranspiler]
        [HarmonyPatch(typeof(ChaControl), "ChangeGagEyesMaterial")]
        private static IEnumerable<CodeInstruction> SkipUnload(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo unload = AccessTools.Method(typeof(Resources), "UnloadUnusedAssets");
            MethodInfo mine = AccessTools.Method(typeof(SpecialEyeHitchFixPlugin), nameof(Unload));
            int n = 0;
            var result = new List<CodeInstruction>();
            foreach (var ins in instructions)
            {
                if (Equals(ins.operand, unload)) { ins.operand = mine; n++; }
                result.Add(ins);
            }
            if (n == 0) log.LogWarning("The cleanup call was not found; nothing changed.");
            return result;
        }

        // The game ignores the return value.
        private static AsyncOperation Unload()
        {
            return enabledEntry.Value ? null : Resources.UnloadUnusedAssets();
        }
    }
}
