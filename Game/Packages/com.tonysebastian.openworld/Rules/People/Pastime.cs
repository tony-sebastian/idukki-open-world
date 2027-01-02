namespace OpenWorld.Rules.People
{
    /// <summary>What changes in somebody's pastime in this step.</summary>
    public enum PastimeNews
    {
        None,

        /// <summary>He begins with it.</summary>
        Begins,

        /// <summary>He lifts the glass again.</summary>
        DrinksAgain,

        /// <summary>He has drunk, and only holds the glass for a while.</summary>
        LowersIt,

        /// <summary>He drops it: something else calls for him.</summary>
        Drops,
    }

    /// <summary>
    /// What somebody does when nothing else calls for him: talks to the one opposite, holds a telephone, drinks his tea, sits on a
    /// bench. Somebody walking up, a vehicle or a fright interrupts it, and after a while he takes it up again.
    /// </summary>
    public sealed class Pastime
    {
        const float OneDraught = 3.2f;

        readonly bool _drinks;
        readonly int _voice;
        float _soon;
        float _since;

        /// <param name="drinks">One draught, and then the glass is only held for a while.</param>
        /// <param name="voice">His number: no two do it in step.</param>
        public Pastime(bool drinks, int voice)
        {
            _drinks = drinks;
            _voice = voice;
        }

        public bool AtIt { get; private set; }

        /// <summary>A step. <paramref name="free"/>: nothing else calls for him.</summary>
        public PastimeNews Step(bool free, float seconds)
        {
            if (!free)
            {
                bool was = AtIt;
                AtIt = false;
                _soon = 1.2f + _voice % 3;
                return was ? PastimeNews.Drops : PastimeNews.None;
            }

            if (!AtIt)
            {
                _soon -= seconds;
                if (_soon > 0f)
                {
                    return PastimeNews.None;
                }

                AtIt = true;
                _since = 0f;
                return PastimeNews.Begins;
            }

            return _drinks ? Drink(seconds) : PastimeNews.None;
        }

        PastimeNews Drink(float seconds)
        {
            float before = _since;
            _since += seconds;
            if (_since > 7f + _voice % 6)
            {
                _since = 0f;
                return PastimeNews.DrinksAgain;
            }

            return _since > OneDraught && before <= OneDraught ? PastimeNews.LowersIt : PastimeNews.None;
        }
    }

    /// <summary>Walking up and down a stretch of road, with a pause at each end.</summary>
    public sealed class Beat
    {
        const float There = 0.3f;

        readonly int _voice;
        float _rest;

        public Beat(int voice)
        {
            _voice = voice;
        }

        /// <summary>He is on his way to the far end.</summary>
        public bool Outbound { get; private set; } = true;

        /// <summary>He begins again from where he is.</summary>
        public void Restart() => Outbound = true;

        /// <summary>He stops for so long, and then goes on.</summary>
        public void StandStill(float seconds) => _rest = System.Math.Max(_rest, seconds);

        /// <summary>Whether he walks in this step, with so many metres still to go.</summary>
        public bool Walks(float metresToGo, float seconds)
        {
            _rest -= seconds;
            if (metresToGo >= There)
            {
                return _rest <= 0f;
            }

            Outbound = !Outbound;
            _rest = 2.5f + _voice % 4;
            return false;
        }
    }
}
