using HarmonyLib;
using UnityEngine.SceneManagement;

namespace ItsFrosti.SpeedrunningMod
{
    internal static class RaceConsoleGuard
    {
        internal static bool Restricted
        {
            get
            {
#if MODERN
                return ItsFrosti.SpeedrunningMod.Seeds.October2025.SeedRuntime.Active;
#else
                return ConsoleCommandRules.Restricted(ModClientSessionMode.IsRankedSingleplayerPracticeSelected,
                    ModClientSessionMode.IsRankedMultiplayerSelected,
                    Player.main != null || SceneManager.GetActiveScene().name == "Main");
#endif
            }
        }

        [HarmonyPatch(typeof(DevConsole), "Submit")]
        private static class SubmitPatch
        {
            private static bool Prefix(ref bool __result)
            {
                if (!Restricted) return true;
                __result = false;
                return false;
            }
        }

        [HarmonyPatch(typeof(DevConsole), "SetState")]
        private static class OpenPatch
        {
            private static bool Prefix(bool value) { return !value || !Restricted; }
        }

        [HarmonyPatch(typeof(DevConsole), "Update")]
        private static class InputPatch
        {
            private static bool Prefix(DevConsole __instance, bool ___state)
            {
                if (!Restricted) return true;
                if (___state) __instance.SetState(false);
                return false;
            }
        }

#if !MODERN
        // This terminal dispatch also covers InternalSendConsoleCommand and
        // direct command notifications, without suppressing other game events.
        [HarmonyPatch(typeof(NotificationCenter), "PostNotification", new[] { typeof(NotificationCenter.Notification) })]
        private static class DispatchPatch
        {
            private static bool Prefix(NotificationCenter.Notification aNotification)
            {
                return !ConsoleCommandRules.BlockNotification(Restricted, aNotification == null ? null : aNotification.name);
            }
        }
#endif
    }
}
