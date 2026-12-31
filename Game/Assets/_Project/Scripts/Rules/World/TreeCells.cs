namespace Idukki.Rules.World
{
    /// <summary>
    /// The trees of a square lie in cells. Trees of a cell near him are drawn one by one, those of all other cells as cards of the far forest:
    /// each tree one way or the other, never both, never neither. The shader Idukki/FarForest asks the same question of the same place
    /// (<see cref="Near"/>); change both together.
    /// </summary>
    public static class TreeCells
    {
        /// <summary>Metres along a side of a cell.</summary>
        public const float Side = 128f;

        /// <summary>Metres he goes before it is asked again which cells are near.</summary>
        public const float Step = 12f;

        /// <summary>The number of a cell along one side, for a place in metres from the square's corner.</summary>
        public static int At(float metres) => (int)System.Math.Floor(metres / Side);

        /// <summary>How many cells lie along a side of a square.</summary>
        public static int Across(float square) => (int)System.Math.Ceiling(square / Side);

        /// <summary>Whether the nearest point of a cell is nearer to him than this. His place is told from the square's corner.</summary>
        public static bool Near(float x, float z, int column, int row, float reach)
        {
            float dx = Gap(x, column);
            float dz = Gap(z, row);
            return dx * dx + dz * dz < reach * reach;
        }

        static float Gap(float at, int cell) =>
            System.Math.Max(System.Math.Abs(at - (cell + 0.5f) * Side) - Side * 0.5f, 0f);
    }
}
