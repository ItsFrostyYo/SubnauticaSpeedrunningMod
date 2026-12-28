using ItsFrosti.SpeedrunningMod.Seeds;
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace ItsFrosti.SpeedrunningMod.Seeds.October2025
{
    internal static partial class SeedRuntime
    {
        private static Dictionary<string, int> EventCounters { get { return OctoberSession.Record.Events; } }
        internal static void Activate(RunRecord record)
        {
            seedText = record.Seed;
            seedValue = DeterministicHash.SeedFromText(seedText);
            CreatureOrigins.Clear(); CreatureAIStreams.Clear();
            ActivateGlobalStream();
        }
        internal static void Deactivate()
        {
            active = false; CreatureOrigins.Clear(); CreatureAIStreams.Clear(); SlotKeys.Clear();
        }
        internal static ulong Derive(string domain)
        {
            return DeterministicHash.Begin(seedValue, "clean-" + OctoberSession.GameKey + "-v1/" + domain);
        }


        private static bool TryGetSlotKey(IEntitySlot slot, out ulong key)
        {
            return SlotKeys.TryGet(slot, out key);
        }
    }
}
