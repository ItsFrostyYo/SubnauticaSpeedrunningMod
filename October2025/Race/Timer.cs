using System;
using UnityEngine;
using HarmonyLib;
using ItsFrosti.SpeedrunningMod.Ui;
using ItsFrosti.SpeedrunningMod.Seeds.October2025;

namespace ItsFrosti.SpeedrunningMod.RunTracking
{
    internal sealed class SingleplayerRunRuntimeHost : MonoBehaviour
    {
        static readonly RunClock clock = new RunClock();
        static string category;
        static bool finished, creative, portal;
        static int pauseFrame;
        static readonly KeyCode[] keys = (KeyCode[])Enum.GetValues(typeof(KeyCode));
        // Exclude the world streaming wait, keeping the 1s intro and 0.9s exit.
        internal static void BeginPortal() { portal = creative && clock.Running; }
        internal static void EndPortal() { portal = false; clock.SetRemoving(false); }

        [HarmonyPatch(typeof(Player), "WaitForTeleportation")]
        static class PortalWait
        {
            static void Postfix(Player __instance)
            {
                if (portal && __instance == Player.main && __instance.isWaitingForTeleportation)
                    clock.SetRemoving(true);
            }
        }

        [HarmonyPatch(typeof(Player), "CheckTeleportationComplete")]
        static class PortalSettled
        {
            static void Postfix(Player __instance)
            {
                if (portal && __instance == Player.main && !__instance.isWaitingForTeleportation)
                    EndPortal();
            }
        }
        void Update()
        {
            if (category == null || finished) return;
            if (!creative || clock.Running || !Player.main || WaitScreen.IsWaiting || SaveLoadManager.main.isLoading ||
                Time.timeScale <= 0f || pauseFrame == Time.frameCount || !Input.anyKeyDown ||
                (IngameMenu.main && IngameMenu.main.gameObject.activeInHierarchy) ||
                Input.GetKeyDown(KeyCode.Escape) || GameInput.GetButtonDown(GameInput.Button.UIMenu)) return;
            foreach (var key in keys)
                if (key != KeyCode.None && key < KeyCode.JoystickButton0 && Input.GetKeyDown(key)) { clock.Start(); break; }
        }
        internal static void Reset() { EndPortal(); creative = false; clock.Reset(); category = null; finished = false; }
        internal static void Arm(GameMode mode) { creative = mode == GameMode.Creative; category = mode + (OctoberSession.BetterRng ? ", BetterRNG" : ", Filtered Seed"); }
        internal static void OnIntroGameTimeResumed()
        {
            if (!creative && category != null && !finished && !clock.Running) clock.Start();
        }
        internal static void OnRocketLaunchStarted()
        {
            if (!clock.Running) return;
            clock.Stop();
            finished = true;
        }
        internal static void SuppressPauseMenuInput() { pauseFrame = Time.frameCount; }
        private static readonly Action OverlayDraw = Draw;

        private static void Draw()
        {
            clock.Read(out double elapsed, out _);
            string label = finished && !OctoberSession.BetterRng ? TimerText.WithSeed(category, SeedRuntime.SeedText) : category;
            ModOverlayRuntime.DrawTimer(label, TimerText.Format(elapsed), finished && !OctoberSession.BetterRng);
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || category == null || !Player.main || !OctoberSession.InRun) return;
            ModOverlayRuntime.DrawFrame(OverlayDraw);
        }

    }
}
