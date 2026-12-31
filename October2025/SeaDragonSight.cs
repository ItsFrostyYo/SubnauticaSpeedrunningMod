using HarmonyLib;
using UnityEngine;

namespace ItsFrosti.SpeedrunningMod.Seeds.October2025
{
    // Both the dragon's periodic player check and its ordinary prey scan use this overload.
    [HarmonyPatch(typeof(AggressiveWhenSeeTarget), "IsTargetValid", new[] { typeof(GameObject) })]
    internal static class SeaDragonSight
    {
        static bool Prefix(Creature ___creature, GameObject __0, ref bool __result)
        {
            if (!OctoberSession.InRun || !(___creature is SeaDragon) ||
                Player.main == null || __0 != Player.main.gameObject)
                return true;

            __result = false;
            return false;
        }
    }
}
