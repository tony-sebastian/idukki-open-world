namespace Idukki.Editor.World
{
    /// <summary>
    /// A film of the urumi without running the game: rest, the three strokes, the whirl, rest again. Batch: -executeMethod
    /// Idukki.Editor.World.UrumiPreview.Film
    /// Output: Game/Builds/Previews/urumi/0000.jpg..., 30 pictures a second, the physics at 60.
    /// </summary>
    public static partial class UrumiPreview
    {
        public static void Film() => new Filming().Run();

        /// <summary>Tries many ways of whirling and logs the best: the blade held open (tip far from the hand), off his body, and fast. No pictures.</summary>
        public static void Search() => new WhirlSearch().Run();
    }
}
