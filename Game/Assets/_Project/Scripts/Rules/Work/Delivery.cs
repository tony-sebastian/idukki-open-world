using System;

namespace Idukki.Rules.Work
{
    /// <summary>
    /// The other living of the hills: carrying cardamom, pepper, coffee, rice or vegetables from a trader to another place. Stop
    /// before his shop, take the load, drive it there whole. It pays by the kilometre; a crash spoils some of it.
    /// </summary>
    public sealed class Delivery
    {
        /// <summary>He must stop within so many metres of the place.</summary>
        public const float StopWithin = 30f;

        /// <summary>Slower than this the vehicle counts as standing.</summary>
        public const float StandingKmh = 2f;

        /// <summary>However rough the road, this share of a load arrives.</summary>
        public const float LeastLeftWhole = 0.3f;

        const float LeftFarBehind = 60f;
        const float LoadsFor = 5f;
        const float DroveOffKmh = 6f;
        const float AKnockSpoilsAbove = 4f;
        const float SpoiltByAKnock = 0.02f;
        const float AllOfItIsMoreThan = 0.95f;
        const float ShowsTheWayAgainBeyond = 90f;

        readonly IDeliveryWorld _world;
        float _stillLoadingFor;

        public Delivery(IDeliveryWorld world)
        {
            _world = world;
        }

        /// <summary>Where he is in this work.</summary>
        public DeliveryStage Stage { get; private set; }

        /// <summary>What the trader pays if all of it arrives, in rupees.</summary>
        public int Pay { get; private set; }

        /// <summary>How much of the load is still good, 1 down to <see cref="LeastLeftWhole"/>.</summary>
        public float Whole { get; private set; } = 1f;

        /// <summary>He stands before a trader ready to load: his vehicle stands, and nobody rides in it for money.</summary>
        public static bool MayLoad(float speedKmh, bool drivesForFares, bool hasAPassenger)
        {
            return speedKmh <= StandingKmh && !drivesForFares && !hasAPassenger;
        }

        /// <summary>The vehicle with the load is lost to him: left far behind, or burning.</summary>
        public static bool IsLost(bool drivesIt, float metresFromIt, bool burning)
        {
            return burning || (!drivesIt && metresFromIt > LeftFarBehind);
        }

        /// <summary>
        /// The work key. With a load, it is given back. Without one, before a trader's shop, a load is taken. True if the key was
        /// meant for this work.
        /// </summary>
        public bool WorkKey(bool beforeATrader)
        {
            if (Stage != DeliveryStage.None)
            {
                Drop();
                _world.Tell(DeliveryNews.GivenBack, 0);
                return true;
            }

            if (!beforeATrader)
            {
                return false;
            }

            if (!_world.FindDestination(out float metres, out bool byAuto))
            {
                return false;
            }

            Pay = Fares.ForALoad(metres, byAuto);
            Whole = 1f;
            _stillLoadingFor = LoadsFor;
            Stage = DeliveryStage.Loading;
            _world.Tell(DeliveryNews.Loading, 0);
            return true;
        }

        /// <summary>The vehicle has been struck so hard. A hard knock spoils some of what it carries.</summary>
        public void Struck(float strength)
        {
            if (Stage != DeliveryStage.Carrying || strength <= AKnockSpoilsAbove)
            {
                return;
            }

            Whole = MathF.Max(LeastLeftWhole, Whole - SpoiltByAKnock * strength);
        }

        /// <summary>The work is given up without a word: he is no longer there to do it.</summary>
        public void GiveUp()
        {
            Drop();
        }

        /// <summary>One step of time.</summary>
        public void Step(in DeliverySight sight, float dt)
        {
            if (Stage == DeliveryStage.None)
            {
                return;
            }

            if (sight.VehicleLost)
            {
                Drop();
                _world.Tell(DeliveryNews.Lost, 0);
                return;
            }

            if (Stage == DeliveryStage.Loading)
            {
                Load(sight, dt);
            }
            else
            {
                Carry(sight);
            }
        }

        void Load(in DeliverySight sight, float dt)
        {
            if (sight.SpeedKmh > DroveOffKmh)
            {
                Drop();
                _world.Tell(DeliveryNews.DroveOffWithoutIt, 0);
                return;
            }

            float before = _stillLoadingFor;
            _stillLoadingFor -= dt;
            bool anotherSecondGone = (int)MathF.Floor(before) != (int)MathF.Floor(_stillLoadingFor);
            if (anotherSecondGone)
            {
                _world.ASackGoesOn();
            }

            if (_stillLoadingFor > 0f)
            {
                return;
            }

            Stage = DeliveryStage.Carrying;
            _world.PutOn();
            _world.ShowTheWay();
            _world.Tell(DeliveryNews.WhereTo, Pay);
        }

        void Carry(in DeliverySight sight)
        {
            bool stoppedThere = sight.SpeedKmh < StandingKmh && sight.ToDestination < StopWithin;
            if (!stoppedThere)
            {
                if (!sight.WayIsShown && sight.ToDestination > ShowsTheWayAgainBeyond)
                {
                    _world.ShowTheWay();
                }

                return;
            }

            int paid = Fares.PaidForALoad(Pay, Whole);
            bool allOfIt = Whole > AllOfItIsMoreThan;
            _world.Pay(paid);
            Drop();
            _world.Tell(allOfIt ? DeliveryNews.DeliveredWhole : DeliveryNews.DeliveredSpoilt, paid);
        }

        void Drop()
        {
            _world.TakeOff();
            Stage = DeliveryStage.None;
        }
    }
}
