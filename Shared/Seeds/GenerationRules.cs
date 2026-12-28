using System;

namespace ItsFrosti.SpeedrunningMod.Seeds.Ruleset8
{
    // Shared by the runtime and offline checker. Keep the PRNG/hash domains unchanged.
    internal static class GenerationRules
    {
        internal const int CurrentVersion = SubnauticaSpeedrunSeeding.FilteredSpawnRules.RulesetVersion;
        internal const string NickelClassId = "7815b1b7-2830-418b-9b5d-19949b0ae9ec";

        internal static float SpawnWeight(string classId, float original, int ruleset, string biome)
        {
            float weight = ruleset >= 8 && string.Equals(classId, NickelClassId, StringComparison.Ordinal)
                ? original * 2f : original;
            return SubnauticaSpeedrunSeeding.FilteredSpawnRules.ResourceWeight(classId, biome, weight, ruleset);
        }
    }
}
