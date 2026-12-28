using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
#if MODERN
using ItsFrosti.SpeedrunningMod.Seeds.October2025;
#else
using ItsFrosti.SpeedrunningMod.Seeds.Ruleset8;
#endif

namespace ItsFrosti.SpeedrunningMod.Ui
{
    [HarmonyPatch(typeof(TerrainDebugGUI), "OnGUI")]
    internal static class SeedDebugInfo
    {
        private static string AppendSeed(string biomeFormat)
        {
            string seed = SeedRuntime.Active ? SeedRuntime.SeedText : "N/A";
            return biomeFormat + "\nSeed: " + seed.Replace("{", "{{").Replace("}", "}}");
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            int matches = 0;
            foreach (var instruction in instructions)
            {
                yield return instruction;
                string literal = instruction.operand as string;
                if (instruction.opcode != OpCodes.Ldstr || literal == null ||
                    !literal.StartsWith("LD biome:", StringComparison.Ordinal) || literal.IndexOf("Player biome:", StringComparison.Ordinal) < 0) continue;
                yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(SeedDebugInfo), "AppendSeed"));
                matches++;
            }
            if (matches != 1) throw new InvalidOperationException("Expected one native F1 biome label; found " + matches + ".");
        }
    }
}
