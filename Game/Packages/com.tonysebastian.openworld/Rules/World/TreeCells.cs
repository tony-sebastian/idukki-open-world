namespace OpenWorld.Rules.World
{
    /// <summary>
    /// The trees of a square lie in cells. Those of the cells near him are handed to the engine, to be drawn one by one; all trees have a card in the far
    /// forest. Which of the two is seen, each tree decides by how far it stands from him (<see cref="CardShare"/>): the shaders of the trees and of the
    /// forest ask the very same (Art/Shaders/IdukkiSwap.hlsl); change both together.
    /// </summary>
    public static class TreeCells
    {
        /// <summary>Metres along a side of a cell.</summary>
        public const float Side = 128f;

        /// <summary>Metres he goes before it is asked again which cells are near.</summary>
        public const float Step = 12f;

        /// <summary>Over so many metres a tree goes over from itself to its card.</summary>
        public const float Softly = 22f;

        /// <summary>How far a tree has gone over to its card: 0 it is itself, 1 only the card is left.</summary>
        /// <param name="away">How far it stands from him over the ground, in metres.</param>
        /// <param name="reach">As far as this there are trees of their own.</param>
        public static float CardShare(float away, float reach) => Maths.Clamp((away - reach) / Softly + 1f, 0f, 1f);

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

        static float Gap(float at, int cell) => System.Math.Max(System.Math.Abs(at - (cell + 0.5f) * Side) - Side * 0.5f, 0f);
    }
}
