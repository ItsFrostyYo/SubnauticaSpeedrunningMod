using HarmonyLib;

namespace ItsFrosti.SpeedrunningMod.Practice
{
    internal sealed partial class CustomCommands
    {
        private const string WaitingMessage = "Setting Ground Motor when Underwater";
        private const string AppliedMessage = "Set to Ground Motor";
        private bool pending;
        private bool pendingPermanentMessage;

        private void OnConsoleCommand_ssg()
        {
            if (leavingWorld || RaceConsoleGuard.Restricted) return;
            pending = true;
            pendingPermanentMessage = false;
            if (!ApplyIfReady(player.playerController)) ErrorMessage.AddDebug(WaitingMessage);
        }

        private bool ApplyIfReady(PlayerController controller)
        {
            if (leavingWorld || RaceConsoleGuard.Restricted) { ClearState(); return false; }
            if ((!pending && !permanent) || controller == null || !controller.enabled ||
                !player.IsUnderwater() || !player.IsUnderwaterForSwimming() ||
                controller.activeController == null || controller.groundController == null) return false;

            // Keep native swimming flags, speeds and MotorMode unchanged.
            if (controller.activeController != controller.groundController)
            {
                controller.activeController.SetEnabled(false);
                controller.activeController = controller.groundController;
                controller.activeController.SetUnderWater(true);
                controller.activeController.SetEnabled(true);
            }
            if (pending)
            {
                pending = false;
                ErrorMessage.AddDebug(pendingPermanentMessage ? PermanentMessage : AppliedMessage);
            }
            return true;
        }

        [HarmonyPatch(typeof(PlayerController), "HandleUnderWaterState")]
        private static class ApplyGroundMotor
        {
            private static void Postfix(PlayerController __instance)
            {
                if (__instance.player == null) return;
                var commands = __instance.player.GetComponent<CustomCommands>();
                if (commands != null) commands.ApplyIfReady(__instance);
            }
        }
    }
}
