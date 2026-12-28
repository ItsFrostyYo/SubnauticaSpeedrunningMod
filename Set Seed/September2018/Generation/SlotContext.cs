using UnityEngine;

namespace ItsFrosti.SpeedrunningMod.Seeds.Ruleset8
{
    internal struct SlotContextData
    {
        internal ulong Key;
    }

    internal static class SlotContext
    {
        private static bool hasCurrent;
        private static SlotContextData current;

        internal static SlotContextData Push(EntitySlotsPlaceholder owner, EntitySlotData slot, int index)
        {
            ulong hash = SeedRuntime.DeriveSlot(owner.transform.TransformPoint(slot.localPosition),
                (int)slot.biomeType, (int)slot.allowedTypes, slot.density);
            current = new SlotContextData { Key = hash };
            hasCurrent = true;
            return current;
        }

        internal static bool TryGet(out SlotContextData value)
        {
            value = current;
            return hasCurrent;
        }

        internal static void Clear()
        {
            hasCurrent = false;
            current = new SlotContextData();
        }
    }
}
