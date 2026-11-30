using System;
using SNSRModLoader;
using UnityEngine.UI;

namespace ItsFrosti.SpeedrunningMod.Practice
{
    internal static class PracticeSettings
    {
        private static readonly string[] Names = { "Scanner", "Knife", "Seaglide", "Builder", "Blank" };
        private static readonly TechType[] Tools = { TechType.Scanner, TechType.Knife, TechType.Seaglide, TechType.Builder, TechType.None };
        private static PracticeHotbarLayout layout = new PracticeHotbarLayout();
        private static SettingsFile settings;
        private static Dropdown[] choices;
        private static bool syncing;

        internal static void Initialize(PluginContext context)
        {
            settings = new SettingsFile(context.GetSettingsPath("practice.ini"));
            layout = new PracticeHotbarLayout();
            // Clear first so restoring saved order cannot swap later defaults.
            for (int i = 0; i < 5; i++) layout.Set(i, PracticeHotbarLayout.Blank);
            for (int i = 0; i < 5; i++)
            {
                int value = Array.IndexOf(Names, settings.Get("HotbarSlot" + (i + 1), Names[i]));
                layout.Set(i, value < 0 ? i : value);
            }
        }

        internal static void AddOptions(uGUI_OptionsPanel panel, int tab)
        {
            panel.AddHeading(tab, "Practice Settings");
            choices = new Dropdown[5];
            for (int i = 0; i < choices.Length; i++)
            {
                int slot = i;
                var previous = panel.GetComponentsInChildren<Dropdown>(true);
                panel.AddDropdownOption(tab, "Hotbar Slot " + (i + 1), Names, layout.Get(i), delegate(int value)
                {
                    if (syncing) return;
                    layout.Set(slot, value);
                    try
                    {
                        for (int j = 0; j < 5; j++) settings.Set("HotbarSlot" + (j + 1), Names[layout.Get(j)]);
                        settings.Save();
                    }
                    catch (Exception error) { Plugin.Logger.Error("Could not save practice hotbar settings: " + error.Message); }
                    syncing = true;
                    try { for (int j = 0; j < 5; j++) if (choices[j] != null) choices[j].value = layout.Get(j); }
                    finally { syncing = false; }
                });
                // The native dropdown factory returns void; retain the newly
                // created control so a tool swap updates both visible slots.
                foreach (var dropdown in panel.GetComponentsInChildren<Dropdown>(true))
                    if (Array.IndexOf(previous, dropdown) < 0)
                    {
                        choices[i] = dropdown;
                        Ui.PracticeDropdownUi.Attach(dropdown);
                        dropdown.RefreshShownValue();
                        break;
                    }
            }
        }

        internal static bool ApplyHotbar(Inventory inventory)
        {
            // Only bind items already present in this template; do not spawn,
            // remove, recharge, or alter any inventory/equipment objects.
            var bindings = new InventoryItem[5];
            for (int i = 0; i < 5; i++)
            {
                TechType tool = Tools[layout.Get(i)];
                if (tool == TechType.None) continue;
                var items = inventory.container.GetItems(tool);
                if (items == null || items.Count == 0) return false;
                bindings[i] = items[0];
            }
            InventoryItem heldItem = inventory.quickSlots.heldItem;
            inventory.quickSlots.DeselectImmediate();
            for (int i = 0; i < 5; i++) inventory.quickSlots.Unbind(i);
            for (int i = 0; i < 5; i++) if (bindings[i] != null) inventory.quickSlots.Bind(i, bindings[i]);
            for (int i = 0; i < 5; i++)
                if (heldItem != null && bindings[i] == heldItem) { inventory.quickSlots.SelectImmediate(i); break; }
            return true;
        }
    }
}
