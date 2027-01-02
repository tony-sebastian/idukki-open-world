namespace OpenWorld.Rules.Diagnostics
{
    /// <summary>
    /// While he rides, one part of the picture after another is left out for a second and held against the second before. Between two of them the game is left
    /// alone long enough that the recording still shows how it really runs.
    /// </summary>
    public static class RideTrials
    {
        /// <summary>Seconds from one trial to the next.</summary>
        public const int Every = 6;

        /// <summary>The part to leave out in this second, or -1. The first comes after <see cref="Every"/> seconds; then each in its turn.</summary>
        public static int Part(int second, int parts) => parts > 0 && second > 0 && second % Every == 0 ? (second / Every - 1) % parts : -1;

        /// <summary>The second after a trial: what was left out comes back, which costs something by itself.</summary>
        public static bool PutsBack(int second) => second > Every && second % Every == 1;
    }
}
