using System;

namespace OpenWorld.Rules.Picture
{
    /// <summary>
    /// The level the game picks itself: it begins with one the device can plausibly manage and lets the measured pace correct it. What is
    /// measured while the world still loads does not count (on the owner's phone it did, and he was left on the lowest level for good:
    /// P-0061), and one bad moment does not either. Before it draws less it draws the same with fewer points, as other games on phones do: that
    /// is hardly seen. When it runs well it goes up again, but not twice to what was too much.
    /// </summary>
    public sealed class AutomaticLevel
    {
        /// <summary>The highest it chooses by itself on most devices; above that only for cards that have the memory for it (<see cref="GoesTo"/>).</summary>
        public const int Highest = 3;

        /// <summary>Pictures a second it holds as long as the device can on any level (the owner, 2027-01-01: "at least 30").</summary>
        public const float AtLeast = 30f;

        // Near to it the picture is made a little less sharp; only below it (and by more than a screen's beat may waver) is there less to see.
        const float Uneasy = 34f;
        const float Below = AtLeast * 0.96f;
        const float LooksFor = 3f;
        const float LooksQuicklyFor = 0.8f;
        const float Hitch = 0.15f;
        const float FarFromUsual = 4f;
        const float UsualFollows = 0.1f;
        const int SlowLooksToGoDown = 2;
        const int GoodLooksToGoUp = 2;

        // The steps from one level to the next: the share of the picture's points that is drawn.
        static readonly float[] s_sharp = { 0.72f, 0.85f, 1f };

        readonly float _plenty;
        readonly int _top;
        int _rung;
        int _tooMuch = int.MaxValue;
        int _slow;
        int _bad;
        int _good;
        int _frames;
        float _seconds;
        float _usual;

        /// <param name="most">Most pictures a second there can be: well means close to that.</param>
        /// <param name="highest">The highest level it may go to.</param>
        public AutomaticLevel(int begins, int most, int highest = Highest)
        {
            _top = highest * s_sharp.Length + s_sharp.Length - 1;
            _rung = begins * s_sharp.Length + s_sharp.Length - 1;
            _plenty = MathF.Min(80f, most * 0.92f);
        }

        /// <summary>Behind the game's name at the start nobody sees a change: it looks for shorter times.</summary>
        public bool Hurries { get; set; }

        /// <summary>At its last look the pace was good enough here, or there is nothing less to go to.</summary>
        public bool Content { get; private set; }

        public int Level => _rung / s_sharp.Length;

        /// <summary>The share of the level's own points that is drawn, 1 for all.</summary>
        public float Sharpness => s_sharp[_rung % s_sharp.Length];

        /// <summary>A picture has been drawn. True when something has changed with it.</summary>
        /// <param name="counts">The world is there, no menu is open, the last change of level is a moment ago.</param>
        public bool Drawn(float seconds, bool counts)
        {
            if (!counts)
            {
                _seconds = 0f;
                _frames = 0;
                return false;
            }

            if (IsHitch(seconds))
            {
                return false;
            }

            _seconds += seconds;
            _frames++;
            if (_seconds < (Hurries ? LooksQuicklyFor : LooksFor))
            {
                return false;
            }

            float pace = _frames / _seconds;
            _seconds = 0f;
            _frames = 0;
            return Judge(pace);
        }

        /// <summary>Where a device begins, by the name of its graphics chip and its memory.</summary>
        public static int BeginsAt(string chip, int megabytes, bool phone)
        {
            string name = chip ?? "";
            if (!phone)
            {
                return IsBuiltIn(name) || megabytes < 1500 ? 1 : 2;
            }

            int number = NumberIn(name);
            if (name.Contains("Adreno"))
            {
                return number >= 730 ? 3
                    : number >= 640 ? 2
                    : 1;
            }

            if (name.Contains("Immortalis") || name.Contains("Xclipse") || name.Contains("Apple"))
            {
                return 3;
            }

            return name.Contains("Mali-G7") || name.Contains("Mali-G6") ? 2 : 1;
        }

        /// <summary>The highest level Auto may find by itself: a phone's stays at High, which spares its battery.</summary>
        public static int GoesTo(string chip, int megabytes, bool phone) =>
            phone || IsBuiltIn(chip ?? "") || megabytes < 7500 ? Highest
            : megabytes < 11500 ? 4
            : 5;

        static bool IsBuiltIn(string name) =>
            name.Contains("Intel") || name.Contains("UHD") || name.Contains("Iris") || name.Contains("Vega");

        static int NumberIn(string name)
        {
            int number = 0;
            foreach (char c in name)
            {
                if (char.IsDigit(c))
                {
                    number = number * 10 + (c - '0');
                }
                else if (number >= 100)
                {
                    break;
                }
                else
                {
                    number = 0;
                }
            }

            return number;
        }

        // One picture that hung, for something that was loaded or made, says nothing about what the device can draw: on a Mac that drew 36 a second one of
        // 0.67 s sent Auto down a level (P-0149). Where they all take so long it soon is what is usual.
        bool IsHitch(float seconds)
        {
            bool hitch = _usual > 0f && seconds > Hitch && seconds > _usual * FarFromUsual;
            _usual = _usual > 0f ? Maths.Lerp(_usual, seconds, UsualFollows) : seconds;
            return hitch;
        }

        bool Judge(float pace)
        {
            Content = pace >= Uneasy || _rung == 0;
            _slow = pace < Uneasy ? _slow + 1 : 0;
            _bad = pace < Below ? _bad + 1 : 0;
            _good = pace >= _plenty ? _good + 1 : 0;
            bool less = _bad >= SlowLooksToGoDown && _rung > 0;
            if (less || (_slow >= SlowLooksToGoDown && _rung % s_sharp.Length > 0))
            {
                _tooMuch = _rung;
                return GoTo(less ? WholeLevelDown() : _rung - 1);
            }

            return _good >= GoodLooksToGoUp && _rung < _top && _rung + 1 < _tooMuch && GoTo(_rung + 1);
        }

        // Less sharp is not enough when it is this slow, and step by step it would take a minute: the next level down, with all its points.
        int WholeLevelDown() => Level > 0 ? _rung - _rung % s_sharp.Length - 1 : _rung - 1;

        bool GoTo(int rung)
        {
            _bad = 0;
            _rung = rung;
            _slow = 0;
            _good = 0;
            return true;
        }
    }
}
