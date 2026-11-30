using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace ItsFrosti.SpeedrunningMod.Practice
{
    // Same native command registration/motor behaviour as SubnauticaPracticeMod.
    // No state is static or serialized; each player/world gets a fresh instance.
    internal sealed partial class CustomCommands : MonoBehaviour
    {
        private Player player;
        private NotificationCenter notificationCenter;
        private bool leavingWorld;

        internal static void Attach(Player player)
        {
            if (player != null && player.GetComponent<CustomCommands>() == null)
                player.gameObject.AddComponent<CustomCommands>();
        }

        private void Awake()
        {
            player = GetComponent<Player>();
            notificationCenter = NotificationCenter.DefaultCenter;
            DevConsole.RegisterConsoleCommand(this, "ssg");
            DevConsole.RegisterConsoleCommand(this, "ssgp");
        }

        private void ClearState()
        {
            pending = permanent = pendingPermanentMessage = false;
        }

        internal static void LeavingWorld()
        {
            foreach (var commands in Object.FindObjectsOfType<CustomCommands>())
            {
                commands.ClearState();
                commands.leavingWorld = true;
            }
        }

        internal static void Unload()
        {
            LeavingWorld();
            foreach (var commands in Object.FindObjectsOfType<CustomCommands>()) Object.DestroyImmediate(commands);
        }

        private void OnDestroy()
        {
            ClearState();
            if (notificationCenter == null) return;
            notificationCenter.RemoveObserver(this, "OnConsoleCommand_ssg");
            notificationCenter.RemoveObserver(this, "OnConsoleCommand_ssgp");
        }

        [HarmonyPatch(typeof(Player), "Awake")]
        private static class RegisterCommands
        {
            private static void Postfix(Player __instance) { Attach(__instance); }
        }

        [HarmonyPatch]
        private static class ExitWorld
        {
            private static IEnumerable<MethodBase> TargetMethods()
            {
                yield return AccessTools.Method(typeof(IngameMenu), "QuitGame");
                yield return AccessTools.Method(typeof(IngameMenu), "QuitGameAsync");
                yield return AccessTools.Method(typeof(SceneCleaner), "Open");
            }
            private static void Prefix() { LeavingWorld(); }
        }
    }
}
