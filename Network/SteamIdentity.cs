using System;
using Steamworks;

namespace ItsFrosti.SpeedrunningMod
{
    internal static class SteamIdentity
    {
        internal static bool TryRead(out string id, out string name)
        {
            id = name = string.Empty;
            try
            {
                // Do not initialize/restart Steam here: offline play must still
                // work, and the game owns its Steamworks lifetime.
                if (!SteamAPI.IsSteamRunning()) return false;
                var user = SteamUser.GetSteamID();
                if (!user.IsValid()) return false;
                id = user.ToString();
                name = SteamFriends.GetPersonaName();
                if (string.IsNullOrEmpty(name)) name = "Player";
                return IsValid(id);
            }
            catch { id = name = string.Empty; return false; }
        }

        internal static bool IsValid(string id)
        {
            ulong number;
            return id != null && id.Length == 17 && ulong.TryParse(id, out number) &&
                number >= 76561197960265728UL && number <= 76561202255233023UL;
        }
    }
}
