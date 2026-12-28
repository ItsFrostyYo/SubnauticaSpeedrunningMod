using HarmonyLib;
using UnityEngine;
using SubnauticaSpeedrunSeeding;

namespace ItsFrosti.SpeedrunningMod.Seeds.October2025
{
    [HarmonyPatch(typeof(RandomStart), "GetRandomStartPoint")]
    internal static class RaceSpawn
    {
        static bool Prefix(RandomStart __instance, ref Vector3 __result, ref float ___timeOfLastStart)
        {
            if (!OctoberSession.InRun) return true;
            var map = __instance.validStartPointTexture;
            ulong key = OctoberSession.BetterRng
                ? ItsFrosti.SpeedrunningMod.Seeds.DeterministicHash.SeedFromText(OctoberSession.Record.Seed)
                : SeedRuntime.SeedValue;
            OctoberRace.Spawn(key,
                (x, z) => map.GetPixel((int)((x + 2048f) / 4096f * map.width), (int)((z + 2048f) / 4096f * map.height)).g > 0.5f,
                out float sx, out float sz);
            ___timeOfLastStart = Time.time;
            __result = new Vector3(sx, 0, sz);
            return false;
        }
    }

    [HarmonyPatch(typeof(CrashedShipExploder), "SetExplodeTime")]
    internal static class RaceAurora
    {
        static bool Prefix(CrashedShipExploder __instance)
        {
            if (!OctoberSession.InRun) return true;
            __instance.timeToStartWarning = DayNightCycle.main.timePassedAsFloat;
            __instance.timeToStartCountdown = __instance.timeToStartWarning + OctoberRace.CountdownSeconds;
            return false;
        }
    }
}
