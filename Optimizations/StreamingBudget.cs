using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace ItsFrosti.SpeedrunningMod.Optimizations
{
    [HarmonyPatch(typeof(LargeWorldStreamer), "LoadSettings")]
    internal static class StreamingBudget
    {
        private static Func<string, string> readVanilla;

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var readPreset = AccessTools.Method(typeof(StreamingBudget), nameof(ReadPreset));
            bool replaced = false;
            foreach (var instruction in instructions)
            {
                // 2018 uses System.IO.File. 2021 uses Platform.IO.File.
                if (instruction.opcode == OpCodes.Call && instruction.operand is MethodInfo method
                    && method.Name == "ReadAllText" && method.ReturnType == typeof(string)
                    && (method.DeclaringType == typeof(File) || method.DeclaringType?.FullName == "Platform.IO.File"))
                {
                    var parameters = method.GetParameters();
                    if (parameters.Length == 1 && parameters[0].ParameterType == typeof(string))
                    {
                        readVanilla = (Func<string, string>)Delegate.CreateDelegate(typeof(Func<string, string>), method);
                        instruction.operand = readPreset;
                        replaced = true;
                    }
                }
                yield return instruction;
            }
            if (!replaced) Plugin.Logger.Warning("Streaming budget hook found no compatible file read. The game will use its original streaming settings.");
        }

        private static string ReadPreset(string path)
        {
            string preset = Path.GetFileName(path);
            using (var stream = typeof(StreamingBudget).Assembly.GetManifestResourceStream(preset))
            {
                if (stream != null)
                {
                    using (var reader = new StreamReader(stream))
                    {
                        string json = reader.ReadToEnd();
                        Plugin.Logger.Info("Streaming budget: supplying embedded " + preset + ".");
                        return json;
                    }
                }
            }
            Plugin.Logger.Info("Streaming budget: using the game file for " + preset + ".");
            return readVanilla(path);
        }

        private static void Postfix(object ___settings)
        {
            if (___settings == null)
            {
                Plugin.Logger.Warning("Streaming budget: the game did not produce streaming settings.");
                return;
            }
            var settings = Traverse.Create(___settings);
            Plugin.Logger.Info("Streaming budget applied: frame " +
                settings.Field("maxFrameMs").GetValue<int>() + " ms, sub " +
                settings.Field("maxSubFrameMs").GetValue<int>() + " ms, inside " +
                settings.Field("maxInsideFrameMs").GetValue<int>() + " ms, batch load rings " +
                settings.Field("batchLoadRings").GetValue<int>() + ", far colliders disabled: " +
                settings.Field("disableFarColliders").GetValue<bool>() + ", shader warmup: " +
                settings.Field("warmupAllShaders").GetValue<bool>() + ".");
        }
    }
}
