namespace OpenWorld.Rules.World
{
    /// <summary>
    /// The lamps of the evening that give real light: a few lights go with the player and stand at the nearest street lamps and open
    /// shops. How many, which count as nearest, and how bright each burns.
    /// </summary>
    public static class EveningLamps
    {
        /// <summary>Beyond so many metres from the eye a lamp gives no light of its own.</summary>
        public const float Reach = 170f;

        /// <summary>Seconds between two looks at which lamps are nearest.</summary>
        public const float LooksEvery = 0.4f;

        /// <summary>Lighter than this (0 day, 1 night) none burn.</summary>
        public const float DarkEnough = 0.05f;

        /// <summary>The share of itself a light comes up or goes down by in a second.</summary>
        public const float ComesUpASecond = 2.5f;

        /// <summary>Fainter than this a light is put out.</summary>
        public const float Faintest = 0.02f;

        /// <summary>More lights than this are never made, whatever the level: the most at once and a few still fading.</summary>
        public const int MostMade = 24;

        const float StreetLampFull = 62f;
        const float ShopFull = 11f;
        const float ShopCountsFarther = 1.25f;

        // How many burn at once, by graphics level, lowest first.
        static readonly int[] Most = { 2, 3, 8, 14, 20 };

        /// <summary>How many lights burn at once on a graphics level (0 lowest) at a darkness: none by day.</summary>
        public static int Wanted(float dark, int graphicsLevel)
        {
            if (dark <= DarkEnough)
            {
                return 0;
            }

            int level = (int)Maths.Clamp(graphicsLevel, 0, Most.Length - 1);
            return Most[level];
        }

        /// <summary>How far a lamp counts as being when the nearest are picked: a shop a quarter farther than a street lamp.</summary>
        public static float CountsAs(float metres, bool shop)
        {
            return shop ? metres * ShopCountsFarther : metres;
        }

        /// <summary>A step of a light coming up where it is wanted, or going down where it is not.</summary>
        public static float Up(float up, bool wanted, float dt)
        {
            return Maths.Towards(up, wanted ? 1f : 0f, dt * ComesUpASecond);
        }

        /// <summary>How bright a light burns: by the dark, by how far it has come up, and fading out toward the edge of its reach.</summary>
        public static float Strength(bool streetLamp, float dark, float up, float metresFromTheEye)
        {
            float full = streetLamp ? StreetLampFull : ShopFull;
            return full * dark * up * Maths.InverseLerp(Reach, Reach * 0.7f, metresFromTheEye);
        }
    }
}
