using System.Collections.Generic;

namespace OpenWorld.Rules.Touch
{
    /// <summary>
    /// Fingers that belong to a window floating over the game: one that is put down inside it is the window's until it is lifted, wherever it goes, and one
    /// that is put down outside is the game's, even when it slides over the window.
    /// </summary>
    public sealed class FingersTaken
    {
        readonly Dictionary<int, bool> _down = new Dictionary<int, bool>();
        readonly List<int> _lifted = new List<int>();
        readonly HashSet<int> _there = new HashSet<int>();

        /// <summary>Whether this finger, which is down now, is the window's.</summary>
        /// <param name="inside">Whether it is inside the window now.</param>
        public bool Takes(int finger, bool inside)
        {
            _there.Add(finger);
            if (!_down.TryGetValue(finger, out bool taken))
            {
                taken = inside;
                _down[finger] = taken;
            }

            return taken;
        }

        /// <summary>All fingers have been asked about: those not named are lifted.</summary>
        public void Done()
        {
            _lifted.Clear();
            foreach (int finger in _down.Keys)
            {
                if (!_there.Contains(finger))
                {
                    _lifted.Add(finger);
                }
            }

            foreach (int finger in _lifted)
            {
                _down.Remove(finger);
            }

            _there.Clear();
        }
    }
}
