namespace OpenWorld.Rules.Vehicles
{
    /// <summary>
    /// A vehicle's lamps. They come on by themselves when it gets dark and somebody sits in it, and go off in the morning; the driver
    /// can switch them himself, and his switch holds until dusk or dawn comes round. A wreck and a drowned vehicle have none.
    /// </summary>
    public sealed class Lamps
    {
        /// <summary>Darker than this (0 day, 1 night) they come on.</summary>
        public const float DarkOn = 0.35f;

        /// <summary>Lighter than this they go off again: a little apart from the other, so they do not flicker at dusk.</summary>
        public const float DarkOff = 0.25f;

        /// <summary>Beyond so many metres from the eye a vehicle's beam is not lit, only its glass.</summary>
        public const float BeamSeenWithin = 120f;

        /// <summary>A beam looks so many degrees down, and where there are two each looks a little outwards.</summary>
        public const float Down = 3.2f;
        public const float Out = 1.5f;

        const float Glass = 0.09f; // from a lamp's edge to its middle
        const float OneLamp = 0.3f; // nearer together than this they are one: the auto has a single lamp in the middle

        // How many beams besides the player's own are lit at once, by graphics level, lowest first.
        static readonly int[] Most = { 1, 1, 4, 6, 8 };

        bool _dark;
        bool _byHand;
        bool _handSays;

        /// <summary>They are on.</summary>
        public bool On { get; private set; }

        /// <summary>
        /// One look at the world. <paramref name="darkness"/>: 0 by day, 1 at night. <paramref name="pressed"/>: the driver pressed the
        /// switch just now. <paramref name="dead"/>: wrecked or drowned. <paramref name="occupied"/>: somebody sits in it.
        /// </summary>
        public bool Step(float darkness, bool pressed, bool dead, bool occupied)
        {
            bool dark = darkness > (_dark ? DarkOff : DarkOn);
            if (dark != _dark)
            {
                _byHand = false;
            }

            _dark = dark;
            if (pressed)
            {
                _handSays = !On;
            }

            if (pressed)
            {
                _byHand = true;
            }

            bool wanted = _byHand ? _handSays : dark && occupied;
            On = !dead && wanted;
            return On;
        }

        /// <summary>How bright the tail lamps are, 0 to 1: dim with the lamps on, bright under the brake, and the brake shows by day too.</summary>
        public static float Tail(bool on, bool braking, bool occupied, bool dead)
        {
            if (on)
            {
                return braking ? 1f : 0.35f;
            }

            return braking && occupied && !dead ? 0.8f : 0f;
        }

        /// <summary>The white lamps behind: lit only in reverse.</summary>
        public static bool Backwards(int gear, bool occupied, bool dead) => gear < 0 && occupied && !dead;

        /// <summary>The share of its full strength the beam has: at dusk a quarter, for one hardly sees it yet.</summary>
        public static float Beam(float darkness)
        {
            return Maths.Lerp(0.25f, 1f, darkness);
        }

        /// <summary>How far from the middle each lamp sits, given how far the glass reaches to the side; 0 for a single lamp.</summary>
        public static float Apart(float halfWidth) => halfWidth < OneLamp ? 0f : halfWidth - Glass;

        /// <summary>How many beams are thrown with the lamps so far from the middle.</summary>
        public static int Beams(float apart) => apart > 0f ? 2 : 1;

        /// <summary>What each beam has of the whole: two lie over one another in the middle of the road.</summary>
        public static float Share(int beams) => beams > 1 ? 0.62f : 1f;

        /// <summary>How many beams of other vehicles are lit at once on a graphics level (0 lowest).</summary>
        public static int MostBeams(int graphicsLevel)
        {
            int level = (int)Maths.Clamp(graphicsLevel, 0, Most.Length - 1);
            return Most[level];
        }

        /// <summary>Whether this vehicle's beam is lit: near enough to the eye, and fewer lit ones nearer than the level allows.</summary>
        public static bool BeamLit(float metresFromTheEye, int litOnesNearer, int most)
        {
            return metresFromTheEye <= BeamSeenWithin && litOnesNearer < most;
        }
    }
}
