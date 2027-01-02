using OpenWorld.Core;
using OpenWorld.Rules.Picture;
using UnityEngine;

namespace OpenWorld.Rendering
{
    /// <summary>Hears from the rule (<see cref="TooSlow"/>) that this device cannot run the game, and keeps the words until somebody shows them.</summary>
    public sealed class SlowDevice
    {
        readonly TooSlow _rule = new TooSlow();
        string _words = "";

        public void Drawn(float seconds, bool counts)
        {
            if (!_rule.Drawn(seconds, counts, SystemInfo.systemMemorySize))
            {
                return;
            }

            _words = TooSlow.Words(QualityLevels.Phone);
            GameLog.Note("graphics", _words);
        }

        /// <summary>What is to be said to the player; empty when there is nothing, and after it has been taken.</summary>
        public string Take()
        {
            string words = _words;
            _words = "";
            return words;
        }
    }
}
