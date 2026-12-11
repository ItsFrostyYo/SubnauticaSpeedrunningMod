using HarmonyLib;
using UnityEngine;

namespace ItsFrosti.SpeedrunningMod.Optimizations
{
    internal static class FrameRate
    {
        internal static void Apply()
        {
            Application.targetFrameRate = FrameRateSettings.FrameRateCap;
        }

        [HarmonyPatch(typeof(MainMenuController), "Start")]
        private static class ApplyMainMenuFrameRate
        {
            private static void Postfix() => Apply();
        }

        [HarmonyPatch(typeof(MainMenuContinue), "Start")]
        private static class ApplyContinueFrameRate
        {
            private static void Postfix() => Apply();
        }
    }
}
