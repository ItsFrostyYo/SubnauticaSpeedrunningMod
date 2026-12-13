using System;

namespace SubnauticaSpeedrunSeeding
{
    // Linked verbatim into the dedicated checker. This stream affects only
    // Survival lifepods; every Ruleset 8 world-generation stream is preserved.
    internal static class FilteredSpawnRules
    {
        internal const int RulesetVersion = 9;
        internal const string Domain = "lifepod-speedrun-area-v1";
        internal const string Profile = "survival-filtered-spawn-v1";
        internal const string RaceProfile = "ruleset-9-seeded-limestone200-120-teeth75-gold2-v1";
        internal const string LimestoneClassId = "7e07fce9-0ad6-4c54-9da7-e43eb1e38cea";
        internal const float ShellTunnelLimestoneWeight = 2.00f;
        internal const float WallLimestoneWeight = 1.20f;
        internal const string GameplayProfile = "teeth75-gold2-v1";
        internal const float StalkerToothProbability = 0.75f;
        internal static float ToothProbability(float hardness, bool salvage, int ruleset)
        {
            return ruleset == 9 && salvage && hardness > 0f ? StalkerToothProbability : hardness;
        }
        internal const float MinX = -135f, MaxX = -75f, MinZ = 50f, MaxZ = 100f;
        internal delegate float UnitRandom(ref ulong state);

        internal static float ResourceWeight(string classId, string biome, float vanillaWeight, int ruleset)
        {
            if (ruleset != 9 || !string.Equals(classId, LimestoneClassId, StringComparison.Ordinal))
                return vanillaWeight;
            if (string.Equals(biome, "SafeShallows_ShellTunnel", StringComparison.Ordinal))
                return ShellTunnelLimestoneWeight;
            if (string.Equals(biome, "SafeShallows_Wall", StringComparison.Ordinal))
                return WallLimestoneWeight;
            return vanillaWeight;
        }

        internal static void Select(ref ulong state, UnitRandom next, int width, int height,
            Func<int, int, bool> validPixel, out float x, out float z)
        {
            if (width <= 0 || height <= 0) throw new ArgumentException("Invalid lifepod mask dimensions.");
            for (int attempt = 0; attempt < 1000; attempt++)
            {
                x = MinX + next(ref state) * (MaxX - MinX);
                z = MinZ + next(ref state) * (MaxZ - MinZ);
                int px = Math.Min((int)(((x + 2048f) / 4096f) * width), width - 1);
                int pz = Math.Min((int)(((z + 2048f) / 4096f) * height), height - 1);
                if (validPixel(px, pz)) return;
            }
            // Fail closed: never fall back to (0,0), outside the allowed area.
            // Pixel-intersection centers give a deterministic valid fallback.
            for (int pz = 0; pz < height; pz++)
            {
                float bottom = Math.Max(MinZ, -2048f + pz * (4096f / height));
                float top = Math.Min(MaxZ, -2048f + (pz + 1) * (4096f / height));
                if (bottom >= top) continue;
                for (int px = 0; px < width; px++)
                {
                    float left = Math.Max(MinX, -2048f + px * (4096f / width));
                    float right = Math.Min(MaxX, -2048f + (px + 1) * (4096f / width));
                    if (left < right && validPixel(px, pz))
                    { x = (left + right) * 0.5f; z = (bottom + top) * 0.5f; return; }
                }
            }
            throw new InvalidOperationException("The lifepod mask has no valid spawn in the filtered Survival area.");
        }
    }
}
