using System;
using SeedHash = ItsFrosti.SpeedrunningMod.Seeds.DeterministicHash;

namespace SubnauticaSpeedrunSeeding
{
    // October Race v1. Share this file with FullChecker/Rules.
    internal static class OctoberRace
    {
        internal const int CountdownSeconds = 46 * 60;
        internal const int ResourceRevision = 2;
        internal static float ResourceWeight(string id, float original)
        {
            switch (id)
            {
                case "7815b1b7-2830-418b-9b5d-19949b0ae9ec": return original * 2.5f; // Nickel
                case "6e7f3d62-7e76-4415-af64-5dcd88fc3fe4": // Kyanite
                case "bd4d4fa1-d10e-40e5-8ec6-67efd0ba03af": // Gel Sack (JellyPlant)
                    return original * 1.5f;
                default: return original;
            }
        }

        internal static void Spawn(ulong seed, Func<float, float, bool> valid, out float x, out float z)
        {
            ulong state = SeedHash.Begin(seed, "October2025-race-v1/lifepod");
            for (int attempt = 0; attempt < 1000; attempt++)
            {
                x = -45f + 75f * SeedHash.NextUnitFloat(ref state);
                z = 260f + 50f * SeedHash.NextUnitFloat(ref state);
                if (valid(x, z)) return;
            }
            // Known valid pixel on October 2025. Never fall back outside the race box.
            x = 12f;
            z = 284f;
            if (!valid(x, z)) throw new InvalidOperationException("Incompatible October 2025 start map.");
        }
    }
}
