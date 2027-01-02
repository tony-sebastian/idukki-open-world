namespace OpenWorld.Rules
{
    /// <summary>
    /// What marks the things this game leaves on a machine or is started with. The next game that stands on this core puts its own here.
    /// Never change it in a game that is out: what the player chose is kept under it.
    /// </summary>
    public static class ThisGame
    {
        /// <summary>Before every setting that Unity keeps for the player.</summary>
        public const string Keys = "Idukki.";

        /// <summary>Before every start option.</summary>
        public const string Options = "-idukki-";

        /// <summary>Before the name of every log file.</summary>
        public const string Files = "idukki-";
    }
}
