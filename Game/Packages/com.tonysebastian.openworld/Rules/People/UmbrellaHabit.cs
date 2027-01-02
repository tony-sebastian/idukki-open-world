namespace OpenWorld.Rules.People
{
    /// <summary>What somebody does with his umbrella.</summary>
    public enum UmbrellaIs
    {
        /// <summary>In his bag, or he has none.</summary>
        Away,

        /// <summary>Folded, in his hand.</summary>
        Folded,

        /// <summary>Over his head.</summary>
        Up,
    }

    /// <summary>What somebody knows of the rain and of himself at one moment.</summary>
    public struct UmbrellaNow
    {
        /// <summary>0 dry, 1 a downpour.</summary>
        public float Rain;

        /// <summary>Something over him keeps the rain off.</summary>
        public bool UnderARoof;

        public bool InAVehicle;

        /// <summary>He can hold something in them.</summary>
        public bool HandsAreFree;
    }

    /// <summary>
    /// When somebody puts his umbrella up, folds it, and puts it away. Everybody in his own time: nobody in a street does it at the same moment. Under a roof
    /// and in a vehicle it is folded and kept in the hand; after the rain he carries it a while, for it is wet.
    /// </summary>
    public sealed class UmbrellaHabit
    {
        const float Begins = 0.12f; // of rain, to open it for
        const float Ends = 0.06f; // and when it is over
        const float CarriedFor = 240f; // seconds, after the rain
        const int OneInSoManyHasNone = 5;

        readonly bool _has;
        readonly float _slow;
        float _wishedFor;
        float _dry = CarriedFor;
        bool _rains;
        bool _begun;
        bool _wasUnderARoof;
        UmbrellaIs _wish;

        /// <param name="voice">His number, by which he differs from others.</param>
        public UmbrellaHabit(int voice)
        {
            _has = voice % OneInSoManyHasNone != OneInSoManyHasNone - 1;
            _slow = voice * 0.381966f % 1f; // spread evenly, neighbours far apart
        }

        public bool HasOne => _has;

        /// <summary>Whether his is the long one with a crook (kaalan kuda), which the old have, or one that slides together and fits a bag.</summary>
        public static bool HasTheLongOne(int voice, bool old, bool womanOrChild)
        {
            int of =
                old ? 5
                : womanOrChild ? 1
                : 3;
            return voice / OneInSoManyHasNone % 6 < of;
        }

        public UmbrellaIs Is { get; private set; }

        /// <summary>A moment more.</summary>
        public UmbrellaIs Step(float dt, UmbrellaNow now)
        {
            if (!_has)
            {
                return Is;
            }

            _rains = now.Rain > (_rains ? Ends : Begins);
            _dry = _rains ? 0f : _dry + dt;
            UmbrellaIs wish = Wish(now);
            if (!_begun || (now.InAVehicle && Is == UmbrellaIs.Up))
            {
                // Somebody who comes into sight in the rain has had it up all along; and nobody sits down under an open one.
                _begun = true;
                Is = _wish = wish;
                return Is;
            }

            _wishedFor = wish == _wish ? _wishedFor + dt : 0f;
            _wish = wish;
            if (_wish != Is && _wishedFor >= After(now))
            {
                Is = _wish;
            }

            _wasUnderARoof = now.UnderARoof || now.InAVehicle || (_wasUnderARoof && Is != UmbrellaIs.Up);
            return Is;
        }

        UmbrellaIs Wish(UmbrellaNow now)
        {
            if (_rains && !now.UnderARoof && !now.InAVehicle && now.HandsAreFree)
            {
                return UmbrellaIs.Up;
            }

            return _dry < CarriedFor ? UmbrellaIs.Folded : UmbrellaIs.Away;
        }

        // How long he takes to come to it, in seconds.
        float After(UmbrellaNow now)
        {
            if (!now.HandsAreFree)
            {
                return 0f; // he runs, or defends himself
            }

            switch (_wish)
            {
                case UmbrellaIs.Up:
                    return _wasUnderARoof ? 0.2f : (0.8f + 7f * _slow) / (0.5f + now.Rain);
                case UmbrellaIs.Folded:
                    return _rains ? 1.2f + 2.5f * _slow : 3f + 12f * _slow;
                default:
                    return 0f;
            }
        }
    }
}
