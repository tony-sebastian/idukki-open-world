namespace OpenWorld.Rules.World
{
    /// <summary>
    /// When the water shows a true mirror of what stands round it. The mirror is a second look at the world, so it is drawn only where he
    /// can see it: near water, from above it, and at a sharpness the chosen graphics level can pay for (Picture/PictureLevel).
    /// </summary>
    public static class Mirroring
    {
        /// <summary>Metres from the water within which its mirror is drawn.</summary>
        public const float Reach = 90f;

        /// <summary>Metres over which the mirror fades in, so that it does not jump there.</summary>
        const float FadesIn = 25f;

        /// <summary>
        /// How much of the mirror is seen, 0 to 1, from the distance to the nearest water and how high the eye is above it.
        /// Under water there is none.
        /// </summary>
        public static float Strength(float metresToWater, float eyeAboveWater)
        {
            if (eyeAboveWater <= 0.02f || metresToWater >= Reach)
            {
                return 0f;
            }

            return Maths.Clamp((Reach - metresToWater) / FadesIn, 0f, 1f);
        }

        /// <summary>Half the width of water, in metres, below which it is a brook: too narrow for a second look at the world.</summary>
        public const float Brook = 2.5f;

        /// <summary>How wet the roads must be before what stands by them is mirrored in them.</summary>
        const float RoadsMirrorFrom = 0.4f;

        /// <summary>Whether the water is near enough for its bed to be seen through it; a brook shows its own only close by.</summary>
        public static bool ShowsWhatLiesUnderIt(float metresToWater, float halfItsWidth)
        {
            return metresToWater < (halfItsWidth < Brook ? 35f : 220f);
        }

        /// <summary>Whether the roads are so wet that what stands by them is seen in them.</summary>
        public static bool OnTheRoads(float wet) => wet > RoadsMirrorFrom;

        /// <summary>
        /// How long things keep their fine shape in the mirror, as a share of how long they do for the eye: the picture is small and the ripples pull it about.
        /// </summary>
        public const float Detail = 0.4f;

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
