using System;
using System.Collections.Generic;
using HarmonyLib;
using SNSRModLoader;
using UnityEngine;
using UnityEngine.UI;

namespace ItsFrosti.SpeedrunningMod.Ui
{
    internal static class KeyboardMenuBindings
    {
        private static readonly string[] Names = { "Up Menu", "Down Menu", "Left Menu", "Right Menu" };
        private static readonly string[] Defaults = { "UpArrow", "DownArrow", "LeftArrow", "RightArrow" };
        private static readonly string[] Keys = { "UpMenu", "DownMenu", "LeftMenu", "RightMenu" };
        private static readonly string[,] values = new string[4, 2];
        private static readonly List<uGUI_Binding[]> controls = new List<uGUI_Binding[]>();
        private static SettingsFile settings;
        private static bool syncing;

        internal static string Get(int direction, int set) { return values[direction, set]; }

        internal static void Initialize(PluginContext context)
        {
            settings = new SettingsFile(context.GetSettingsPath("keyboard-menu.ini"));
            for (int direction = 0; direction < 4; direction++)
                for (int set = 0; set < 2; set++)
                    values[direction, set] = settings.Get(Keys[direction] + (set == 0 ? "Primary" : "Secondary"), set == 0 ? Defaults[direction] : "");
        }

        private static void Save()
        {
            if (settings == null) return;
            try
            {
                for (int direction = 0; direction < 4; direction++)
                    for (int set = 0; set < 2; set++)
                        settings.Set(Keys[direction] + (set == 0 ? "Primary" : "Secondary"), values[direction, set] ?? "");
                settings.Save();
            }
            catch (Exception error) { Plugin.Logger.Error("Could not save menu key bindings: " + error.Message); }
        }

        private static void AddRows(uGUI_OptionsPanel panel, int tab)
        {
            controls.Clear();
            for (int direction = 0; direction < 4; direction++)
            {
                // Reuse the game's complete row and capture controls, but omit
                // uGUI_Bindings' GameInput mutation/refresh listeners. These four
                // actions belong to the mod's file, not native gameplay bindings.
                var template = UnityEngine.Object.Instantiate(panel.bindingOptionPrefab);
                template.SetActive(false);
                var native = template.GetComponentInChildren<uGUI_Bindings>(true);
                UnityEngine.Object.DestroyImmediate(native);
                foreach (var translation in template.GetComponentsInChildren<TranslationLiveUpdate>(true)) translation.enabled = false;
                template.GetComponentInChildren<Text>(true).text = Names[direction];
                var row = panel.AddItem(tab, template);
                var bindings = row.GetComponentsInChildren<uGUI_Binding>(true);
                controls.Add(bindings);
                for (int set = 0; set < bindings.Length && set < 2; set++)
                {
                    int savedDirection = direction, savedSet = set;
                    var control = bindings[set];
                    control.device = GameInput.Device.Keyboard;
                    control.onValueChanged = new uGUI_Binding.BindingEvent();
                    control.value = values[direction, set];
                    control.onValueChanged.AddListener(delegate(string input)
                    {
                        if (syncing) return;
                        values[savedDirection, savedSet] = input ?? "";
                        Save();
                    });
                }
                row.SetActive(true);
                UnityEngine.Object.Destroy(template);
            }
        }

        internal static void Unload() { controls.Clear(); settings = null; }

        [HarmonyPatch(typeof(uGUI_OptionsPanel), "AddBindings")]
        private static class AddKeyboardRows
        {
            private static void Prefix(uGUI_OptionsPanel __instance, int tabIndex, GameInput.Device device)
            {
                if (device == GameInput.Device.Keyboard) AddRows(__instance, tabIndex);
            }
        }

        [HarmonyPatch(typeof(uGUI_OptionsPanel), "SetupDefaultBindings")]
        private static class ResetKeyboardRows
        {
            private static void Postfix(GameInput.Device device)
            {
                if (device != GameInput.Device.Keyboard) return;
                syncing = true;
                try
                {
                    for (int direction = 0; direction < 4; direction++)
                        for (int set = 0; set < 2; set++)
                        {
                            values[direction, set] = set == 0 ? Defaults[direction] : "";
                            if (direction < controls.Count && set < controls[direction].Length && controls[direction][set] != null)
                                controls[direction][set].value = values[direction, set];
                        }
                    Save();
                }
                finally { syncing = false; }
            }
        }
    }
}
