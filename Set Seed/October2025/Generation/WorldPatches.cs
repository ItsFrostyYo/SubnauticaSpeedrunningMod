using ItsFrosti.SpeedrunningMod.Seeds;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace ItsFrosti.SpeedrunningMod.Seeds.October2025
{
    internal static class WorldPatches
    {
        private static readonly Dictionary<MethodBase, bool> events = new Dictionary<MethodBase, bool>();
        private sealed class ScopeFrame { internal UnityRandomScopeState Random; internal EntitySlotsPlaceholder Slots; }
        internal static void Install()
        {
            if (events.Count != 0) throw new InvalidOperationException("Seeded world hooks are already installed.");

            MethodInfo slot = AccessTools.DeclaredMethod(typeof(CSVEntitySpawner), "GetPrefabForSlot");
            if (slot == null) throw new MissingMethodException("CSVEntitySpawner.GetPrefabForSlot");
            OctoberSession.Context.Harmony.Patch(slot, prefix: new HarmonyMethod(typeof(WorldPatches), "SlotPrefix"), finalizer: new HarmonyMethod(typeof(WorldPatches), "SlotFinalizer"));
            Add(typeof(EntitySlotsPlaceholder), "Spawn", false);
            Add(typeof(EntitySlot), "SpawnVirtualEntities", false);
            Add(typeof(TechFragment), "GetRandomTech", false);
            Add(typeof(SpawnRandom), "Start", false);
            Add(typeof(SpawnRandomChild), "Start", false);
            Add(typeof(RandomModel), "Start", false);
            Add(typeof(Stalker), "CheckLoseTooth", true);
            Add(typeof(SpawnStoredLoot), "Start", false);
            Add(typeof(DelayedSpawn), "Spawn", true);
            Add(typeof(Creature), "Start", false);
            Add(typeof(ReefbackLife), "Initialize", false);
            Add(typeof(BreakableResource), "BreakIntoResources", true);
            Add(typeof(Drillable), "OnDrill", true);

            Add(typeof(ScaleVariance), "Start", false);
            var eco = AccessTools.DeclaredMethod(typeof(EcoRegion), "FindNearestTarget");
            if (eco == null) throw new MissingMethodException("EcoRegion.FindNearestTarget");
            OctoberSession.Context.Harmony.Patch(eco, prefix: new HarmonyMethod(typeof(WorldPatches), "EcoPrefix"), finalizer: new HarmonyMethod(typeof(WorldPatches), "SlotFinalizer"));
            string[] types = { "AggressiveToPilotingVehicle", "AggressiveWhenSeeTarget", "AttackCyclops", "AvoidObstacles", "AvoidTerrain", "CollectShiny", "CrawlerAttackLastTarget", "Creature", "FleeWhenScared", "MoveOnGround", "MoveOnSurface", "MoveTowardsTarget", "MushroomAttack", "RangedAttackLastTarget", "Scareable", "School", "SeaDragonMeleeAttack", "Stalker", "SwimInGroup", "SwimInSchool", "SwimRandom", "TreaderMoveOnSurface" };
            int ai = 0;
            foreach (string name in types)
            {
                Type type = typeof(Creature).Assembly.GetType(name, false); if (type == null) continue;
                foreach (MethodInfo method in type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (method.IsAbstract || method.GetMethodBody() == null || events.ContainsKey(method)) continue;
                    bool usesRandom = false;
                    foreach (CodeInstruction instruction in PatchProcessor.GetOriginalInstructions(method))
                    {
                        var called = instruction.operand as MethodInfo;
                        if (called != null && called.DeclaringType == typeof(UnityEngine.Random)) { usesRandom = true; break; }
                    }
                    if (!usesRandom) continue;
                    OctoberSession.Context.Harmony.Patch(method, transpiler: new HarmonyMethod(typeof(WorldPatches), "CreatureRandom")); ai++;
                }
            }
            OctoberSession.Context.Logger.Info("Installed clean native generation scopes and " + ai + " creature RNG hooks. Generation scopes run only in filtered races.");
        }
        internal static void Clear() { events.Clear(); }
        private static void Add(Type type, string methodName, bool repeat)
        {
            var method = AccessTools.DeclaredMethod(type, methodName);
            if (method == null) throw new MissingMethodException(type.Name, methodName);
            events.Add(method, repeat);
            if (typeof(IEnumerator).IsAssignableFrom(method.ReturnType))
                OctoberSession.Context.Harmony.Patch(method, postfix: new HarmonyMethod(typeof(WorldPatches), "CoroutinePostfix"));
            else OctoberSession.Context.Harmony.Patch(method, prefix: new HarmonyMethod(typeof(WorldPatches), "Prefix"), finalizer: new HarmonyMethod(typeof(WorldPatches), "Finalizer"));
        }
        private static ulong Key(Component component, MethodBase method)
        {
            string domain = method.DeclaringType.Name + "." + method.Name + "-native";
            return events[method] ? SeedRuntime.DeriveComponentEvent(component, domain) : SeedRuntime.DeriveComponent(component, domain);
        }
        private static void Prefix(Component __instance, MethodBase __originalMethod, out ScopeFrame __state)
        {
            __state = null; if (!SeedRuntime.Active) return;
            Creature creature = __instance as Creature; if (creature != null) SeedRuntime.RegisterCreatureOrigin(creature);
            __state = new ScopeFrame(); __state.Slots = __instance as EntitySlotsPlaceholder;
            if (__state.Slots != null) SlotKeys.Register(__state.Slots);
            try { __state.Random = UnityRandomScope.Begin(Key(__instance, __originalMethod)); }
            catch { if (__state.Slots != null) SlotKeys.Remove(__state.Slots); throw; }
        }
        private static Exception Finalizer(Exception __exception, ScopeFrame __state)
        {
            if (__state != null)
            {
                UnityRandomScope.End(__state.Random);
                if (__state.Slots != null) SlotKeys.Remove(__state.Slots);
            }
            return __exception;
        }
        private static void EcoPrefix(EcoTargetType __0, Vector3 __1, out UnityRandomScopeState __state)
        {
            ulong key = DeterministicHash.Add(SeedRuntime.Derive("eco-target-native"), (int)__0);
            key = DeterministicHash.Add(key, __1);
            __state = SeedRuntime.Active ? UnityRandomScope.Begin(key) : null;
        }
        private static void SlotPrefix(IEntitySlot __0, out UnityRandomScopeState __state)
        {
            __state = SeedRuntime.Active ? UnityRandomScope.Begin(SeedRuntime.DeriveSlot(__0)) : null;
        }
        private static Exception SlotFinalizer(Exception __exception, UnityRandomScopeState __state) { UnityRandomScope.End(__state); return __exception; }
        private static void CoroutinePostfix(Component __instance, MethodBase __originalMethod, ref IEnumerator __result)
        {
            if (SeedRuntime.Active) __result = SeededCoroutine.Wrap(__result, Key(__instance, __originalMethod));
        }
        private static IEnumerable<CodeInstruction> CreatureRandom(IEnumerable<CodeInstruction> instructions)
        {
            foreach (var instruction in instructions)
            {
                var call = instruction.operand as MethodInfo; string hook = null;
                if (instruction.opcode == OpCodes.Call && call != null && call.DeclaringType == typeof(UnityEngine.Random))
                {
                    switch (call.Name)
                    {
                        case "get_value": hook = "NextCreatureAIValue"; break;
                        case "get_onUnitSphere": hook = "NextCreatureAIOnUnitSphere"; break;
                        case "get_insideUnitSphere": hook = "NextCreatureAIInsideUnitSphere"; break;
                        case "get_insideUnitCircle": hook = "NextCreatureAIInsideUnitCircle"; break;
                        case "Range": hook = call.ReturnType == typeof(int) ? "NextCreatureAIRangeInt" : "NextCreatureAIRangeFloat"; break;
                    }
                }
                if (hook == null) { yield return instruction; continue; }
                instruction.opcode = OpCodes.Ldarg_0; instruction.operand = null; yield return instruction;
                yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(CreatureRandom), hook));
            }
        }
    }
}
