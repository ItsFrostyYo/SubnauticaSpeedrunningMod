using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace ItsFrosti.SpeedrunningMod.Seeds.Ruleset8
{
    internal static partial class SeedRuntime
    {
        private static int rulesetVersion = 8;
        internal static int RulesetVersion { get { return rulesetVersion; } }

        private static readonly Dictionary<string, int> EventCounters = new Dictionary<string, int>(StringComparer.Ordinal);
        private static string pendingSeedText = "0";
        private static string currentSlot = string.Empty;
        private static bool hasLifepodPosition;
        private static Vector3 lifepodPosition;

        internal static bool IgnoreKnownFragments { get { return false; } }
        internal static bool HasLifepodPosition { get { return hasLifepodPosition; } }
        internal static Vector3 LifepodPosition { get { return lifepodPosition; } }

        internal static void SetPendingSeed(string value, GameMode mode)
        {
            rulesetVersion = Ruleset8SeedPool.RulesetFor(mode);
            string normalized = string.IsNullOrEmpty(value) ? "0" : value.Trim();
            pendingSeedText = normalized;
            seedText = normalized;
            seedValue = DeterministicHash.SeedFromText(normalized);
            Plugin.Logger.Info("Ruleset " + RulesetVersion + " pending seed set to '" + seedText + "'.");
        }

        internal static void Deactivate()
        {
            active = false;
            rulesetVersion = 8;
            currentSlot = string.Empty;
            EventCounters.Clear();
            CreatureOrigins.Clear();
            CreatureAIStreams.Clear();
            hasLifepodPosition = false;
            lifepodPosition = Vector3.zero;
        }

        internal static void ActivatePendingForNewGame()
        {
            if (!Ruleset8RaceSession.ShouldActivateForNewGame())
            {
                Deactivate();
                return;
            }

            currentSlot = Utils.GetSavegameDir() ?? string.Empty;
            seedText = pendingSeedText;
            seedValue = DeterministicHash.SeedFromText(seedText);
            hasLifepodPosition = false;
            lifepodPosition = Vector3.zero;
            EventCounters.Clear();
            CreatureOrigins.Clear();
            CreatureAIStreams.Clear();
            ActivateGlobalStream();
        }

        internal static void BindCurrentSave()
        {
            if (!Ruleset8RaceSession.ShouldActivateForNewGame())
            {
                Deactivate();
                return;
            }

            currentSlot = Utils.GetSavegameDir() ?? string.Empty;
            seedText = pendingSeedText;
            seedValue = DeterministicHash.SeedFromText(seedText);
            EventCounters.Clear();
            CreatureOrigins.Clear();
            CreatureAIStreams.Clear();
            hasLifepodPosition = false;
            lifepodPosition = Vector3.zero;
            ActivateGlobalStream();
            Plugin.Logger.Info("Ruleset " + RulesetVersion + " seed '" + seedText + "' bound to save slot '" + currentSlot + "'.");
        }

        internal static ulong Derive(string domain)
        {
            return DeterministicHash.Begin(seedValue, domain);
        }

        private static bool TryGetSlotKey(IEntitySlot slot, out ulong key)
        {
            SlotContextData context;
            bool found = SlotContext.TryGet(out context);
            key = context.Key;
            return found;
        }

        internal static void LogLifepodPosition(Vector3 position)
        {
            hasLifepodPosition = true;
            lifepodPosition = position;
            Plugin.Logger.Info(string.Format(CultureInfo.InvariantCulture,
                "Ruleset " + RulesetVersion + " seed '{0}' resolved lifepod to ({1:F3}, {2:F3}, {3:F3}).",
                seedText, position.x, position.y, position.z));
        }
    }
}
