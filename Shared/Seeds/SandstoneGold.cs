namespace ItsFrosti.SpeedrunningMod.Seeds
{
    internal static class SandstoneGold
    {
        internal const int Window = 6;
        internal const int Required = 2;

        // Only replace a miss when there are too few later breaks to reach the target.
        internal static bool MustReplaceMiss(int breakNumber, int goldSeen)
        {
            return goldSeen + (Window - breakNumber) < Required;
        }
    }
}
