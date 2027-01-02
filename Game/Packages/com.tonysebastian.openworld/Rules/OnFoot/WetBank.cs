namespace OpenWorld.Rules.OnFoot
{
    /// <summary>
    /// River banks are steeper than anything he can walk up. From the water he may scramble up one, on hands and feet, until he stands on easier ground.
    /// </summary>
    public static class WetBank
    {
        /// <summary>The steepest wet bank he can get up, in degrees.</summary>
        public const float Steepest = 66f;

        const float Wet = 0.05f;
        const float EasierBy = 8f;

        /// <param name="scrambles">Whether he did a moment ago.</param>
        /// <param name="slope">How steep the ground under him is, in degrees; none where no ground was found.</param>
        /// <param name="walksUp">The steepest he walks up when it is dry.</param>
        public static bool Scrambles(bool scrambles, float waterDepth, float? slope, float walksUp)
        {
            if (waterDepth > Wet)
            {
                return true;
            }

            if (!scrambles || slope == null)
            {
                return scrambles;
            }

            return slope.Value >= walksUp - EasierBy;
        }
    }
}
