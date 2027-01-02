namespace OpenWorld.Player
{
    /// <summary>Something he strikes with: a sword, his fists.</summary>
    public interface IStrikes
    {
        /// <summary>He has it in his hand.</summary>
        bool Drawn { get; }

        /// <summary>He is at it, and turns to where he strikes.</summary>
        bool Aiming { get; }

        /// <summary>The movement it asks of his body; null for none.</summary>
        string Clip { get; }

        /// <summary>How far the stroke turns him, in degrees.</summary>
        float Turn { get; }

        /// <summary>How far a leaping stroke lifts him off the ground, in metres.</summary>
        float Lift { get; }
    }
}
