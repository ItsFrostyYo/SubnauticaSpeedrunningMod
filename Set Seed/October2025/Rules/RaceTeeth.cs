using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace ItsFrosti.SpeedrunningMod.Seeds.October2025
{
    [HarmonyPatch(typeof(Stalker), "CheckLoseTooth")]
    internal static class RaceTeeth
    {
        // Run inside WorldPatches' per-stalker event scope. All other targets
        // continue through both original hardness and chance checks.
        static bool Eligible(GameObject target)
        {
            return OctoberSession.BetterRng || OctoberSession.UsesRaceRules &&
                target && HardnessMixin.GetHardness(target) > 0f && CraftData.GetTechType(target) == TechType.ScrapMetal;
        }

        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
        {
            var original = new List<CodeInstruction>(instructions);
            var native = generator.DefineLabel();
            var done = generator.DefineLabel();
            original[0].labels.Add(native);
            yield return new CodeInstruction(OpCodes.Ldarg_1);
            yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(RaceTeeth), nameof(Eligible)));
            yield return new CodeInstruction(OpCodes.Brfalse, native);
            // BetterRNG guarantees a tooth on every check, including bites and soft salvage.
            var drop = generator.DefineLabel();
            yield return new CodeInstruction(OpCodes.Call, AccessTools.PropertyGetter(typeof(OctoberSession), nameof(OctoberSession.BetterRng)));
            yield return new CodeInstruction(OpCodes.Brtrue, drop);
            yield return new CodeInstruction(OpCodes.Call, AccessTools.PropertyGetter(typeof(Random), "value"));
            yield return new CodeInstruction(OpCodes.Ldc_R4, SubnauticaSpeedrunSeeding.FilteredSpawnRules.StalkerToothProbability);
            yield return new CodeInstruction(OpCodes.Bge_Un, done);
            var stalker = new CodeInstruction(OpCodes.Ldarg_0);
            stalker.labels.Add(drop);
            yield return stalker;
            yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Stalker), "LoseTooth"));
            var ret = new CodeInstruction(OpCodes.Ret);
            ret.labels.Add(done);
            yield return ret;
            foreach (var instruction in original) yield return instruction;
        }
    }
}
