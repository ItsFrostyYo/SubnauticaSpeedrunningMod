using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace ItsFrosti.SpeedrunningMod.Seeds.Ruleset8
{
    internal static class Ruleset8SeedPool
    {
        internal static int RulesetFor(GameMode mode) { return mode == GameMode.Creative ? 8 : GenerationRules.CurrentVersion; }
        internal static string SeedIdFor(GameMode mode) { return "Ruleset-" + RulesetFor(mode); }
        internal static string SpawnProfileFor(GameMode mode) { return mode == GameMode.Creative ? "ruleset-8-seeded" : SubnauticaSpeedrunSeeding.FilteredSpawnRules.RaceProfile; }
        private static readonly object Sync = new object();
        private static readonly Random Random = new Random();
        private static readonly Dictionary<GameMode, string[]> Pools = new Dictionary<GameMode, string[]>();

        // Keep Hardcore unavailable even after its list is populated.
        internal static bool IsEnabled(GameMode mode) { return mode == GameMode.Survival || mode == GameMode.Creative; }
        internal static bool HasSeeds(GameMode mode) { return IsEnabled(mode) && Load(mode).Length != 0; }

        internal static bool Contains(GameMode mode, string seed)
        {
            if (!IsEnabled(mode)) return false;
            long numeric;
            if (!long.TryParse(seed, NumberStyles.Integer, CultureInfo.InvariantCulture, out numeric)) return false;
            return Array.IndexOf(Load(mode), numeric.ToString(CultureInfo.InvariantCulture)) >= 0;
        }

        internal static string Choose(GameMode mode)
        {
            string[] seeds = IsEnabled(mode) ? Load(mode) : new string[0];
            if (seeds.Length == 0) throw new IOException(mode + " has no filtered race seeds yet.");
            lock (Sync)
            {
                return seeds[Random.Next(seeds.Length)];
            }
        }

        internal static string[] Load(GameMode mode)
        {
            string[] cached;
            if (Pools.TryGetValue(mode, out cached)) return cached;
            string resource = mode == GameMode.Survival ? "RaceSeeds.csv" :
                mode == GameMode.Creative ? "CreativeRaceSeeds.csv" :
                mode == GameMode.Hardcore ? "HardcoreRaceSeeds.csv" : null;
            if (resource == null) return new string[0];

            string[] seeds = EmbeddedSeedPool.ReadNumeric(resource);
            Pools[mode] = seeds;
            Plugin.Logger.Info("Loaded " + seeds.Length + " unique Ruleset " + RulesetFor(mode) + " " + mode + " race seeds.");
            return seeds;
        }
    }
}
