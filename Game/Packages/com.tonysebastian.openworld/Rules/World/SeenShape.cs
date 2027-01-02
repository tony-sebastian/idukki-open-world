using System;

namespace OpenWorld.Rules.World
{
    /// <summary>Which of its shapes a thing is drawn in: the higher it stands in the picture, the finer. The engine works it out the same way.</summary>
    public static class SeenShape
    {
        /// <summary>It is too small to be drawn.</summary>
        public const int None = -1;

        /// <summary>How much of the picture's height a thing takes.</summary>
        /// <param name="size">The largest side of the thing, in metres.</param>
        /// <param name="away">How far off it is, in metres.</param>
        /// <param name="opening">The angle the eye sees from top to bottom, in degrees.</param>
        /// <param name="finer">How much finer everything is drawn than it was made for: 1 as made.</param>
        public static float Height(float size, float away, float opening, float finer) =>
            size * finer / (Math.Max(away, 0.01f) * 2f * (float)Math.Tan(opening * Math.PI / 360.0));

        /// <summary>The number of the shape, 0 the finest.</summary>
        /// <param name="until">For each shape, how small the thing may become before the next one comes.</param>
        public static int Of(float height, float[] until)
        {
            for (int shape = 0; shape < until.Length; shape++)
            {
                if (height >= until[shape])
                {
                    return shape;
                }
            }

            return None;
        }
    }
}
