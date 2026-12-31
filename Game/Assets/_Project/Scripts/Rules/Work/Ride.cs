namespace Idukki.Rules.Work
{
    /// <summary>
    /// A living: carrying passengers by auto or by jeep, as people here do. With work switched on somebody a little way off wants to go
    /// somewhere; stop beside him, he gets in and says where; stop near there, he pays by the meter and walks off. A bump on the way
    /// costs the tip and then some of the fare.
    /// </summary>
    public sealed class Ride
    {
        /// <summary>He must stop within so many metres of the passenger.</summary>
        public const float StopWithin = 11f;

        /// <summary>And within so many of the place the passenger wants to go.</summary>
        public const float StopWithinThere = 28f;

        /// <summary>Slower than this the vehicle counts as standing.</summary>
        public const float StandingKmh = 2f;

        const float LooksEvery = 2f;
        const float LooksAgainAfterARide = 6f;
        const float WaitsAtTheDoorFor = 9f;
        const float AtTheDoor = 0.75f;
        const float DroveOffKmh = 8f;
        const float LeftBehindAt = StopWithin * 1.6f;
        const float ABumpIsStrongerThan = 2.5f;
        const float ShowsTheWayAgainBeyond = 80f;

        readonly IRideWorld _world;
        float _looksAgainIn;
        float _waitsFor;

        public Ride(IRideWorld world)
        {
            _world = world;
        }

        /// <summary>Where he is in his work.</summary>
        public RideStage Stage { get; private set; }

        /// <summary>What the passenger will pay for a ride without a bump, in rupees.</summary>
        public int Fare { get; private set; }

        /// <summary>How often the passenger has been shaken on this ride.</summary>
        public int Bumps { get; private set; }

        /// <summary>He begins to take passengers. Nothing happens if he already does.</summary>
        public void Start()
        {
            if (Stage != RideStage.Off)
            {
                return;
            }

            Stage = RideStage.Looking;
            _looksAgainIn = 0f;
            _world.Tell(RideNews.Looking, 0, 0);
        }

        /// <summary>The work key at the wheel: begins the work, or ends it. Ended with a passenger aboard, he gets down without paying.</summary>
        public void WorkKey()
        {
            if (Stage == RideStage.Off)
            {
                Start();
            }
            else
            {
                Stop(Stage == RideStage.Carrying ? RideNews.GetsDownUnpaid : RideNews.NoMore, true);
            }
        }

        /// <summary>The vehicle has been struck so hard. With a passenger aboard a hard knock is a bump.</summary>
        public void Struck(float strength)
        {
            if (Stage == RideStage.Carrying && strength > ABumpIsStrongerThan)
            {
                Bumps++;
            }
        }

        /// <summary>One step of time.</summary>
        public void Step(in RideSight sight, float dt)
        {
            if (Stage == RideStage.Off)
            {
                return;
            }

            // Out of the vehicle the work is over, except while the passenger is still getting in.
            bool stillGettingIn = Stage == RideStage.Boarding && sight.VehicleThere;
            if (!sight.AtTheWheel && !stillGettingIn)
            {
                bool unpaid = Stage == RideStage.Carrying;
                Stop(RideNews.GetsDownUnpaid, unpaid);
                return;
            }

            if (Stage == RideStage.Looking)
            {
                Look(dt);
            }
            else if (Stage == RideStage.ToPassenger)
            {
                Approach(sight);
            }
            else if (Stage == RideStage.Boarding)
            {
                Board(sight, dt);
            }
            else
            {
                Carry(sight);
            }
        }

        void Look(float dt)
        {
            _looksAgainIn -= dt;
            if (_looksAgainIn > 0f)
            {
                return;
            }

            _looksAgainIn = LooksEvery;
            if (!_world.FindPassenger())
            {
                return;
            }

            Stage = RideStage.ToPassenger;
            _world.ShowTheWay(RideStage.ToPassenger);
            _world.Tell(RideNews.SomeoneWaits, 0, 0);
        }

        void Approach(in RideSight sight)
        {
            if (!sight.PassengerWaits)
            {
                _world.Forget();
                Stage = RideStage.Looking;
                _world.ShowTheWay(RideStage.Off);
                return;
            }

            bool stoppedBesideHim = sight.SpeedKmh < StandingKmh && sight.ToPassenger < StopWithin;
            if (!stoppedBesideHim)
            {
                return;
            }

            Stage = RideStage.Boarding;
            _waitsFor = WaitsAtTheDoorFor;
            _world.CallToTheDoor();
        }

        void Board(in RideSight sight, float dt)
        {
            if (!sight.PassengerThere)
            {
                _world.Forget();
                Stage = RideStage.Looking;
                return;
            }

            // Drove off without him: he waits where he is, and can still be picked up.
            if (sight.SpeedKmh > DroveOffKmh || sight.ToPassenger > LeftBehindAt)
            {
                _world.WaitWhereHeIs();
                Stage = RideStage.ToPassenger;
                return;
            }

            _waitsFor -= dt;
            if (sight.PassengerToDoor > AtTheDoor && _waitsFor > 0f)
            {
                _world.CallToTheDoor();
                return;
            }

            if (!_world.FindDestination(out float metres, out bool byJeep))
            {
                Stop(RideNews.ChangedHisMind, true);
                return;
            }

            Fare = Fares.ForARide(metres, byJeep);
            Bumps = 0;
            _world.Seat();
            Stage = RideStage.Carrying;
            _world.ShowTheWay(RideStage.Carrying);
            _world.Tell(RideNews.WhereTo, Fare, 0);
        }

        void Carry(in RideSight sight)
        {
            bool stoppedThere = sight.SpeedKmh < StandingKmh && sight.ToDestination < StopWithinThere;
            if (stoppedThere)
            {
                Arrive();
                return;
            }

            if (!sight.WayIsShown && sight.ToDestination > ShowsTheWayAgainBeyond)
            {
                _world.ShowTheWay(RideStage.Carrying);
            }
        }

        void Arrive()
        {
            int paid = Fares.PaidForARide(Fare, Bumps);
            _world.Pay(paid);
            _world.SetDown();
            Stage = RideStage.Looking;
            _looksAgainIn = LooksAgainAfterARide;
            _world.ShowTheWay(RideStage.Off);
            _world.Tell(RideNews.Earned, paid, Bumps);
        }

        void Stop(RideNews why, bool tell)
        {
            if (Stage == RideStage.Carrying)
            {
                _world.SetDown();
            }
            else
            {
                _world.LetGo();
            }

            Stage = RideStage.Off;
            _world.ShowTheWay(RideStage.Off);
            if (tell)
            {
                _world.Tell(why, 0, 0);
            }
        }
    }
}
