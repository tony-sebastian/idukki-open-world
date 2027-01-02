namespace OpenWorld.Rules.World
{
    /// <summary>Where a drummer's hand is in the music.</summary>
    public readonly struct Stroke
    {
        /// <summary>Seconds since its last stroke.</summary>
        public readonly float Since;

        /// <summary>Seconds to its next.</summary>
        public readonly float Until;

        /// <summary>How hard the next one is, 0 to 1.</summary>
        public readonly float Force;

        public Stroke(float since, float until, float force)
        {
            Since = since;
            Until = until;
            Force = force;
        }
    }
}
