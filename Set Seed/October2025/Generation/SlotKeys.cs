using System.Collections.Generic;
namespace ItsFrosti.SpeedrunningMod.Seeds.October2025
{
    internal static class SlotKeys
    {
        private static readonly Dictionary<IEntitySlot, ulong> keys = new Dictionary<IEntitySlot, ulong>();
        internal static bool TryGet(IEntitySlot slot, out ulong value) { return keys.TryGetValue(slot, out value); }
        internal static void Register(EntitySlotsPlaceholder owner)
        {
            if (owner.slotsData == null) return;
            foreach (EntitySlotData slot in owner.slotsData)
            {
                int allowed = 0;
                for (int i = 0; i < 5; i++) if (slot.IsTypeAllowed((EntitySlot.Type)i)) allowed |= 1 << i;
                keys[slot] = SeedRuntime.DeriveSlot(owner.transform.TransformPoint(slot.localPosition), (int)slot.GetBiomeType(), allowed, slot.GetDensity());
            }
        }
        internal static void Remove(EntitySlotsPlaceholder owner)
        {
            if (owner.slotsData != null) foreach (EntitySlotData slot in owner.slotsData) keys.Remove(slot);
        }
        internal static void Clear() { keys.Clear(); }
    }
}
