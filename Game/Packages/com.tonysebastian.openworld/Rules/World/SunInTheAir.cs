namespace OpenWorld.Rules.World
{
    /// <summary>How much of the sun's light is seen in the air between things: beams through leaves on a hazy morning, hardly any at a clear noon.</summary>
    public static class SunInTheAir
    {
        const float OnAClearDay = 0.05f;
        const float WithTheSunLow = 0.16f;
        const float InMist = 0.10f; // for each time thicker than on a clear day
        const float Most = 0.45f;
        const float SunIsLowAt = 0.55f; // the sine of its height: 33 degrees

        /// <param name="sunHeight">The sine of the sun's height over the horizon.</param>
        /// <param name="air">Haze, cloud and rain.</param>
        /// <param name="wet">How wet the ground is: it steams when the sun comes out after rain.</param>
        public static float Strength(float sunHeight, Air air, float wet)
        {
            if (sunHeight <= 0.02f)
            {
                return 0f;
            }

            float low = Maths.Clamp(1f - sunHeight / SunIsLowAt, 0f, 1f);
            float thick = OnAClearDay + WithTheSunLow * low + InMist * System.MathF.Min(air.Mist, 3f) + 0.06f * wet;
            float throughCloud = (1f - air.Dark) * (1f - 0.85f * air.Cloud);
            float rises = Maths.Clamp(sunHeight / 0.08f, 0f, 1f);
            return System.MathF.Min(Most, thick) * throughCloud * rises;
        }

        /// <summary>How far along each look the shadows are asked, in metres: not beyond where there are any, and not so far that a tree is missed between
        /// two places.</summary>
        public static float Reach(float shadows) => System.MathF.Min(shadows * 0.9f, 90f);
    }
}
