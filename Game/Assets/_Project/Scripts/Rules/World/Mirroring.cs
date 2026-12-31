namespace Idukki.Rules.World
{
    /// <summary>
    /// When the water shows a true mirror of what stands round it. The mirror is a second look at the world, so it is drawn only where he
    /// can see it: near water, from above it, and at a sharpness the chosen quality level can pay for.
    /// </summary>
    public static class Mirroring
    {
        /// <summary>Metres from the water within which its mirror is drawn.</summary>
        public const float Reach = 90f;

        /// <summary>Metres over which the mirror fades in, so that it does not jump there.</summary>
        const float FadesIn = 25f;

        // From extra low to ultra: the mirror's height and width as a share of the picture's. None: the sky alone is mirrored, as before.
        static readonly float[] ShareOfThePicture = { 0f, 0f, 0.30f, 0.45f, 0.60f };

        /// <summary>How sharp the mirror is at a quality level (0 is extra low); 0 when there is none.</summary>
        public static float Sharpness(int level)
        {
            if (level < 0) return 0f;
            return ShareOfThePicture[level < ShareOfThePicture.Length ? level : ShareOfThePicture.Length - 1];
        }

        /// <summary>
        /// How much of the mirror is seen, 0 to 1, from the distance to the nearest water and how high the eye is above it.
        /// Under water there is none.
        /// </summary>
        public static float Strength(float metresToWater, float eyeAboveWater)
        {
            if (eyeAboveWater <= 0.02f || metresToWater >= Reach) return 0f;
            return Maths.Clamp((Reach - metresToWater) / FadesIn, 0f, 1f);
        }

        /// <summary>
        /// Whether the look from below is cut off exactly at the surface. Close to the water that cut runs almost through the eye, and
        /// the engine can no longer say what is seen (a swimmer's error, docs/PROBLEMS.md, P-0051): there it looks uncut.
        /// </summary>
        public static bool CutsAtTheSurface(float eyeAboveWater)
        {
            return eyeAboveWater > 0.45f;
        }
    }
}
