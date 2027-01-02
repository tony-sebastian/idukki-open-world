namespace OpenWorld.Rules.Picture
{
    /// <summary>
    /// Whether a device is too slow for the game: even the lowest level does not run there, look after look. Said once after the game is opened, and not for
    /// one bad moment (the owner, 2027-01-01).
    /// </summary>
    public sealed class TooSlow
    {
        /// <summary>Pictures a second that can still be played.</summary>
        public const float Playable = 25f;

        const float LooksFor = 4f; // seconds
        const int Looks = 4;
        const int LeastMemory = 3500; // megabytes: with less the game is closed by the phone, however fast it is

        int _slow;
        int _frames;
        float _seconds;
        bool _said;

        public static string Words(bool phone) =>
            phone
                ? "This phone may be too slow for this game: even Extra Low does not run smoothly."
                : "This computer may be too slow for this game: even Extra Low does not run smoothly.";

        /// <summary>A picture has been drawn. True once, when it is time to say so.</summary>
        /// <param name="counts">The lowest level is on, the world is there and no menu is open.</param>
        /// <param name="memory">Megabytes the device has.</param>
        public bool Drawn(float seconds, bool counts, int memory)
        {
            if (_said || !counts)
            {
                _slow = counts ? _slow : 0;
                _seconds = 0f;
                _frames = 0;
                return false;
            }

            _seconds += seconds;
            _frames++;
            if (_seconds < LooksFor)
            {
                return false;
            }

            _slow = _frames / _seconds < Playable ? _slow + 1 : 0;
            _seconds = 0f;
            _frames = 0;
            _said = _slow >= (memory < LeastMemory ? 1 : Looks);
            return _said;
        }
    }
}
