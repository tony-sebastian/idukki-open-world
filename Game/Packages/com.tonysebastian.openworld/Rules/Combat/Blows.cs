namespace OpenWorld.Rules.Combat
{
    /// <summary>What a blow of the bare hand is: a quick jab or the straight that ends the chain.</summary>
    public enum Blow
    {
        None,
        Jab,
        Punch,
    }

    /// <summary>
    /// Striking with bare hands: a jab, a jab, a straight, as long as he keeps striking. A press during a blow is kept for the next one.
    /// Stepped once a picture; it says when a blow begins and the one moment at which it lands.
    /// </summary>
    public sealed class Blows
    {
        /// <summary>How far before him a blow reaches, in metres.</summary>
        public const float Reach = 1.05f;

        /// <summary>How wide it is.</summary>
        public const float Round = 0.5f;

        const float ChainsWithin = 0.35f;
        const float KeptFrom = 0.15f;
        const int TheStraight = 2;
        const int InAChain = 3;

        float _time;
        float _since;
        int _next;
        bool _again;
        bool _struck;

        /// <summary>The blow he is in the middle of.</summary>
        public Blow Now { get; private set; }

        /// <summary>True for the one step in which the fist arrives.</summary>
        public bool Lands { get; private set; }

        /// <summary>How hard a blow is, for whoever it meets.</summary>
        public static float Force(Blow blow)
        {
            return blow == Blow.Punch ? 42f : 24f;
        }

        /// <param name="free">He stands or walks with nothing in his hands and no menu open.</param>
        /// <param name="asked">The strike button was pressed just now.</param>
        /// <param name="seconds">Since the last step.</param>
        public void Step(bool free, bool asked, float seconds)
        {
            Lands = false;
            if (!free)
            {
                Now = Blow.None;
                return;
            }

            _since += seconds;
            if (Now == Blow.None)
            {
                if (_since > ChainsWithin)
                {
                    _next = 0;
                }

                if (asked)
                {
                    Begin();
                }

                return;
            }

            _time += seconds;
            if (asked && _time > KeptFrom)
            {
                _again = true;
            }

            Lands = !_struck && _time >= ArrivesAt(Now);
            _struck |= Lands;
            if (_time < Lasts(Now))
            {
                return;
            }

            Now = Blow.None;
            _since = 0f;
            if (_again)
            {
                Begin();
            }
        }

        static float Lasts(Blow blow) => blow == Blow.Punch ? 0.62f : 0.48f;

        static float ArrivesAt(Blow blow) => blow == Blow.Punch ? 0.30f : 0.21f;

        void Begin()
        {
            Now = _next % InAChain == TheStraight ? Blow.Punch : Blow.Jab;
            _next++;
            _time = 0f;
            _again = false;
            _struck = false;
        }
    }
}
