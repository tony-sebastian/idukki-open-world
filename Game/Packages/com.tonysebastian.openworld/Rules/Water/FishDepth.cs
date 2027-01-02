namespace OpenWorld.Rules.Water
{
    /// <summary>
    /// How deep a fish swims: off the bed, under the surface, and never into water too shallow for it. It asks for the bed again
    /// by how far it has gone, not by how many pictures were drawn: at few pictures a second a fleeing fish crossed metres of a
    /// rising bed on the old answer and swam in the mud (docs/PROBLEMS.md, P-0046).
    /// </summary>
    public static class FishDepth
    {
        public const float OffTheBed = 0.18f;
        public const float UnderTheSurface = 0.22f;
        public const float Least = 0.45f; // shallower than this it does not go
        public const float AsksEvery = 0.12f; // metres

        /// <summary>The height it is kept at.</summary>
        public static float Kept(float y, float bed, float surface)
        {
            float low = bed + OffTheBed;
            float high = surface - UnderTheSurface;
            if (y > high)
            {
                y = high;
            }

            return y < low ? low : y;
        }

        /// <summary>Whether it has gone far enough since it last asked for the bed.</summary>
        public static bool LooksAgain(float x, float z) => x * x + z * z > AsksEvery * AsksEvery;

        public static bool TooShallow(float bed, float surface) => surface - bed < Least;

        /// <summary>Whether it turns back to the middle of its school.</summary>
        public static bool Turns(float y, float bed, float surface) => y < bed + 0.15f || TooShallow(bed, surface);
    }
}
