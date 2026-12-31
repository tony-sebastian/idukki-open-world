using System;
using System.Collections.Generic;

namespace Idukki.Rules.Water
{
    /// <summary>
    /// Where the crocodiles are. The country is cut into squares, and the place itself settles whether a square has one and where it
    /// lies, so the same bay has its crocodile every time he comes. One is there while he is near and gone when he has left.
    /// </summary>
    public static class CrocodileWaters
    {
        /// <summary>The side of a square, in metres.</summary>
        public const float Square = 150f;

        /// <summary>How many squares round his own are looked at, each way.</summary>
        public const int Around = 2;

        /// <summary>Never more than so many at a time.</summary>
        public const int Most = 5;

        /// <summary>How many places of a square are tried.</summary>
        public const int Places = 14;

        /// <summary>Seconds between two looks.</summary>
        public const float LooksEvery = 0.5f;

        /// <summary>How deep its feet hang under the surface while it drifts, in metres.</summary>
        public const float Hangs = 0.245f;

        const float Appears = 210f;
        const float Leaves = 330f;
        const float NotBesideHim = 25f;
        const float Shallowest = 0.9f;
        const float Deepest = 5f;
        const float ShareOfSquares = 0.5f;

        /// <summary>The number of the square a coordinate lies in.</summary>
        public static int SquareOf(float metres) => (int)MathF.Floor(metres / Square);

        /// <summary>The squares round a place that are looked at.</summary>
        public static IEnumerable<(int X, int Z)> Round(float x, float z)
        {
            int side = 2 * Around + 1;
            for (int i = 0; i < side * side; i++)
            {
                yield return (SquareOf(x) + i / side - Around, SquareOf(z) + i % side - Around);
            }
        }

        /// <summary>The dice of a square: always the same ones.</summary>
        public static Random DiceOf(int x, int z) => new Random(unchecked(x * 73856093 ^ z * 19349663));

        /// <summary>The first throw: whether this square has a crocodile at all.</summary>
        public static bool HasOne(Random dice) => dice.NextDouble() <= ShareOfSquares;

        /// <summary>The next throw for one coordinate of a place in a square.</summary>
        public static float PlaceIn(int square, Random dice) => (square + (float)dice.NextDouble()) * Square;

        /// <summary>Too far off to be looked at yet: the ground there may not be in the world.</summary>
        public static bool TooFarToSay(float metresAway) => metresAway > Appears;

        /// <summary>Whether it is taken away.</summary>
        public static bool Left(float metresAway) => metresAway > Leaves;

        /// <summary>Whether it can lie there: deep enough to hide in, not in the middle of a lake, and not beside him.</summary>
        public static bool Suits(float deep, float metresAway)
        {
            return deep >= Shallowest && deep <= Deepest && metresAway >= NotBesideHim;
        }

        /// <summary>Whether a man in the water is something the fish fear, and how high above his feet they see him.</summary>
        public static bool FishFear(float waterDepth, out float height)
        {
            height = MathF.Min(1f, waterDepth * 0.5f);
            return waterDepth > 0.4f;
        }
    }
}
