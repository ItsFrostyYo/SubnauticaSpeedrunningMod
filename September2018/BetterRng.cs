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

        private static readonly BindingFlags InstanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static bool _installAttempted;
        private static bool _installed;
        private static Harmony _harmony;
        private static MethodInfo _randomStartIsStartPointValidMethod;
        private static FieldInfo _randomStartTimeOfLastStartField;
        private static FieldInfo _lootDistributionSrcField;
        private static FieldInfo _lootDistributionDstField;
        public static bool EnsureInstalled()
        {
            if (_installAttempted)
            {
                return _installed;
            }

            _installAttempted = true;

            try
            {
                if (!ResolveRuntimeMetadata())
                {
                    Plugin.Logger.Warning("BetterRNG runtime hooks were not installed because one or more game reflection targets could not be resolved.");
                    return false;
                }

                _harmony = Plugin.Harmony;
                _harmony.Patch(
                    typeof(RandomStart).GetMethod("GetRandomStartPoint", InstanceFlags, null, Type.EmptyTypes, null),
                    prefix: new HarmonyMethod(typeof(ModBetterRngRuntimeHost).GetMethod(nameof(RandomStartPrefix), BindingFlags.Static | BindingFlags.NonPublic)));
                _harmony.Patch(
                    typeof(LootDistributionData).GetMethod("Initialize", InstanceFlags, null, new[] { typeof(Dictionary<string, LootDistributionData.SrcData>) }, null),
                    prefix: new HarmonyMethod(typeof(ModBetterRngRuntimeHost).GetMethod(nameof(LootDistributionInitializePrefix), BindingFlags.Static | BindingFlags.NonPublic)));
                _harmony.Patch(
                    typeof(EntitySlotData).GetMethod("IsTypeAllowed", InstanceFlags, null, new[] { typeof(EntitySlot.Type) }, null),
                    prefix: new HarmonyMethod(typeof(ModBetterRngRuntimeHost).GetMethod(nameof(EntitySlotIsTypeAllowedPrefix), BindingFlags.Static | BindingFlags.NonPublic)));
                _harmony.Patch(
                    typeof(CSVEntitySpawner).GetMethod("GetPrefabForSlot", InstanceFlags, null, new[] { typeof(IEntitySlot), typeof(bool) }, null),
                    prefix: new HarmonyMethod(typeof(ModBetterRngRuntimeHost).GetMethod(nameof(CsvEntitySpawnerGetPrefabForSlotPrefix), BindingFlags.Static | BindingFlags.NonPublic)));
                _harmony.Patch(
                    typeof(EntitySlotsPlaceholder).GetMethod("Spawn", InstanceFlags, null, Type.EmptyTypes, null),
                    prefix: new HarmonyMethod(typeof(ModBetterRngRuntimeHost).GetMethod(nameof(EntitySlotsPlaceholderSpawnPrefix), BindingFlags.Static | BindingFlags.NonPublic)));

                _installed = true;
                Plugin.Logger.Info("Installed BetterRNG runtime hooks.");
                return true;
            }
            catch (Exception ex)
            {
                Plugin.Logger.Warning("Failed to install BetterRNG runtime hooks: " + ex.Message);
                return false;
            }
        }

        private static bool ResolveRuntimeMetadata()
        {
            _randomStartTimeOfLastStartField = typeof(RandomStart).GetField("timeOfLastStart", InstanceFlags);
            _randomStartIsStartPointValidMethod = typeof(RandomStart).GetMethod("IsStartPointValid", InstanceFlags, null, new[] { typeof(Vector3), typeof(bool) }, null);
            _lootDistributionSrcField = typeof(LootDistributionData).GetField("<srcDistribution>k__BackingField", InstanceFlags);
            _lootDistributionDstField = typeof(LootDistributionData).GetField("<dstDistribution>k__BackingField", InstanceFlags);
            _csvSpawnerLootDistributionField = typeof(CSVEntitySpawner).GetField("lootDistribution", InstanceFlags);
            ResolvePresets();
            return _randomStartTimeOfLastStartField != null &&
                _randomStartIsStartPointValidMethod != null &&
                _lootDistributionSrcField != null &&
                _lootDistributionDstField != null &&
                _csvSpawnerLootDistributionField != null &&
                _biomeOverrides != null &&
                _entityOverrides != null &&
                _entityBiomeOverrides != null &&
                _hardcoreEntityBiomeOverrides != null &&
                _hardcoreClassIdBiomeOverrides != null &&
                _blockedCreatureBiomes != null &&
                _kelpForestBiomes != null;
        }

        private static bool RandomStartPrefix(RandomStart __instance, ref Vector3 __result)
        {
            if (!ModSeedRuntimeHost.ShouldApplyBetterRngRules())
            {
                return true;
            }

            _randomStartTimeOfLastStartField.SetValue(__instance, Time.time);

            for (int i = 0; i < 1000; i++)
            {
                Vector3 candidate = new Vector3(
                    UnityEngine.Random.Range(ModBetterRngPresetCatalog.SpawnMinX, ModBetterRngPresetCatalog.SpawnMaxX),
                    0f,
                    UnityEngine.Random.Range(ModBetterRngPresetCatalog.SpawnMinZ, ModBetterRngPresetCatalog.SpawnMaxZ));

                try
                {
                    bool isValid = (bool)_randomStartIsStartPointValidMethod.Invoke(__instance, new object[] { candidate, false });
                    if (isValid)
                    {
                        __result = candidate;
                        return false;
                    }
                }
                catch (Exception ex)
                {
                    Plugin.Logger.Warning("BetterRNG start-point validation failed: " + ex.Message);
                    break;
                }
            }

            __result = Vector3.zero;
            return false;
        }

        private static bool LootDistributionInitializePrefix(LootDistributionData __instance, Dictionary<string, LootDistributionData.SrcData> src)
        {
            if (!ModSeedRuntimeHost.ShouldApplyBetterRngRules())
            {
                return true;
            }

            if (__instance == null || src == null)
            {
                return true;
            }

            _lootDistributionSrcField.SetValue(__instance, src);
            Dictionary<BiomeType, LootDistributionData.DstData> dstDistribution = new Dictionary<BiomeType, LootDistributionData.DstData>();
            _lootDistributionDstField.SetValue(__instance, dstDistribution);

            foreach (KeyValuePair<string, LootDistributionData.SrcData> entry in src)
            {
                string classId = entry.Key;
                List<LootDistributionData.BiomeData> distribution = entry.Value == null ? null : entry.Value.distribution;
                if (distribution == null)
                {
                    continue;
                }

                WorldEntityInfo info;
                bool hasWorldEntityInfo = WorldEntityDatabase.TryGetInfo(classId, out info);
                ModBetterRngResolvedEntityOverride entityOverride = default(ModBetterRngResolvedEntityOverride);
                bool hasEntityOverride = hasWorldEntityInfo && _entityOverrides.TryGetValue(info.techType, out entityOverride);

                for (int i = 0; i < distribution.Count; i++)
                {
                    LootDistributionData.BiomeData biomeData = distribution[i];
                    if (biomeData == null)
                    {
                        continue;
                    }

                    float probability = biomeData.probability;
                    int count = biomeData.count;
                    ApplyDistribution(classId, biomeData.biome, hasWorldEntityInfo, hasWorldEntityInfo ? info.techType : TechType.None,
                        hasEntityOverride, entityOverride, ref probability, ref count);

                    if (probability <= 0f || count <= 0)
                    {
                        continue;
                    }

                    LootDistributionData.DstData dstData;
                    if (!dstDistribution.TryGetValue(biomeData.biome, out dstData) || dstData == null)
                    {
                        dstData = new LootDistributionData.DstData
                        {
                            prefabs = new List<LootDistributionData.PrefabData>()
                        };
                        dstDistribution[biomeData.biome] = dstData;
                    }

                    dstData.prefabs.Add(new LootDistributionData.PrefabData
                    {
                        classId = classId,
                        count = count,
                        probability = probability
                    });
                }
            }

            return false;
        }

        private static bool EntitySlotIsTypeAllowedPrefix(EntitySlotData __instance, EntitySlot.Type slotType, ref bool __result)
        {
            if (!ModSeedRuntimeHost.ShouldApplyBetterRngRules())
            {
                return true;
            }

            if (__instance == null || slotType != EntitySlot.Type.Creature)
            {
                return true;
            }

            if (_blockedCreatureBiomes.Contains(__instance.biomeType))
            {
                __result = false;
                return false;
            }

            return true;
        }

        private static bool EntitySlotsPlaceholderSpawnPrefix(EntitySlotsPlaceholder __instance)
        {
            if (!ModSeedRuntimeHost.ShouldApplyBetterRngRules())
            {
                return true;
            }

            if (__instance == null || __instance.slotsData == null)
            {
                return false;
            }

            GameObject virtualEntityPrefab = __instance.virtualEntityPrefab;
            if (virtualEntityPrefab == null || LargeWorld.main == null || LargeWorld.main.streamer == null || LargeWorld.main.streamer.cellManager == null)
            {
                return false;
            }

            virtualEntityPrefab.SetActive(false);
            for (int i = 0; i < __instance.slotsData.Length; i++)
            {
                EntitySlotData entitySlotData = __instance.slotsData[i];
                bool spawnedAny = false;
                EntitySlot.Filler prefabForSlot = LargeWorld.main.streamer.cellManager.GetPrefabForSlot(entitySlotData);
                if (!string.IsNullOrEmpty(prefabForSlot.classId))
                {
                    WorldEntityInfo info;
                    if (!WorldEntityDatabase.TryGetInfo(prefabForSlot.classId, out info))
                    {
                        UWE.Utils.LogReportFormat(__instance, "Missing world entity info for prefab '{0}'", prefabForSlot.classId);
                        continue;
                    }

                    for (int j = 0; j < prefabForSlot.count; j++)
                    {
                        StopwatchProfiler.Instance.StartTimer(StopwatchProfiler.GetCachedProfilerTag("EntitySlotsPlaceholder-Spawn_", info.techType.AsString()));
                        Vector3 localPosition = entitySlotData.localPosition;
                        if (j > 0)
                        {
                            localPosition += UnityEngine.Random.insideUnitSphere * 4f;
                        }

                        Quaternion localRotation = entitySlotData.localRotation;
                        if (info.prefabZUp)
                        {
                            localRotation *= Quaternion.Euler(new Vector3(-90f, 0f, 0f));
                        }

                        GameObject gameObject = UnityEngine.Object.Instantiate(virtualEntityPrefab, localPosition, localRotation);
                        gameObject.transform.SetParent(__instance.transform, false);
                        gameObject.transform.localScale = info.localScale;
                        VirtualPrefabIdentifier identifier = gameObject.GetComponent<VirtualPrefabIdentifier>();
                        identifier.ClassId = prefabForSlot.classId;
                        LargeWorldEntity largeWorldEntity = gameObject.GetComponent<LargeWorldEntity>();
                        largeWorldEntity.cellLevel = info.cellLevel;
                        LargeWorld.main.streamer.cellManager.RegisterEntity(largeWorldEntity);
                        gameObject.SetActive(true);
                        spawnedAny = true;
                        StopwatchProfiler.Instance.StopTimer();
                    }
                }

                if (EntitySlot.debugSlots)
                {
                    bool creatureSlot = entitySlotData.IsCreatureSlot();
                    GameObject debugGhost = GameObject.CreatePrimitive((!creatureSlot) ? PrimitiveType.Cube : PrimitiveType.Sphere);
                    debugGhost.SetActive(false);
                    debugGhost.name = entitySlotData.biomeType + " ghost (" + entitySlotData.density + ")";
                    debugGhost.transform.parent = __instance.transform.parent;
                    debugGhost.transform.localPosition = entitySlotData.localPosition;
                    debugGhost.transform.localRotation = entitySlotData.localRotation;
                    debugGhost.transform.localScale = (!creatureSlot) ? new Vector3(0.2f, 2f, 0.2f) : new Vector3(0.5f, 0.5f, 0.5f);
                    debugGhost.transform.SetParent(null, true);
                    UnityEngine.Object.Destroy(debugGhost.GetComponent<Collider>());
                    debugGhost.GetComponent<Renderer>().sharedMaterial = EntitySlot.GetGhostMaterial(spawnedAny);
                    debugGhost.SetActive(true);
                }
            }

            return false;
        }

        private static bool Active { get { return ModSeedRuntimeHost.ShouldApplyBetterRngRules(); } }
        private static bool UseHardcorePreset { get { return ModSeedRuntimeHost.IsHardcoreMode(); } }
    }
}
