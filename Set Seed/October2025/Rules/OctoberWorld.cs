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
            float sx, sz;
            if (OctoberSession.BetterRng)
            {
                ModBetterRngRuntimeHost.PickStart(DeterministicHash.SeedFromText(OctoberSession.Record.Seed), out sx, out sz);
                if (!Valid(sx, sz)) throw new System.InvalidOperationException("Incompatible October 2025 BetterRNG start map.");
            }
            else
            {
                OctoberRace.Spawn(SeedRuntime.SeedValue, Valid, out sx, out sz);
            }
            ___timeOfLastStart = Time.time;
            __result = new Vector3(sx, 0, sz);
            return false;

            bool Valid(float x, float z) => map.GetPixel((int)((x + 2048f) / 4096f * map.width),
                (int)((z + 2048f) / 4096f * map.height)).g > 0.5f;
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
