namespace Idukki.Rules
{
    /// <summary>
    /// What of the game is switched on. A thing the owner has put aside for now stays built and tested, and is off here; its tests
    /// switch it on for themselves.
    /// </summary>
    public static class Features
    {
        /// <summary>
        /// The police, and the levels at which they look for him. Off: the owner, 2026-12-29, "star levels and all not required...
        /// police also not required right now".
        /// </summary>
        public const bool Police = false;
    }
}
