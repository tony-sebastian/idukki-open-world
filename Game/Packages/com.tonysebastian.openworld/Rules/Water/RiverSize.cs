using System;

namespace OpenWorld.Rules.Water
{
    /// <summary>
    /// How wide and how deep the waters of the world are (the owner, 2026-12-31: "like an actual river", to swim, to tread water and to dive in).
    /// A river is broad and deeper than a man all along; a stream grows with the land that sends it water, and a grown one has pools to swim in. In metres.
    /// </summary>
    public static class RiverSize
    {
        /// <summary>A river's bed is nowhere narrower than this to either side of its middle, also where a road runs beside it.</summary>
        public const float LeastHalf = 14f;

        public const float RiverBank = 6f;
        public const float StreamBank = 2.2f;

        const float WadedUpTo = 2.8f; // half the width of a stream that is nowhere too deep to stand in

        /// <summary>Half the width of a river's bed after so many kilometres of water above it.</summary>
        public static float RiverHalf(float kilometres) => Maths.Clamp(16f + 1.7f * MathF.Sqrt(kilometres), 18f, 27f);

        public static float StreamHalf(float kilometres) => Maths.Clamp(1.0f + 1.5f * MathF.Sqrt(kilometres), 1.2f, 8f);

        /// <summary>How deep a river's bed lies under its surface. <paramref name="pool"/>: 0 in the shallows, 1 in the middle of a pool.</summary>
        public static float RiverDepth(float pool) => 3.6f + 2.4f * Maths.Clamp(pool, 0f, 1f);

        public static float StreamDepth(float half, float pool)
        {
            float deepest = 0.42f + 0.34f * half;
            float usual = Maths.Lerp(0.42f, deepest, Maths.Clamp(0.35f + pool, 0f, 1f));

            // Where a stream is as wide as a pool it is as deep as one, whatever the place (StreamPools).
            return Maths.Lerp(usual, Math.Max(usual, StreamPools.Depth), Maths.InverseLerp(WadedUpTo, StreamPools.Half - 0.3f, half));
        }
    }
}
