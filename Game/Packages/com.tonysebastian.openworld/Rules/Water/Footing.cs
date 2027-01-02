namespace OpenWorld.Rules.Water
{
    /// <summary>
    /// Where a swimmer's feet are when the bed comes up under him. He does not go from lying flat straight into a walk: the shallower it gets, the more
    /// he comes upright and treads water, his legs sink until they touch, and only when they bear him does he walk (the owner, 2027-01-02). Going in it is the
    /// same the other way round.
    /// </summary>
    public static class Footing
    {
        /// <summary>He looks for the bed with his feet from this depth of water on, in metres; at the other he is quite upright.</summary>
        public const float FeelsFrom = 2.1f;

        public const float UprightFrom = 1.55f;

        /// <summary>Upright he gets on at this share of his speed.</summary>
        public const float SlowsTo = 0.55f;

        const float Touches = 0.1f;

        /// <summary>How upright he is for want of depth: 0 he lies as he swims, 1 he stands in the water.</summary>
        /// <param name="bed">The depth of the water where he is, from its surface to the ground.</param>
        public static float Upright(float bed, bool headUnder) => headUnder ? 0f : 1f - Maths.InverseLerp(UprightFrom, FeelsFrom, bed);

        /// <summary>His feet are on the ground, and it is shallow enough for them to bear him.</summary>
        /// <param name="depth">From his soles to the surface.</param>
        public static bool Bears(float depth, float bed) => Wading.CanStand(bed) && bed - depth < Touches;
    }
}
