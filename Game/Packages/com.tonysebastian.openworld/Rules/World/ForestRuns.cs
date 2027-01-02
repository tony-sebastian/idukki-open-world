using System.Collections.Generic;

namespace OpenWorld.Rules.World
{
    /// <summary>
    /// A stretch of far forest is one shape of four by four cells, cell after cell, row after row. It can be drawn whole, or of each row all that lies from
    /// one cell to another: each of these is a part of the shape with a number of its own, so a stretch takes four draws at the most.
    /// </summary>
    public static class ForestRuns
    {
        /// <summary>Cells along a side of a stretch.</summary>
        public const int Across = 4;

        /// <summary>The part that is the whole stretch.</summary>
        public const int Whole = 0;

        const int InARow = Across * (Across + 1) / 2;

        /// <summary>How many parts a shape has.</summary>
        public const int Count = 1 + Across * InARow;

        /// <summary>The number of the part that goes from one cell of a row to another, both with it.</summary>
        public static int Part(int row, int from, int to) => 1 + row * InARow + from * Across - from * (from - 1) / 2 + to - from;

        /// <summary>The bit of a cell in a mask.</summary>
        public static int Bit(int row, int column) => 1 << (row * Across + column);

        /// <summary>Which parts are drawn so that every cell that is seen is there.</summary>
        /// <param name="there">The cells in which there are trees at all.</param>
        /// <param name="seen">The cells he can see.</param>
        public static void Choose(int there, int seen, List<int> parts)
        {
            seen &= there;
            if (seen == there && there != 0)
            {
                parts.Add(Whole);
                return;
            }

            for (int row = 0; row < Across; row++)
            {
                int from = Across;
                int to = -1;
                for (int column = 0; column < Across; column++)
                {
                    if ((seen & Bit(row, column)) != 0)
                    {
                        from = System.Math.Min(from, column);
                        to = column;
                    }
                }

                if (to >= 0)
                {
                    parts.Add(Part(row, from, to));
                }
            }
        }
    }
}
