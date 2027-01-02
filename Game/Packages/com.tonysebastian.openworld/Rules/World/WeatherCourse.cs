namespace OpenWorld.Rules.World
{
    /// <summary>
    /// The course of the weather: clear days, cloud, mist, rain and downpours, one going over into the next in under a minute. It clouds
    /// over before it rains and a downpour thins out before it stops; the ground takes a minute to get wet and longer to dry, and a wet
    /// road holds a wheel less. Chance comes in from outside, as numbers from 0 to 1, so the same numbers give the same weather.
    /// </summary>
    public sealed class WeatherCourse
    {
        /// <summary>Seconds one weather takes to go over into the next.</summary>
        public const float GoesOver = 45f;

        /// <summary>Seconds the ground takes to get wet in middling rain.</summary>
        public const float WetIn = 60f;

        /// <summary>Seconds it takes to dry.</summary>
        public const float DryIn = 200f;

        /// <summary>Seconds the puddles take to fill once the ground is wet, and to dry up: long after the road.</summary>
        public const float PoolsIn = 80f;
        public const float PoolsDryIn = 600f;

        /// <summary>The share of its hold a wheel loses on a road that is wet through.</summary>
        public const float LessHoldWhenWet = 0.20f;

        const float RainThatWets = 0.05f;
        const float RunsOffFrom = 0.6f; // so wet is the ground before water stands on it

        // How each looks when it is fully there, in the order of the kinds.
        static readonly Air[] Full =
        {
            new Air(0f, 0f, 0f, 0f),
            new Air(0.85f, 0.18f, 1.4f, 0f),
            new Air(0.9f, 0.10f, 9f, 0f),
            new Air(1f, 0.45f, 3.2f, 0.5f),
            new Air(1f, 0.8f, 5.5f, 1f),
        };

        // From each kind to the next: how likely, in the order of the kinds.
        static readonly float[][] Next =
        {
            new[] { 0f, 0.75f, 0.25f, 0f, 0f },
            new[] { 0.45f, 0f, 0.05f, 0.5f, 0f },
            new[] { 0.6f, 0.4f, 0f, 0f, 0f },
            new[] { 0f, 0.6f, 0.1f, 0f, 0.3f },
            new[] { 0f, 0.15f, 0f, 0.85f, 0f },
        };

        // How long each lasts, in minutes: at least, at most.
        static readonly float[] AtLeast = { 5f, 2f, 3f, 1.5f, 1f };
        static readonly float[] AtMost = { 20f, 8f, 6f, 12f, 6f };

        Air _from;
        float _over = 1f;
        float _until;

        /// <summary>Begins on a clear day that lasts so many minutes.</summary>
        public WeatherCourse(float firstMinutes)
        {
            _until = firstMinutes * 60f;
        }

        /// <summary>The weather it is, or is going over to.</summary>
        public WeatherKind Now { get; private set; }

        /// <summary>The air as it is at this moment, between the last weather and this one.</summary>
        public Air Air { get; private set; }

        /// <summary>How wet the ground is, 0 to 1.</summary>
        public float Wet { get; private set; }

        /// <summary>How full the puddles are, 0 to 1.</summary>
        public float Pools { get; private set; }

        /// <summary>Kept as it is until changed again: for checking, and for the story.</summary>
        public bool Held { get; private set; }

        /// <summary>How much of its hold a wheel keeps: 1 on a dry road.</summary>
        public float Hold => 1f - LessHoldWhenWet * Wet;

        /// <summary>How hard it blows: 1 on a breezy day, still in thick mist, twice as much in a downpour.</summary>
        public float Wind
        {
            get
            {
                float stillInMist = Air.Rain > 0.1f || Air.Mist <= 3f ? 0f : 0.07f * (Air.Mist - 3f);
                return Maths.Clamp(0.85f + 0.25f * Air.Dark + 0.9f * Air.Rain * Air.Rain - stillInMist, 0.3f, 2.1f);
            }
        }

        /// <summary>A kind of weather when it is fully there.</summary>
        public static Air FullyThere(WeatherKind kind)
        {
            return Full[(int)kind];
        }

        /// <summary>What comes after a kind of weather, by a roll from 0 to 1.</summary>
        public static WeatherKind After(WeatherKind kind, float roll)
        {
            float[] next = Next[(int)kind];
            for (int i = 0; i < next.Length; i++)
            {
                roll -= next[i];
                if (roll <= 0f && next[i] > 0f)
                {
                    return (WeatherKind)i;
                }
            }
            return WeatherKind.Clear;
        }

        /// <summary>
        /// Goes over to a kind of weather. <paramref name="atOnce"/>: without the time it takes, and the ground is wet or dry with it;
        /// <paramref name="hold"/>: and stays there. <paramref name="lasts"/>, 0 to 1, says how long it lasts between the shortest
        /// and the longest that kind does.
        /// </summary>
        public void Set(WeatherKind kind, bool atOnce, bool hold, float lasts)
        {
            Now = kind;
            Held = hold;
            _from = Air;
            _over = atOnce ? 1f : 0f;
            _until = Maths.Lerp(AtLeast[(int)kind], AtMost[(int)kind], lasts) * 60f;
            if (!atOnce)
            {
                return;
            }

            Air = Full[(int)kind];
            Wet = Air.Rain > 0f ? 1f : 0f;
            Pools = Wet;
        }

        /// <summary>Lets it change by itself again.</summary>
        public void Release()
        {
            Held = false;
        }

        /// <summary>Counts the time this weather has left. True when it is over and another is due.</summary>
        public bool Due(float dt)
        {
            if (Held)
            {
                return false;
            }

            _until -= dt;
            return _until <= 0f;
        }

        /// <summary>One step of time: the air goes on over to the weather it is, and the ground gets wetter or dries.</summary>
        public void Step(float dt)
        {
            _over = Maths.Towards(_over, 1f, dt / GoesOver);
            float t = Maths.SmoothStep(0f, 1f, _over);
            Air to = Full[(int)Now];
            // The cloud comes before the rain, and stays a little after it.
            float rainShare = to.Rain < _from.Rain ? t * 1.6f : t * 1.6f - 0.6f;
            float cloud = Maths.Lerp(_from.Cloud, to.Cloud, t);
            float dark = Maths.Lerp(_from.Dark, to.Dark, t);
            float mist = Maths.Lerp(_from.Mist, to.Mist, t);
            float rain = Maths.Lerp(_from.Rain, to.Rain, rainShare);
            Air = new Air(cloud, dark, mist, rain);
            bool wetting = rain > RainThatWets;
            float takes = wetting ? WetIn / Maths.Lerp(0.6f, 2f, rain) : DryIn;
            Wet = Maths.Towards(Wet, wetting ? 1f : 0f, dt / takes);
            if (!wetting)
            {
                Pools = Maths.Towards(Pools, 0f, dt / PoolsDryIn);
            }
            else if (Wet > RunsOffFrom)
            {
                Pools = Maths.Towards(Pools, 1f, dt / PoolsIn);
            }
        }
    }
}
