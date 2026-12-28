using HarmonyLib;
using ItsFrosti.SpeedrunningMod.Seeds;
using UnityEngine.AddressableAssets;

namespace ItsFrosti.SpeedrunningMod.Seeds.October2025
{
    [HarmonyPatch(typeof(BreakableResource), "ChooseRandomResource")]
    internal static class RaceGold
    {
        private const string Breaks = "october-sandstone-breaks";
        private const string Golds = "october-sandstone-golds";

        static void Postfix(BreakableResource __instance, ref AssetReferenceGameObject __result)
        {
            var record = OctoberSession.Record;
            if ((!OctoberSession.BetterRng && !OctoberSession.UsesRaceRules) ||
                __instance.defaultPrefabTechType != TechType.Lead || __instance.prefabList == null) return;

            int broken, golds;
            record.Events.TryGetValue(Breaks, out broken);
            record.Events.TryGetValue(Golds, out golds);
            if (broken >= SandstoneGold.Window || golds >= SandstoneGold.Required) return;

            BreakableResource.RandomPrefab gold = null, silver = null;
            foreach (var option in __instance.prefabList)
            {
                if (option.prefabTechType == TechType.Gold) gold = option;
                if (option.prefabTechType == TechType.Silver) silver = option;
            }
            if (gold == null || silver == null || gold.prefabReference == null || silver.prefabReference == null) return;
            record.Events[Breaks] = ++broken;
            if (__result == gold.prefabReference)
            {
                record.Events[Golds] = golds + 1;
                return;
            }
            if (!SandstoneGold.MustReplaceMiss(broken, golds)) return;

            // Convert the native miss into a hit and undo the now-skipped silver check.
            // This preserves the game's entropy accounting without another random draw.
            var player = Player.main;
            var pool = player ? player.GetComponent<PlayerEntropy>() : null;
            if (!pool) return;
            FairRandomizer goldPool = null, silverPool = null;
            foreach (var entry in pool.randomizers)
            {
                if (entry.techType == TechType.Gold) goldPool = entry.entropy;
                if (entry.techType == TechType.Silver) silverPool = entry.entropy;
            }
            if (!goldPool || !silverPool) return;
            goldPool.entropy -= 1f;
            silverPool.entropy += (__result == silver.prefabReference ? 1f : 0f) - silver.chance;
            __result = gold.prefabReference;
            record.Events[Golds] = golds + 1;
        }
    }
}
