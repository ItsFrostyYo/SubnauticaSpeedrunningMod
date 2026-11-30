namespace ItsFrosti.SpeedrunningMod.Practice
{
    internal sealed class PracticeHotbarLayout
    {
        internal const int Blank = 4;
        private readonly int[] slots = { 0, 1, 2, 3, Blank };
        internal int Get(int slot) { return slots[slot]; }
        internal void Set(int slot, int value)
        {
            if (slot < 0 || slot >= slots.Length || value < 0 || value > Blank) return;
            if (value != Blank)
                for (int i = 0; i < slots.Length; i++)
                    if (i != slot && slots[i] == value) { slots[i] = slots[slot]; break; }
            slots[slot] = value;
        }
    }
}
