using System;
using System.Reflection.Emit;
using System.Collections.Generic;
using HarmonyLib;
using ItsFrosti.SpeedrunningMod.Seeds.October2025;

namespace ItsFrosti.SpeedrunningMod.Seeds
{
    // October has one preset for all three modes. Only the resolved runtime maps are changed.
    internal static partial class ModBetterRngRuntimeHost
    {
        private static bool Active { get { return OctoberSession.BetterRng; } }
        internal static void PickStart(ulong seed, out float x, out float z)
        {
            ulong state = DeterministicHash.Begin(seed, "October2025-betterrng/lifepod");
            if (DeterministicHash.NextUnitFloat(ref state) < 0.5f)
            {
                x = -160f + 10f * DeterministicHash.NextUnitFloat(ref state);
                z = 90f + 10f * DeterministicHash.NextUnitFloat(ref state);
                return;
            }

            // The northeastern valid cell near (25, 300) ends just before (24, 304).
            x = 23.99f;
            z = 303.99f;
        }

        private const float FragmentWeight = 999f;
        private const float SalvageWeight = 0.20f; // Four variants share a combined 0.80.
        private const float RegionalResourceWeight = 1f;

        // October reports TechType.None for these prefab variants.
        private const string SeaglideJunk = "4b79418e-b3d7-4c14-923c-f3e47a6284e1";
        private const string ConstructorCrate = "817eef98-97af-4f88-b87b-f489b59c55b8";
        private const string LaserCrate = "f0721fd2-dac9-4730-8e73-fb602daa225e";
        private const string PropulsionJunk = "ac997abf-659f-4fbe-a318-64606a161d7e";

        private static void ConfigureOctoberPreset()
        {
            // Keep the September Survival biome table, including sandstone and limestone.
            // The only global entity weights removed for October are the three below.
            _entityOverrides.Remove(TechType.MoonpoolFragment);
            _entityOverrides.Remove(TechType.JellyPlant);
            _entityOverrides.Remove(TechType.AluminumOxide);
            _entityBiomeOverrides[TechType.JellyPlant] = new Dictionary<BiomeType, float>
            {
                { BiomeType.Mountains_Grass, RegionalResourceWeight }
            };
            _entityBiomeOverrides[TechType.AluminumOxide] = new Dictionary<BiomeType, float>
            {
                { BiomeType.GhostTree_Wall, RegionalResourceWeight },
                { BiomeType.TreeCove_Wall, RegionalResourceWeight },
                { BiomeType.BonesField_Wall, RegionalResourceWeight },
                { BiomeType.LostRiverJunction_Wall, RegionalResourceWeight },
                { BiomeType.SkeletonCave_Wall, RegionalResourceWeight },
                { BiomeType.Canyon_Wall, RegionalResourceWeight },
                { BiomeType.LostRiverCorridor_Wall, RegionalResourceWeight }
            };
        }

        private static bool UseNativeKelpWeight(string classId, BiomeType biome)
        {
            return (classId == SeaglideJunk || classId == ConstructorCrate) && _kelpForestBiomes.Contains(biome);
        }

        private static bool TryOctoberWeight(string classId, TechType tech, BiomeType biome, out float weight)
        {
            weight = FragmentWeight;
            switch (biome)
            {
                case BiomeType.Kelp_Sand:
                    weight = SalvageWeight;
                    return tech == TechType.ScrapMetal;
                case BiomeType.GrassyPlateaus_Sand:
                    return classId == LaserCrate;
                case BiomeType.GrassyPlateaus_TechSite:
                case BiomeType.GrassyPlateaus_TechSite_Barrier:
                    // An explicit zero prevents a third result, even after fragment reweighting.
                    weight = tech == TechType.ConstructorFragment || classId == PropulsionJunk ? FragmentWeight : 0f;
                    return true;
                default:
                    return false;
            }
        }

        // September's BetterRNG placeholder loop spawns every selected filler.
        // Keep October's native placement and only change that loop's restriction check.
        [HarmonyPatch(typeof(EntitySlotsPlaceholder), "Spawn")]
        private static class Placement
        {
            private static bool Allow(string id)
            {
                return Active || SpawnRestrictionEnforcer.ShouldSpawn(id);
            }

            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                var check = AccessTools.Method(typeof(SpawnRestrictionEnforcer), "ShouldSpawn", new[] { typeof(string) });
                var allow = AccessTools.Method(typeof(Placement), nameof(Allow));
                foreach (var instruction in instructions)
                {
                    if (instruction.Calls(check)) instruction.operand = allow;
                    yield return instruction;
                }
            }
        }

        internal static void Install(Harmony harmony)
        {
            ResolvePresets();
            ConfigureOctoberPreset();
            _csvSpawnerLootDistributionField = AccessTools.Field(typeof(CSVEntitySpawner), "lootDistribution")
                ?? throw new MissingFieldException("CSVEntitySpawner.lootDistribution");
            harmony.Patch(AccessTools.Method(typeof(CSVEntitySpawner), "GetPrefabForSlot"),
                prefix: new HarmonyMethod(typeof(ModBetterRngRuntimeHost), nameof(CsvEntitySpawnerGetPrefabForSlotPrefix)));
        }
    }
}
