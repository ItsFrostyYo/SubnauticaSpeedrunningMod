using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;
using UWE;
using ItsFrosti.SpeedrunningMod.Ui;
using ItsFrosti.SpeedrunningMod.Seeds.Ruleset8;

namespace ItsFrosti.SpeedrunningMod.Practice
{
    internal static class PracticeRuntime
    {
        private static Dictionary<string, byte[]> template;
        private static string slot = "";
        private static string templateName = "";
        private static bool launching;
        private static bool startingStatePending, inventoryRestored, sceneRestored, globalsRestored;
        internal static bool IsEndSegmentActive { get { return templateName == "End Segment" && template != null && slot.Length != 0 && Utils.GetSavegameDir() == slot; } }
        internal static bool IsReadyForTimer
        {
            get { return IsEndSegmentActive && !launching && !startingStatePending && inventoryRestored && sceneRestored && globalsRestored &&
                uGUI.main != null && !uGUI.main.loading.IsLoading; }
        }
        internal static void Install() { SceneManager.sceneLoaded += SceneLoaded; }
        internal static void Unload() { SceneManager.sceneLoaded -= SceneLoaded; Clear(); }
        private static void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "XMenu") Clear();
        }
        private static void Clear()
        {
            template = null; slot = ""; templateName = ""; launching = false;
            startingStatePending = inventoryRestored = sceneRestored = globalsRestored = false;
        }

        internal static void Update()
        {
            if (uGUI.main != null && !uGUI.main.loading.IsLoading) ApplyStartingState();
        }

        private static void ApplyStartingState()
        {
            if (!startingStatePending || !inventoryRestored || !sceneRestored || !globalsRestored ||
                Utils.GetSavegameDir() != slot || Player.main == null || Inventory.main == null ||
                LargeWorldStreamer.main == null || !LargeWorldStreamer.main.IsReady()) return;
            // QEP Quickdeath resumes the native saved state exactly, including
            // zero oxygen and its saved hotbar. Only End Segment uses resets.
            if (!IsEndSegmentActive)
            {
                startingStatePending = false;
                Plugin.Logger.Info("Restored " + templateName + " with unchanged saved player stats and hotbar.");
                return;
            }
            var player = Player.main;
            var survival = player.GetComponent<Survival>();
            var health = player.GetComponent<LiveMixin>();
            if (survival == null || health == null || player.oxygenMgr == null) return;
            if (!PracticeSettings.ApplyHotbar(Inventory.main))
            {
                startingStatePending = false;
                Plugin.Logger.Error("End Segment inventory is missing a selected practice tool.");
                return;
            }
            // Match the stat operations in native ResetPlayerOnDeath without
            // dying, losing inventory, moving the player or broadcasting respawn.
            health.ResetHealth();
            health.OnRespawn(player);
            survival.Reset();
            player.oxygenMgr.AddOxygen(player.oxygenMgr.GetOxygenCapacity());
            var nitrogen = player.GetComponent<NitrogenLevel>();
            if (nitrogen != null) nitrogen.nitrogenLevel = 0f;
            AccessTools.Method(typeof(Player), "SuffocationReset").Invoke(player, null);
            if (DamageFX.main != null) DamageFX.main.ClearHudDamage();
            startingStatePending = false;
            Plugin.Logger.Info("Applied practice hotbar and native respawn stats with full oxygen.");
        }

        internal static void StartEndSegment()
        {
            Start("EndSegment", "End Segment");
        }

        internal static void StartQEPQuickdeath()
        {
            Start("QEPQuickdeath", "QEP Quickdeath");
        }

        private static void Start(string resourceName, string displayName)
        {
            var menu = uGUI_MainMenu.main;
            if (launching || menu == null || Ruleset8RaceSession.IsStartingNewGame(menu)) return;
            if (ModPrivateRaceRoomRuntimeHost.IsRoomActive)
            {
                ErrorMessage.AddMessage("Leave the private race room before starting practice.");
                return;
            }
            try
            {
                // Fully validate before allocating a slot or changing menu state.
                var loaded = PracticeTemplate.Read(typeof(Plugin).Assembly.GetManifestResourceStream("Practice." + resourceName));
                template = loaded;
                templateName = displayName;
                startingStatePending = true;
                inventoryRestored = sceneRestored = globalsRestored = false;
                MainMenuUI.SelectVanilla();
                FreecamSession.RestoreNormalTime();
                launching = true;
                AccessTools.Field(typeof(uGUI_MainMenu), "isStartingNewGame").SetValue(menu, true);
                menu.ShowPrimaryOptions(false);
                FPSInputModule.SelectGroup(null);
                uGUI.main.loading.ShowLoadingScreen();
                CoroutineHost.StartCoroutine(GuardLaunch(Launch()));
            }
            catch (Exception ex) { Failed(ex); }
        }

        private static IEnumerator GuardLaunch(IEnumerator operation)
        {
            while (true)
            {
                object next;
                try
                {
                    if (!operation.MoveNext()) break;
                    next = operation.Current;
                }
                catch (Exception ex) { Failed(ex); break; }
                yield return next;
            }
        }

        private static IEnumerator Launch()
        {
            // Allocate a fresh slot and fresh native temporary workspace; no
            // source-save path, batch cache, or extraction directory is needed.
            var create = SaveLoadManager.main.CreateSlotAsync();
            yield return create;
            var result = create.GetResult();
            if (!result.success) throw new IOException("Could not allocate a practice save slot.");
            slot = result.slotName;
            var clear = SaveLoadManager.main.ClearSlotAsync(slot);
            yield return clear;
            if (!clear.GetSuccessful()) throw new IOException("Could not prepare the practice save slot.");
            Utils.SetLegacyGameMode(GameMode.Survival);
            Utils.SetSavegameDir(slot);
            // Resume the embedded player instead of running the new-game intro.
            Utils.SetContinueMode(true);
            VRLoadingOverlay.Show();
            Plugin.Logger.Info("Starting " + templateName + " (Hotbar 1) in fresh slot " + slot + "; embedded native objects, no saved batches or cells.");
            uGUI.main.loading.BeginAsyncSceneLoad("Main");
            launching = false;
        }

        private static void Failed(Exception error)
        {
            string name = templateName.Length == 0 ? "selected" : templateName;
            Clear();
            FreecamSession.RestoreNormalTime();
            Plugin.Logger.Error("Could not start " + name + " practice: " + error);
            if (uGUI.main != null) uGUI.main.loading.End(false);
            var menu = uGUI_MainMenu.main;
            if (menu != null)
            {
                AccessTools.Field(typeof(uGUI_MainMenu), "isStartingNewGame").SetValue(menu, false);
                menu.ShowPrimaryOptions(true);
                menu.Select();
            }
            ErrorMessage.AddMessage("Could not start " + name + " practice: " + error.Message);
        }

        [HarmonyPatch(typeof(SaveLoadManager), "GetFileFromCache")]
        private static class EmbeddedObjects
        {
            private static bool Prefix(string relativePath, ref byte[] __result)
            {
                byte[] data;
                if (template == null || slot.Length == 0 || Utils.GetSavegameDir() != slot ||
                    !template.TryGetValue(relativePath, out data)) return true;
                // After a normal manual save, the working save takes precedence.
                if (File.Exists(Path.Combine(SaveLoadManager.GetTemporarySavePath(), relativePath))) return true;
                __result = data;
                return false;
            }
        }

        [HarmonyPatch(typeof(Inventory), "OnProtoDeserialize")]
        private static class InventoryLoaded
        {
            private static void Postfix(Inventory __instance)
            {
                if (startingStatePending && Utils.GetSavegameDir() == slot && __instance == Inventory.main) inventoryRestored = true;
            }
        }

        [HarmonyPatch(typeof(LargeWorldStreamer), "LoadSceneObjects")]
        private static class SceneObjectsLoaded
        {
            private static void Postfix() { if (startingStatePending && Utils.GetSavegameDir() == slot) sceneRestored = true; }
        }

        [HarmonyPatch(typeof(LargeWorldStreamer), "LoadGlobalRoot")]
        private static class GlobalObjectsLoaded
        {
            private static void Postfix() { if (startingStatePending && Utils.GetSavegameDir() == slot) globalsRestored = true; }
        }

        [HarmonyPatch(typeof(uGUI_SceneLoading), "End")]
        private static class LoadingFinished
        {
            private static void Prefix() { ApplyStartingState(); }
        }
    }
}
