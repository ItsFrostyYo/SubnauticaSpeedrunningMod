namespace ItsFrosti.SpeedrunningMod.RunTracking
{
    internal enum ModSingleplayerRunMode { None, Creative, Survival, Hardcore, EndSegmentSave }

    internal static class RunTimingEligibility
    {
        internal static string CategoryLabel(ModSingleplayerRunMode mode, bool betterRng, bool singleplayerRace)
        {
            if (mode == ModSingleplayerRunMode.None) return string.Empty;
            if (mode == ModSingleplayerRunMode.EndSegmentSave) return "End Segment Save";
            string category = mode.ToString();
            if (betterRng) return category + ", BetterRNG";
            if (singleplayerRace) return category + ", Filtered Seed";
            return category;
        }

        internal static bool UsesLoadRemoval(ModSingleplayerRunMode mode) { return mode != ModSingleplayerRunMode.EndSegmentSave; }

        // Race and BetterRNG share mode selection so Creative cannot be silently
        // excluded by a separate gate before its movement-based timer is reached.
        internal static ModSingleplayerRunMode Resolve(GameMode mode, bool raceSelected, bool betterRngSelected, bool continueMode)
        {
            if (continueMode || (!raceSelected && !betterRngSelected)) return ModSingleplayerRunMode.None;
            switch (mode)
            {
                case GameMode.Creative: return ModSingleplayerRunMode.Creative;
                case GameMode.Survival: return ModSingleplayerRunMode.Survival;
                case GameMode.Hardcore: return ModSingleplayerRunMode.Hardcore;
                default: return ModSingleplayerRunMode.None;
            }
        }
    }
}
