using System;

namespace OpenWorld.Rules.World
{
    /// <summary>
    /// The map of what lies overhead round the player, which keeps the ground dry under roofs, awnings and vehicles: squares of a net that is nailed to
    /// the world, so that nothing crawls when he walks.
    /// </summary>
    public static class RoofMap
    {
        /// <summary>Squares a side, and how wide one is in metres.</summary>
        public const int Side = 80;
        public const float Square = 0.6f;
        public const float Wide = Side * Square;

        /// <summary>From how far above him it is looked down.</summary>
        public const float LooksFrom = 30f;

        // Where nothing is overhead the map holds the ground itself, not a hole: the card blends neighbouring squares, and a hole would eat half a square off
        // every roof's edge (P-0092).
        const float DryFrom = 0.4f;
        const float DryAt = 1.3f;
        const float GoneFarEnough = 5f;
        const float LongEnough = 4f; // a vehicle has stopped there, or driven off

        /// <summary>Where the map begins, west or south, for somebody at a place.</summary>
        public static float Begins(float at) => (MathF.Floor(at / Square) - Side / 2) * Square;

        /// <summary>The middle of a square, west to east or south to north.</summary>
        public static float Middle(float begins, int square) => begins + (square + 0.5f) * Square;

        /// <summary>Whether it is time to look anew.</summary>
        public static bool IsStale(float gone, float seconds) => gone > GoneFarEnough || seconds > LongEnough;

        /// <summary>Rows of the map to read in this picture: a few, so that none takes longer for it; all where pictures come slowly anyway.</summary>
        public static int RowsToRead(float seconds) => seconds > 0.1f ? Side : 10;

        /// <summary>Whether what lies overhead keeps rain off: not a crown of leaves or a passer-by, nor what is driving past.</summary>
        public static bool KeepsRainOff(bool treeOrPerson, float speed) => !treeOrPerson && speed < 0.5f;

        /// <summary>
        /// How dry the ground is under something so many metres overhead: 0 to 1. The same numbers stand in OpenToTheSky (Art/Shaders/IdukkiWet.hlsl).
        /// </summary>
        public static float Dry(float overhead)
        {
            float t = Math.Clamp((overhead - DryFrom) / (DryAt - DryFrom), 0f, 1f);
            return t * t * (3f - 2f * t);
        }
    }
}
