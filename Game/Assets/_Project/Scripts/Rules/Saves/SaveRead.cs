namespace Idukki.Rules.Saves
{
    /// <summary>What became of reading a saved game.</summary>
    public enum SaveIs
    {
        /// <summary>Read as it is.</summary>
        Good,

        /// <summary>Read, and brought from an older form to ours.</summary>
        Older,

        /// <summary>Written by a newer game in a form ours cannot play with. It must not be written over.</summary>
        TooNew,

        /// <summary>Not a saved game, or cut short.</summary>
        Broken,
    }

    /// <summary>A saved game that was read, or why it was not.</summary>
    public readonly struct SaveRead
    {
        public SaveRead(SaveIs how, SavedGame game, string said)
        {
            Is = how;
            Game = game;
            Said = said;
        }

        public SaveIs Is { get; }

        /// <summary>None where it could not be read.</summary>
        public SavedGame Game { get; }

        /// <summary>For the log.</summary>
        public string Said { get; }
    }
}
