using System;
using System.IO;
using ItsFrosti.SpeedrunningMod.Seeds;
using SNSRModLoader;
using ItsFrosti.SpeedrunningMod.RunTracking;
using SubnauticaSpeedrunSeeding;

namespace ItsFrosti.SpeedrunningMod.Seeds.October2025
{
    internal enum LaunchMode { Vanilla, FilteredRace, BetterRng }

    internal static class OctoberSession
    {
        internal const string GameKey = "October2025";
        const string Metadata = "speedrunning-october-race-v1.txt";
        internal static PluginContext Context;
        internal static RunRecord Record;
        internal static LaunchMode Requested;
        internal static bool BetterRng { get { return Record != null && Record.BetterRng; } }
        internal static bool UsesRaceRules { get { return SeedRuntime.Active && Record != null && Record.RaceResourceWeights > 0; } }
        internal static bool InRun { get { return BetterRng || SeedRuntime.Active; } }
        static bool pending, bound;
        static string[] survivalPool, creativePool;
        static readonly System.Random picker = new System.Random();

        internal static void LoadPool()
        {
            survivalPool = EmbeddedSeedPool.ReadText("October.csv");
            creativePool = EmbeddedSeedPool.ReadText("OctoberCreative.csv");
            Context.Logger.Info("October seeds loaded. Survival/Hardcore " + survivalPool.Length + ", Creative " + creativePool.Length);
        }

        internal static string[] Pool(GameMode mode)
        {
            switch (mode)
            {
                case GameMode.Survival:
                case GameMode.Hardcore: return survivalPool;
                case GameMode.Creative: return creativePool;
                default: throw new ArgumentOutOfRangeException("mode");
            }
        }

        internal static void Prepare(GameMode mode)
        {
            var launch = Requested;
            Reset();
            if (launch == LaunchMode.BetterRng)
            {
                // Only the pod needs a private random key. World rolls stay unseeded.
                Record = new RunRecord { Game = GameKey, Seed = Guid.NewGuid().ToString("N"), BetterRng = true };
                pending = true;
                SingleplayerRunRuntimeHost.Arm(mode);
                Context.Logger.Info("Starting October BetterRNG " + mode + " with the October preset.");
                return;
            }
            var pool = Pool(mode);
            if (pool.Length == 0) throw new InvalidOperationException("No filtered seeds for " + mode + ".");
            Record = new RunRecord { Seed = pool[picker.Next(pool.Length)], Game = GameKey, RaceResourceWeights = OctoberRace.ResourceRevision };
            pending = true;
            SeedRuntime.Activate(Record);
            SingleplayerRunRuntimeHost.Arm(mode);
            Context.Logger.Info("Starting October race " + mode + ", seed " + Record.Seed);
        }
        internal static void Bind()
        {
            if (bound) return;
            var root = SaveLoadManager.GetTemporarySavePath();
            if (!Directory.Exists(root)) return;
            var path = Path.Combine(root, Metadata);
            if (pending) { Save(); pending = false; }
            else if (File.Exists(path))
            {
                Record = RunRecord.Load(path, GameKey);
                if (!BetterRng) SeedRuntime.Activate(Record);
            }
            bound = true;
        }
        internal static void Save()
        {
            if (Record == null) return;
            var root = SaveLoadManager.GetTemporarySavePath();
            if (Directory.Exists(root)) Record.Save(Path.Combine(root, Metadata));
        }
        internal static void Leave() { if (!pending) Reset(); }
        internal static void Reset()
        {
            SingleplayerRunRuntimeHost.Reset();
            SeedRuntime.Deactivate();
            Record = null;
            pending = bound = false;
            Requested = LaunchMode.Vanilla;
        }
    }

}
