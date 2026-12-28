using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace ItsFrosti.SpeedrunningMod.Seeds.October2025
{
    [HarmonyPatch(typeof(uGUI_MainMenu), "StartNewGame")]
    internal static class NewGame
    {
        private static readonly FieldInfo starting = AccessTools.Field(typeof(uGUI_MainMenu), "isStartingNewGame");
        private static bool Prefix(uGUI_MainMenu __instance, GameMode __0, ref IEnumerator __result)
        {
            if (starting != null && (bool)starting.GetValue(__instance)) return true;
            if (OctoberSession.Requested == LaunchMode.Vanilla) { OctoberSession.Reset(); return true; }
            try { OctoberSession.Prepare(__0); return true; }
            catch (Exception error) { OctoberSession.Reset(); ErrorMessage.AddMessage("Cannot create seeded world: " + error.Message); OctoberSession.Context.Logger.Warning(error.Message); __result = Cancelled(); return false; }
        }
        private static IEnumerator Cancelled() { yield break; }
    }
    [HarmonyPatch(typeof(SaveLoadManager), "InitializeNewGame")]
    internal static class InitializeWorld { private static void Prefix() { OctoberSession.Bind(); } }
    [HarmonyPatch(typeof(MainSceneLoading), "Launch")]
    internal static class LaunchWorld { private static void Prefix() { OctoberSession.Bind(); } }
    [HarmonyPatch(typeof(uGUI_MainMenu), "LoadGameAsync")]
    internal static class LoadExisting { private static void Prefix() { OctoberSession.Reset(); } }
    [HarmonyPatch(typeof(SaveLoadManager), "Deinitialize")]
    internal static class Deinitialize { private static void Postfix() { OctoberSession.Leave(); } }
    [HarmonyPatch(typeof(SceneCleaner), "Open")]
    internal static class LeaveWorld { private static void Prefix() { OctoberSession.Leave(); } }
    [HarmonyPatch]
    internal static class SaveWorld
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (var method in typeof(SaveLoadManager).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                if (method.Name == "SaveToTemporaryStorageAsync") yield return method;
        }
        private static void Prefix() { OctoberSession.Save(); }
    }
}
