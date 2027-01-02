namespace OpenWorld.Rules.Water
{
    /// <summary>What a fish flees from, and how fast it then is.</summary>
    public static class FishFright
    {
        const float SeesWithin = 3.6f;

        public static bool Flees(float metres) => metres <= SeesWithin;

        /// <summary>How hard it makes away, in metres a second: the nearer the harder.</summary>
        public static float Away(float metres) => Maths.InverseLerp(SeesWithin, 0.8f, metres) * 5f;

        /// <summary>The fastest it swims.</summary>
        public static float Fastest(bool flees) => flees ? 3.4f : 1.1f;

        /// <summary>How fast its speed changes, in metres a second every second.</summary>
        public static float Quickens(bool flees) => flees ? 14f : 1.6f;

        /// <summary>Beats of its tail a second, for its speed and its length.</summary>
        public static float Tail(float speed, float size) => 4f + 13f * System.Math.Min(1.6f, speed / System.Math.Max(0.2f, size * 2f));
    }
}
