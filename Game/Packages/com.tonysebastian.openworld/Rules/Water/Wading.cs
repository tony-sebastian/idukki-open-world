using System.Numerics;

namespace OpenWorld.Rules.Water
{
    /// <summary>A person on foot in water: how much it slows him, how hard the current pushes, and from what depth he floats.</summary>
    public static class Wading
    {
        /// <summary>Deeper than this, in metres from his soles, he floats and swims.</summary>
        public const float SwimDepth = 1.30f;

        /// <summary>Deeper than this his head is under.</summary>
        public const float HeadUnder = 1.68f;

        const float DragsFrom = 0.15f;
        const float SlowestPace = 0.35f;
        const float PushesFrom = 0.35f;
        const float StrongestPush = 0.8f;
        const float StandsWithin = 0.12f;
        const float FallKeptAlong = 0.7f;
        const float FallKeptDown = 0.8f;

        /// <summary>The share of his dry pace he keeps at this depth: all of it in the shallows, about a third where he begins to float.</summary>
        public static float Pace(float depth)
        {
            if (depth <= DragsFrom)
            {
                return 1f;
            }

            return Maths.Lerp(1f, SlowestPace, depth / SwimDepth);
        }

        /// <summary>The share of the current's speed that carries him along while he wades: none below the knee, most of it at the chest.</summary>
        public static float PushOfCurrent(float depth)
        {
            if (depth <= PushesFrom)
            {
                return 0f;
            }

            if (depth > SwimDepth)
            {
                return 0f;
            }

            float grip = Maths.InverseLerp(PushesFrom, SwimDepth, depth);
            return grip * grip * StrongestPush;
        }

        /// <summary>The water is deep enough to carry him.</summary>
        public static bool Floats(float depth)
        {
            return depth > SwimDepth;
        }

        /// <summary>The water is shallow enough for a swimmer to put his feet down.</summary>
        public static bool CanStand(float depth)
        {
            return depth < SwimDepth - StandsWithin;
        }

        /// <summary>His head is under water.</summary>
        public static bool HeadIsUnder(float depth)
        {
            return depth > HeadUnder;
        }

        /// <summary>His speed just after he drops into deep water: the water breaks the fall.</summary>
        public static Vector3 BrokenFall(Vector3 velocity)
        {
            return new Vector3(velocity.X * FallKeptAlong, velocity.Y * FallKeptDown, velocity.Z * FallKeptAlong);
        }
    }
}
