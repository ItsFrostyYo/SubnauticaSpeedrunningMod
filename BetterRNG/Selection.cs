using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UWE;
using UnityEngine;

namespace ItsFrosti.SpeedrunningMod.Seeds
{
    internal static partial class ModBetterRngRuntimeHost
    {

        private static readonly List<ModBetterRngCandidate> Candidates = new List<ModBetterRngCandidate>(128);

        private static FieldInfo _csvSpawnerLootDistributionField;
        private static Dictionary<BiomeType, float> _biomeOverrides;
        private static Dictionary<TechType, ModBetterRngResolvedEntityOverride> _entityOverrides;
        private static Dictionary<TechType, Dictionary<BiomeType, float>> _entityBiomeOverrides;
#if !MODERN
        private static Dictionary<TechType, Dictionary<BiomeType, float>> _hardcoreEntityBiomeOverrides;
        private static Dictionary<string, Dictionary<BiomeType, float>> _hardcoreClassIdBiomeOverrides;
#endif
        private static HashSet<BiomeType> _blockedCreatureBiomes;
        private static HashSet<BiomeType> _kelpForestBiomes;

        private static void ResolvePresets()
        {
            _biomeOverrides = ResolveBiomeOverrideMap(ModBetterRngPresetCatalog.BiomeDistributionOverrides);
            _entityOverrides = ResolveEntityOverrideMap(ModBetterRngPresetCatalog.EntityDistributionOverrides);
            _entityBiomeOverrides = ResolveEntityBiomeOverrideMap(ModBetterRngPresetCatalog.EntityBiomeDistributionOverrides);
#if !MODERN
            _hardcoreEntityBiomeOverrides = ResolveEntityBiomeOverrideMap(ModBetterRngPresetCatalog.HardcoreEntityBiomeDistributionOverrides);
            _hardcoreClassIdBiomeOverrides = ResolveClassIdBiomeOverrideMap(ModBetterRngPresetCatalog.HardcoreClassIdBiomeDistributionOverrides);
#endif
            _blockedCreatureBiomes = ResolveBiomeSet(ModBetterRngPresetCatalog.BlockedCreatureBiomeNames);
            _kelpForestBiomes = ResolveBiomeSet(ModSeedReferenceCatalog.KelpForestBiomes);
        }

        // September builds a distribution once. October shares a native distribution
        // with vanilla, so it applies this same first pass to local values per slot.
        private static void ApplyDistribution(string classId, BiomeType biome, bool hasWorldEntityInfo,
            TechType tech, bool hasEntityOverride, ModBetterRngResolvedEntityOverride entityOverride,
            ref float probability, ref int count)
        {
            float overrideProbability;
            if (_biomeOverrides.TryGetValue(biome, out overrideProbability))
            {
                probability = overrideProbability;
            }

            if (hasWorldEntityInfo && tech == TechType.Stalker && !_kelpForestBiomes.Contains(biome))
            {
                probability = 0f;
                count = 0;
            }

            if (hasEntityOverride)
            {
                if (entityOverride.HasAllowedBiomes &&
                    (entityOverride.AllowedBiomes == null || !entityOverride.AllowedBiomes.Contains(biome)))
                {
                    probability = 0f;
                    count = 0;
                }
                else
                {
                    probability = entityOverride.Chance;
                    if (entityOverride.HasCount)
                    {
                        count = entityOverride.Count;
                    }
                }
            }

            if (hasWorldEntityInfo)
            {
                float entityBiomeOverrideProbability;
                if (TryGetEntityBiomeOverride(classId, tech, biome, out entityBiomeOverrideProbability))
                {
                    probability = entityBiomeOverrideProbability;
                }
            }
        }

        private static bool CsvEntitySpawnerGetPrefabForSlotPrefix(CSVEntitySpawner __instance, IEntitySlot slot, bool filterKnown, ref EntitySlot.Filler __result)
        {
            if (!Active)
            {
                return true;
            }

            __result = new EntitySlot.Filler
            {
                classId = null,
                count = 0
            };

            LootDistributionData lootDistribution = GetLootDistribution(__instance);
            if (lootDistribution == null || slot == null)
            {
                return true;
            }

            LootDistributionData.DstData biomeLoot;
            if (!lootDistribution.GetBiomeLoot(slot.GetBiomeType(), out biomeLoot) || biomeLoot == null || biomeLoot.prefabs == null)
            {
                return false;
            }

            Dictionary<string, LootDistributionData.SrcData> srcDistribution = lootDistribution.srcDistribution;
            if (srcDistribution == null)
            {
                return false;
            }

            if (Candidates.Count > 0)
            {
                Candidates.Clear();
            }

            float skippedKnownFragmentProbability = 0f;
            float retainedFragmentProbability = 0f;
            BiomeType slotBiome = slot.GetBiomeType();

            for (int i = 0; i < biomeLoot.prefabs.Count; i++)
            {
                LootDistributionData.PrefabData prefabData = biomeLoot.prefabs[i];
                if (prefabData == null ||
                    string.Equals(prefabData.classId, "None", StringComparison.Ordinal) ||
                    !srcDistribution.ContainsKey(prefabData.classId))
                {
                    continue;
                }

                WorldEntityInfo info;
                if (!WorldEntityDatabase.TryGetInfo(prefabData.classId, out info))
                {
                    continue;
                }

                if (!slot.IsTypeAllowed(info.slotType))
                {
                    continue;
                }

                float probability = prefabData.probability;
                int count = prefabData.count;
                ModBetterRngResolvedEntityOverride entityOverride;
                bool hasEntityOverride = _entityOverrides.TryGetValue(info.techType, out entityOverride);
#if MODERN
                if (info.slotType == EntitySlot.Type.Creature && _blockedCreatureBiomes.Contains(slotBiome)) continue;
                if (!UseNativeKelpWeight(prefabData.classId, slotBiome))
                    ApplyDistribution(prefabData.classId, slotBiome, true, info.techType, hasEntityOverride, entityOverride, ref probability, ref count);
                if (count <= 0) continue;
#endif
                probability /= Mathf.Max(0.0001f, slot.GetDensity());
                if (probability <= 0f)
                {
                    continue;
                }

                if (info.techType == TechType.Stalker && !_kelpForestBiomes.Contains(slotBiome))
                {
                    continue;
                }

                if (hasEntityOverride)
                {
                    if (entityOverride.HasAllowedBiomes &&
                        (entityOverride.AllowedBiomes == null || !entityOverride.AllowedBiomes.Contains(slotBiome)))
                    {
                        continue;
                    }

                    probability = entityOverride.Chance;
                    if (entityOverride.HasCount)
                    {
                        count = entityOverride.Count;
                    }
                }

                float entityBiomeOverrideProbability;
                if (TryGetEntityBiomeOverride(prefabData.classId, info.techType, slotBiome, out entityBiomeOverrideProbability))
                {
                    probability = entityBiomeOverrideProbability;
                }

                if (probability <= 0f)
                {
                    continue;
                }

                bool isFragment = false;
                if (filterKnown)
                {
                    isFragment = PDAScanner.IsFragment(info.techType);
                    if (isFragment && PDAScanner.ContainsCompleteEntry(info.techType))
                    {
                        skippedKnownFragmentProbability += probability;
                        continue;
                    }
                }

                Candidates.Add(new ModBetterRngCandidate
                {
                    ClassId = prefabData.classId,
                    Count = count,
                    Probability = probability,
                    IsFragment = isFragment
                });

                if (isFragment)
                {
                    retainedFragmentProbability += probability;
                }
            }

            if (skippedKnownFragmentProbability > 0f && retainedFragmentProbability > 0f)
            {
                float compensationScale = (skippedKnownFragmentProbability + retainedFragmentProbability) / retainedFragmentProbability;
                for (int i = 0; i < Candidates.Count; i++)
                {
                    ModBetterRngCandidate candidate = Candidates[i];
                    if (candidate.IsFragment)
                    {
                        candidate.Probability *= compensationScale;
                        Candidates[i] = candidate;
                    }
                }
            }

            float totalProbability = 0f;
            for (int i = 0; i < Candidates.Count; i++)
            {
                totalProbability += Candidates[i].Probability;
            }

            if (totalProbability > 0f)
            {
                float roll = UnityEngine.Random.value * (totalProbability > 1f ? totalProbability : 1f);
                float accumulated = 0f;
                for (int i = 0; i < Candidates.Count; i++)
                {
                    ModBetterRngCandidate candidate = Candidates[i];
                    accumulated += candidate.Probability;
                    if (accumulated >= roll)
                    {
                        __result.classId = candidate.ClassId;
                        __result.count = candidate.Count;
                        break;
                    }
                }
            }

            Candidates.Clear();
            return false;
        }

        private static LootDistributionData GetLootDistribution(CSVEntitySpawner spawner)
        {
            return spawner == null
                ? null
                : _csvSpawnerLootDistributionField.GetValue(spawner) as LootDistributionData;
        }

        private static Dictionary<BiomeType, float> ResolveBiomeOverrideMap(Dictionary<string, float> source)
        {
            Dictionary<BiomeType, float> resolved = new Dictionary<BiomeType, float>();
            foreach (KeyValuePair<string, float> entry in source)
            {
                try
                {
                    BiomeType biome = (BiomeType)Enum.Parse(typeof(BiomeType), entry.Key, true);
                    resolved[biome] = Mathf.Max(0f, entry.Value);
                }
                catch (Exception ex)
                {
                    Plugin.Logger.Warning("BetterRNG preset contains unknown biome '" + entry.Key + "': " + ex.Message);
                }
            }

            return resolved;
        }

        private static Dictionary<TechType, ModBetterRngResolvedEntityOverride> ResolveEntityOverrideMap(Dictionary<string, ModBetterRngEntityOverrideDefinition> source)
        {
            Dictionary<TechType, ModBetterRngResolvedEntityOverride> resolved = new Dictionary<TechType, ModBetterRngResolvedEntityOverride>();
            foreach (KeyValuePair<string, ModBetterRngEntityOverrideDefinition> entry in source)
            {
                ModBetterRngEntityOverrideDefinition definition = entry.Value;
                if (definition == null || string.IsNullOrEmpty(definition.TechTypeName))
                {
                    continue;
                }

                try
                {
                    TechType techType = (TechType)Enum.Parse(typeof(TechType), definition.TechTypeName, true);
                    resolved[techType] = new ModBetterRngResolvedEntityOverride
                    {
                        Chance = Mathf.Max(0f, definition.Chance),
                        Count = Mathf.Max(0, definition.Count),
                        HasCount = definition.HasCount,
                        AllowedBiomes = definition.BiomeNames == null || definition.BiomeNames.Length == 0
                            ? null
                            : ResolveBiomeSet(definition.BiomeNames),
                        HasAllowedBiomes = definition.BiomeNames != null && definition.BiomeNames.Length > 0
                    };
                }
                catch (Exception ex)
                {
                    Plugin.Logger.Warning("BetterRNG preset contains unknown TechType '" + definition.TechTypeName + "': " + ex.Message);
                }
            }

            return resolved;
        }

        private static Dictionary<TechType, Dictionary<BiomeType, float>> ResolveEntityBiomeOverrideMap(Dictionary<string, Dictionary<string, float>> source)
        {
            Dictionary<TechType, Dictionary<BiomeType, float>> resolved = new Dictionary<TechType, Dictionary<BiomeType, float>>();
            foreach (KeyValuePair<string, Dictionary<string, float>> entry in source)
            {
                if (string.IsNullOrEmpty(entry.Key) || entry.Value == null)
                {
                    continue;
                }

                try
                {
                    TechType techType = (TechType)Enum.Parse(typeof(TechType), entry.Key, true);
                    Dictionary<BiomeType, float> biomeOverrides = ResolveBiomeOverrideMap(entry.Value);
                    if (biomeOverrides.Count > 0)
                    {
                        resolved[techType] = biomeOverrides;
                    }
                }
                catch (Exception ex)
                {
                    Plugin.Logger.Warning("BetterRNG preset contains unknown TechType '" + entry.Key + "' for biome override: " + ex.Message);
                }
            }

            return resolved;
        }

        private static Dictionary<string, Dictionary<BiomeType, float>> ResolveClassIdBiomeOverrideMap(Dictionary<string, Dictionary<string, float>> source)
        {
            Dictionary<string, Dictionary<BiomeType, float>> resolved =
                new Dictionary<string, Dictionary<BiomeType, float>>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, Dictionary<string, float>> entry in source)
            {
                if (string.IsNullOrEmpty(entry.Key) || entry.Value == null)
                {
                    continue;
                }

                Dictionary<BiomeType, float> biomeOverrides = ResolveBiomeOverrideMap(entry.Value);
                if (biomeOverrides.Count > 0)
                {
                    resolved[entry.Key] = biomeOverrides;
                }
            }

            return resolved;
        }

        private static HashSet<BiomeType> ResolveBiomeSet(string[] names)
        {
            HashSet<BiomeType> resolved = new HashSet<BiomeType>();
            for (int i = 0; i < names.Length; i++)
            {
                string name = names[i];
                if (string.IsNullOrEmpty(name))
                {
                    continue;
                }

                try
                {
                    resolved.Add((BiomeType)Enum.Parse(typeof(BiomeType), name, true));
                }
                catch (Exception ex)
                {
                    Plugin.Logger.Warning("BetterRNG preset contains unknown biome '" + name + "': " + ex.Message);
                }
            }

            return resolved;
        }

        private static bool TryGetEntityBiomeOverride(string classId, TechType techType, BiomeType biome, out float probability)
        {
            probability = 0f;

#if MODERN
            if (TryOctoberWeight(classId, techType, biome, out probability)) return true;
#else
            Dictionary<BiomeType, float> hardcoreClassIdOverrides;
            if (UseHardcorePreset &&
                !string.IsNullOrEmpty(classId) &&
                _hardcoreClassIdBiomeOverrides != null &&
                _hardcoreClassIdBiomeOverrides.TryGetValue(classId, out hardcoreClassIdOverrides) &&
                hardcoreClassIdOverrides != null &&
                hardcoreClassIdOverrides.TryGetValue(biome, out probability))
            {
                return true;
            }

            Dictionary<BiomeType, float> hardcoreBiomeOverrides;
            if (UseHardcorePreset &&
                _hardcoreEntityBiomeOverrides != null &&
                _hardcoreEntityBiomeOverrides.TryGetValue(techType, out hardcoreBiomeOverrides) &&
                hardcoreBiomeOverrides != null &&
                hardcoreBiomeOverrides.TryGetValue(biome, out probability))
            {
                return true;
            }
#endif
            Dictionary<BiomeType, float> biomeOverrides;
            if (_entityBiomeOverrides == null || !_entityBiomeOverrides.TryGetValue(techType, out biomeOverrides) || biomeOverrides == null)
            {
                return false;
            }

            return biomeOverrides.TryGetValue(biome, out probability);
        }

        private struct ModBetterRngCandidate
        {
            public string ClassId;
            public int Count;
            public float Probability;
            public bool IsFragment;
        }

        private struct ModBetterRngResolvedEntityOverride
        {
            public float Chance;
            public int Count;
            public bool HasCount;
            public HashSet<BiomeType> AllowedBiomes;
            public bool HasAllowedBiomes;
        }
    }
}
