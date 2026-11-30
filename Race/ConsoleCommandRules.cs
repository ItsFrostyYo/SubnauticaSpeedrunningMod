using System;

namespace ItsFrosti.SpeedrunningMod
{
    internal static class ConsoleCommandRules
    {
        internal static bool Restricted(bool singleplayerRace, bool multiplayerRace, bool gameplay)
        {
            return gameplay && (singleplayerRace || multiplayerRace);
        }

        internal static bool BlockNotification(bool restricted, string name)
        {
            return restricted && name != null && name.StartsWith("OnConsoleCommand_", StringComparison.OrdinalIgnoreCase);
        }
    }
}
