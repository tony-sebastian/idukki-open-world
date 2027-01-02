namespace OpenWorld.Rules.World
{
    /// <summary>
    /// The shapes of one kind of tree, from the finest to the card, and from where to where the tree goes over from each to the next. The shader works out the
    /// share of each from the very same numbers (Art/Shaders/IdukkiSwap.hlsl, ShapeShare); change both together.
    /// </summary>
    public sealed class ShapeSteps
    {
        /// <summary>Of the way from one change to the one before, so much is used to go over softly.</summary>
        public const float Softly = 0.3f;

        // The shader and this reckon in other precisions: a tree at the very edge is drawn in both shapes, never in none.
        const float Edge = 1.01f;

        readonly float[] _until;

        /// <param name="until">For each shape, how small the tree may become in the picture before the next one comes (a share of its height).</param>
        public ShapeSteps(float[] until) => _until = until;

        public int Count => _until.Length;

        /// <summary>Smaller than this it is all the next shape.</summary>
        public float Ends(int shape) => _until[shape];

        /// <summary>Smaller than this the next shape begins to come.</summary>
        public float Begins(int shape) => _until[shape] + Softly * ((shape == 0 ? 1f : _until[shape - 1]) - _until[shape]);

        /// <summary>The shape a tree so high in the picture is drawn in; <see cref="SeenShape.None"/> if it is too small to be drawn.</summary>
        /// <param name="goesOver">It is on its way to the next shape: both are drawn.</param>
        public int Of(float height, out bool goesOver)
        {
            int shape = SeenShape.Of(height * Edge, _until);
            goesOver = shape != SeenShape.None && height < Begins(shape) * Edge;
            return shape;
        }
    }
}
