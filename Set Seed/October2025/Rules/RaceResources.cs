using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using ItsFrosti.SpeedrunningMod.Seeds.Ruleset8;
using SubnauticaSpeedrunSeeding;

namespace ItsFrosti.SpeedrunningMod.Seeds.October2025
{
    [HarmonyPatch(typeof(CSVEntitySpawner), "GetPrefabForSlot")]
    internal static class RaceResources
    {
        // Replace only the source weight read. Native density division, fragment
        // compensation, candidate ordering and the scoped Unity roll stay intact.
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var field = AccessTools.Field(typeof(LootDistributionData.PrefabData), "probability");
            var read = AccessTools.Method(typeof(RaceResources), nameof(Weight));
            int matches = 0;
            foreach (var instruction in instructions)
            {
                if (instruction.opcode == OpCodes.Ldfld && field.Equals(instruction.operand))
                {
                    matches++;
                    yield return new CodeInstruction(instruction) { opcode = OpCodes.Ldarg_1, operand = null };
                    yield return new CodeInstruction(OpCodes.Call, read);
                }
                else yield return instruction;
            }
            if (matches != 1) throw new InvalidOperationException("Unexpected October CSV weight read count: " + matches);
        }

        static float Weight(LootDistributionData.PrefabData candidate, IEntitySlot slot)
        {
            float original = candidate.probability;
            if (!OctoberSession.UsesRaceRules)
                return original;

            string id = candidate.classId;
            // Older saves retain the weights they started with.
            if (OctoberSession.Record.RaceResourceWeights >= 2 && id != FilteredSpawnRules.LimestoneClassId)
                return OctoberRace.ResourceWeight(id, original);
            if (id != GenerationRules.NickelClassId && id != FilteredSpawnRules.LimestoneClassId)
                return original;
            return GenerationRules.SpawnWeight(id, original, 9, slot.GetBiomeType().ToString());
        }
    }
}
