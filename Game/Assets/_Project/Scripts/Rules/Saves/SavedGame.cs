using System.Collections.Generic;

namespace Idukki.Rules.Saves
{
    /// <summary>What the player has, as it is kept between two evenings. How it is read and written, and how it grows: <see cref="SaveForm"/>.</summary>
    public sealed class SavedGame
    {
        public const int StartingMoney = 500000;
        public const float Morning = 7.4f;

        /// <summary>Rupees.</summary>
        public int Money { get; set; } = StartingMoney;
        public float Health { get; set; } = 100f;

        /// <summary>The house he last slept in.</summary>
        public string Home { get; set; } = "";

        /// <summary>Houses he has bought.</summary>
        public List<string> Houses { get; } = new();

        /// <summary>Clothes he has bought.</summary>
        public List<string> Clothes { get; } = new();

        /// <summary>And what he has on.</summary>
        public string Wearing { get; set; } = "";

        /// <summary>The time of day, hours since midnight.</summary>
        public float Hour { get; set; } = Morning;

        /// <summary>What the file held that this version of the game does not know. It is written back as it was.</summary>
        internal Dictionary<string, object> Rest { get; } = new();

        /// <summary>The version of the form it was read in, where that is newer than ours; 0 otherwise.</summary>
        internal int Newer { get; set; }
    }
}
