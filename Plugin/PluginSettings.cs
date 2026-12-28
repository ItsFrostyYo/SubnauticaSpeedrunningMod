using HarmonyLib;

namespace ItsFrosti.SpeedrunningMod
{
    [HarmonyPatch(typeof(uGUI_OptionsPanel), "AddTabs")]
    internal static class PluginSettings
    {
        private static void Postfix(uGUI_OptionsPanel __instance)
        {
            int tab = __instance.AddTab("Practice & Race");
#if !MODERN
            RaceAccount.AddOptions(__instance, tab);
            Practice.PracticeSettings.AddOptions(__instance, tab);
            Ui.KeyboardMenuBindings.AddOptions(__instance, tab);
#endif
            Plugin.Logger.Info("Practice & Race options initialized.");
        }
    }
}
