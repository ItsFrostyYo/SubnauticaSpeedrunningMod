using ItsFrosti.SpeedrunningMod.Seeds;
using UnityEngine;

#if MODERN
namespace ItsFrosti.SpeedrunningMod.Seeds.October2025
#else
namespace ItsFrosti.SpeedrunningMod.Seeds.Ruleset8
#endif
{
    internal sealed class UnityRandomScopeState
    {
        internal bool Active;
        internal UnityEngine.Random.State Previous;
        internal ulong Key;
    }

    internal static class UnityRandomScope
    {
        internal static UnityRandomScopeState Begin(ulong seed)
        {
            UnityRandomScopeState state = new UnityRandomScopeState();
            if (!SeedRuntime.Active)
            {
                return state;
            }

            state.Active = true;
            state.Key = seed;
            state.Previous = UnityEngine.Random.state;
            UnityEngine.Random.InitState(DeterministicHash.ToUnitySeed(seed));
            return state;
        }

        internal static void End(UnityRandomScopeState state)
        {
            if (state != null && state.Active)
            {
                UnityEngine.Random.state = state.Previous;
            }
        }
    }

}
