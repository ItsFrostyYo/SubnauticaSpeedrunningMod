namespace ItsFrosti.SpeedrunningMod.Practice
{
    internal sealed partial class CustomCommands
    {
        private const string PermanentMessage = "Set to Ground Motor Permanently,\nrun ssgp again to disable";
        private bool permanent;

        private void OnConsoleCommand_ssgp()
        {
            if (leavingWorld || RaceConsoleGuard.Restricted) return;
            permanent = !permanent;
            pending = permanent;
            pendingPermanentMessage = permanent;
            if (!permanent)
            {
                ErrorMessage.AddDebug("Permanent Ground Motor disabled");
                return;
            }
            if (!ApplyIfReady(player.playerController)) ErrorMessage.AddDebug(WaitingMessage);
        }
    }
}
