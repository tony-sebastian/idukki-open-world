using System;

namespace OpenWorld.Rules.Diagnostics
{
    /// <summary>How much the game writes into its log. Each level writes everything the one before it does.</summary>
    public enum Detail
    {
        /// <summary>What the game is running on, and every warning and error.</summary>
        Quiet = 0,

        /// <summary>Also what changes seldom: a level of graphics chosen, a game saved, a part of the world arriving.</summary>
        Normal = 1,

        /// <summary>Also the steady pulse, every event, and what is on the screen. For finding faults.</summary>
        Full = 2,
    }

    /// <summary>Which lines a chosen level of detail lets through, and the level a start option names.</summary>
    public static class LogDetail
    {
        /// <summary>The level until the game is released: everything, so that a log sent in says what happened.</summary>
        public const Detail Usual = Detail.Full;

        /// <summary>True when a line of this level is written at the chosen level.</summary>
        public static bool Writes(Detail chosen, Detail line)
        {
            return line <= chosen;
        }

        /// <summary>The level a word after the start option <c>-idukki-log</c> asks for; the usual one for any other word.</summary>
        public static Detail From(string word)
        {
            if (string.Equals(word, "quiet", StringComparison.OrdinalIgnoreCase))
            {
                return Detail.Quiet;
            }

            if (string.Equals(word, "normal", StringComparison.OrdinalIgnoreCase))
            {
                return Detail.Normal;
            }

            if (string.Equals(word, "full", StringComparison.OrdinalIgnoreCase))
            {
                return Detail.Full;
            }

            return Usual;
        }
    }
}
