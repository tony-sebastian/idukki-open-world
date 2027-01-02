namespace OpenWorld.Rules.Diagnostics
{
    /// <summary>
    /// A wait counted in frames: started with a number, it says "now" once, that many frames later, and then nothing until it is
    /// started again. The log uses it to read the screen a few frames after a menu opens, when the menu has been laid out.
    /// </summary>
    public sealed class Countdown
    {
        int _left = -1;

        /// <summary>A countdown that is not running.</summary>
        public Countdown() { }

        /// <summary>A countdown already running, with this many frames to go.</summary>
        public Countdown(int frames)
        {
            Start(frames);
        }

        /// <summary>True while it is counting.</summary>
        public bool Running => _left >= 0;

        /// <summary>Starts it, or starts it again, with this many frames to go.</summary>
        public void Start(int frames)
        {
            _left = frames < 0 ? 0 : frames;
        }

        /// <summary>
        /// One frame. True exactly once, when the frames have passed. A frame on which <paramref name="counting"/> is false does
        /// not count: the wait stands still (the ground is not there yet).
        /// </summary>
        public bool Tick(bool counting = true)
        {
            if (_left < 0 || !counting)
            {
                return false;
            }

            if (_left > 0)
            {
                _left--;
                return false;
            }

            _left = -1;
            return true;
        }
    }
}
