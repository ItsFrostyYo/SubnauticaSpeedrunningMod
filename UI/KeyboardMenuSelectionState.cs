namespace ItsFrosti.SpeedrunningMod.Ui
{
    // Input ownership only; item navigation/repeat/action rules remain native.
    internal sealed class KeyboardMenuSelectionState
    {
        internal bool Active { get; private set; }
        private float anchorX, anchorY, mouseAllowedAt;

        internal void Reset() { Active = false; }

        internal bool Update(bool eligible, bool directionDown, bool directionHeld,
            float now, float mouseX, float mouseY, float movementThreshold)
        {
            if (!eligible) { Reset(); return false; }
            if (directionDown) Active = true;
            if (!Active) return false;
            if (directionDown || directionHeld)
            {
                anchorX = mouseX; anchorY = mouseY;
                mouseAllowedAt = now + 0.25f;
            }
            else if (now >= mouseAllowedAt)
            {
                float x = mouseX - anchorX, y = mouseY - anchorY;
                if (x * x + y * y >= movementThreshold * movementThreshold) Reset();
            }
            return Active;
        }
    }
}
