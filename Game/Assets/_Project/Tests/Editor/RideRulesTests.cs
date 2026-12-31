using System.Collections.Generic;
using Idukki.Rules.Work;
using NUnit.Framework;

namespace Idukki.Tests
{
    /// <summary>The course of a ride with a passenger (Idukki.Rules.Work.Ride), tried without the engine, in a world that only keeps count.</summary>
    public sealed class RideRulesTests
    {
        const float Dt = 0.1f;

        [Test]
        public void HeLooksForAPassengerAtOnceAndThenEveryTwoSeconds()
        {
            var world = new World { SomebodyWaits = false };
            var ride = new Ride(world);
            ride.Start();
            Assert.AreEqual(RideNews.Looking, world.Told[0]);

            ride.Step(AtTheWheel(), Dt);
            Assert.AreEqual(1, world.Looked, "at once");
            Pass(ride, AtTheWheel(), 1.8f);
            Assert.AreEqual(1, world.Looked, "not again within two seconds");
            Pass(ride, AtTheWheel(), 0.4f);
            Assert.AreEqual(2, world.Looked);
            Assert.AreEqual(RideStage.Looking, ride.Stage);
        }

        [Test]
        public void SomebodyWaitsAndTheWayToHimIsShown()
        {
            var world = new World();
            Ride ride = Looking(world);
            Assert.AreEqual(RideStage.ToPassenger, ride.Stage);
            Assert.AreEqual(RideStage.ToPassenger, world.WayShownTo);
            CollectionAssert.Contains(world.Told, RideNews.SomeoneWaits);
        }

        [Test]
        public void StoppedBesideHimHeWalksToTheDoorGetsInAndSaysWhereTo()
        {
            var world = new World { MetresToGo = 3500f };
            Ride ride = Looking(world);

            RideSight driving = Beside(4f, 3f);
            driving.SpeedKmh = 20f;
            ride.Step(driving, Dt);
            Assert.AreEqual(RideStage.ToPassenger, ride.Stage, "he does not get in while the vehicle moves");

            ride.Step(Beside(4f, 3f), Dt);
            Assert.AreEqual(RideStage.Boarding, ride.Stage);
            Assert.AreEqual(1, world.CalledToTheDoor);

            ride.Step(Beside(4f, 3f), Dt);
            Assert.AreEqual(RideStage.Boarding, ride.Stage, "he is still on his way to the door");

            ride.Step(Beside(2f, 0.5f), Dt);
            Assert.AreEqual(RideStage.Carrying, ride.Stage);
            Assert.IsTrue(world.Seated);
            Assert.AreEqual(60, ride.Fare, "three and a half kilometres by auto");
            Assert.AreEqual(RideStage.Carrying, world.WayShownTo);
            CollectionAssert.Contains(world.Told, RideNews.WhereTo);
        }

        [Test]
        public void AfterNineSecondsAtTheDoorHeIsTakenAsHeIs()
        {
            var world = new World();
            Ride ride = Looking(world);
            ride.Step(Beside(4f, 3f), Dt);
            Pass(ride, Beside(4f, 3f), 8.5f);
            Assert.AreEqual(RideStage.Boarding, ride.Stage);
            Pass(ride, Beside(4f, 3f), 1f);
            Assert.AreEqual(RideStage.Carrying, ride.Stage, "he does not stand outside for ever");
        }

        [Test]
        public void DrivingOffWhileHeGetsInLeavesHimWaitingToBePickedUp()
        {
            var world = new World();
            Ride ride = Looking(world);
            ride.Step(Beside(4f, 3f), Dt);
            RideSight off = Beside(6f, 5f);
            off.SpeedKmh = 15f;
            ride.Step(off, Dt);
            Assert.AreEqual(RideStage.ToPassenger, ride.Stage);
            Assert.AreEqual(1, world.ToldToWait);
            Assert.IsFalse(world.Forgotten, "he is still the passenger");
        }

        [Test]
        public void APassengerWhoNoLongerWaitsIsForgottenAndHeLooksAgain()
        {
            var world = new World();
            Ride ride = Looking(world);
            RideSight gone = Beside(100f, 100f);
            gone.PassengerWaits = false;
            ride.Step(gone, Dt);
            Assert.AreEqual(RideStage.Looking, ride.Stage);
            Assert.IsTrue(world.Forgotten);
            Assert.AreEqual(RideStage.Off, world.WayShownTo, "the map is cleared");
        }

        [Test]
        public void StoppedAtThePlaceThePassengerPaysWithATipAndGetsDown()
        {
            var world = new World { MetresToGo = 3500f };
            Ride ride = Carrying(world);

            RideSight passing = There(20f);
            passing.SpeedKmh = 30f;
            ride.Step(passing, Dt);
            Assert.AreEqual(RideStage.Carrying, ride.Stage, "driving past is not arriving");

            ride.Step(There(20f), Dt);
            Assert.AreEqual(RideStage.Looking, ride.Stage);
            Assert.AreEqual(66, world.Paid, "the fare and a tenth for a smooth ride");
            Assert.IsTrue(world.SetDownNow);
            CollectionAssert.Contains(world.Told, RideNews.Earned);

            int looked = world.Looked;
            Pass(ride, AtTheWheel(), 5.5f);
            Assert.AreEqual(looked, world.Looked, "he takes a breath before the next");
            Pass(ride, AtTheWheel(), 1f);
            Assert.AreEqual(looked + 1, world.Looked);
        }

        [Test]
        public void BumpsOnTheWayCostTheTipAndSomeOfTheFare()
        {
            var world = new World { MetresToGo = 3500f };
            Ride ride = Carrying(world);
            ride.Struck(1f);
            Assert.AreEqual(0, ride.Bumps, "a small knock is nothing");
            ride.Struck(4f);
            ride.Struck(6f);
            Assert.AreEqual(2, ride.Bumps);
            ride.Step(There(10f), Dt);
            Assert.AreEqual(48, world.Paid, "two tenths off the fare");

            ride.Struck(9f);
            Assert.AreEqual(2, ride.Bumps, "with nobody aboard a knock is not a bump");
        }

        [Test]
        public void TheWorkKeyEndsTheWorkAndAPassengerAboardGetsDownWithoutPaying()
        {
            var quiet = new World { SomebodyWaits = false };
            var looking = new Ride(quiet);
            looking.WorkKey();
            Assert.AreEqual(RideStage.Looking, looking.Stage, "the key begins the work");
            looking.WorkKey();
            Assert.AreEqual(RideStage.Off, looking.Stage);
            CollectionAssert.Contains(quiet.Told, RideNews.NoMore);

            var world = new World();
            Ride ride = Carrying(world);
            ride.WorkKey();
            Assert.AreEqual(RideStage.Off, ride.Stage);
            Assert.IsTrue(world.SetDownNow);
            Assert.AreEqual(0, world.Paid);
            CollectionAssert.Contains(world.Told, RideNews.GetsDownUnpaid);
        }

        [Test]
        public void GettingOutEndsTheWorkExceptWhileThePassengerGetsIn()
        {
            var quiet = new World { SomebodyWaits = false };
            var looking = new Ride(quiet);
            looking.Start();
            looking.Step(OnFoot(), Dt);
            Assert.AreEqual(RideStage.Off, looking.Stage);
            Assert.AreEqual(1, quiet.Told.Count, "he is told nothing more: he knows he got out");

            var world = new World();
            Ride boarding = Looking(world);
            boarding.Step(Beside(4f, 3f), Dt);
            RideSight outside = Beside(4f, 3f);
            outside.AtTheWheel = false;
            boarding.Step(outside, Dt);
            Assert.AreEqual(RideStage.Boarding, boarding.Stage, "he may get out to let him in");

            var other = new World();
            Ride carrying = Carrying(other);
            carrying.Step(OnFoot(), Dt);
            Assert.AreEqual(RideStage.Off, carrying.Stage);
            Assert.IsTrue(other.SetDownNow);
            CollectionAssert.Contains(other.Told, RideNews.GetsDownUnpaid);
        }

        [Test]
        public void APassengerWithNowhereToGoWalksOffAndTheWorkEnds()
        {
            var world = new World { SomewhereToGo = false };
            Ride ride = Looking(world);
            ride.Step(Beside(4f, 0.5f), Dt);
            ride.Step(Beside(4f, 0.5f), Dt);
            Assert.AreEqual(RideStage.Off, ride.Stage);
            Assert.IsTrue(world.LetGoNow);
            CollectionAssert.Contains(world.Told, RideNews.ChangedHisMind);
        }

        [Test]
        public void FarFromThePlaceTheWayIsShownAgainIfItWasLost()
        {
            var world = new World();
            Ride ride = Carrying(world);
            world.WayShownTo = RideStage.Off;
            RideSight far = There(400f);
            far.SpeedKmh = 30f;
            far.WayIsShown = false;
            ride.Step(far, Dt);
            Assert.AreEqual(RideStage.Carrying, world.WayShownTo);
        }

        static Ride Looking(World world)
        {
            var ride = new Ride(world);
            ride.Start();
            ride.Step(AtTheWheel(), Dt);
            return ride;
        }

        static Ride Carrying(World world)
        {
            Ride ride = Looking(world);
            ride.Step(Beside(4f, 0.5f), Dt);
            ride.Step(Beside(4f, 0.5f), Dt);
            Assert.AreEqual(RideStage.Carrying, ride.Stage);
            return ride;
        }

        static RideSight AtTheWheel()
        {
            return new RideSight
            {
                AtTheWheel = true,
                VehicleThere = true,
                PassengerThere = true,
                PassengerWaits = true,
                ToPassenger = 200f,
                ToDestination = 2000f,
                WayIsShown = true,
            };
        }

        static RideSight OnFoot()
        {
            RideSight sight = AtTheWheel();
            sight.AtTheWheel = false;
            return sight;
        }

        static RideSight Beside(float toPassenger, float toDoor)
        {
            RideSight sight = AtTheWheel();
            sight.ToPassenger = toPassenger;
            sight.PassengerToDoor = toDoor;
            return sight;
        }

        static RideSight There(float toDestination)
        {
            RideSight sight = AtTheWheel();
            sight.ToDestination = toDestination;
            return sight;
        }

        static void Pass(Ride ride, RideSight sight, float seconds)
        {
            for (float time = 0f; time < seconds; time += Dt)
            {
                ride.Step(sight, Dt);
            }
        }

        /// <summary>A world that does nothing but remember what it was asked.</summary>
        sealed class World : IRideWorld
        {
            public bool SomebodyWaits { get; set; } = true;
            public bool SomewhereToGo { get; set; } = true;
            public float MetresToGo { get; set; } = 2000f;
            public int Looked { get; set; }
            public int CalledToTheDoor { get; set; }
            public int ToldToWait { get; set; }
            public int Paid { get; set; }
            public bool Seated { get; set; }
            public bool Forgotten { get; set; }
            public bool LetGoNow { get; set; }
            public bool SetDownNow { get; set; }
            public RideStage WayShownTo { get; set; }
            public List<RideNews> Told { get; } = new List<RideNews>();

            public bool FindPassenger()
            {
                Looked++;
                return SomebodyWaits;
            }

            public bool FindDestination(out float metresByRoad, out bool byJeep)
            {
                metresByRoad = MetresToGo;
                byJeep = false;
                return SomewhereToGo;
            }

            public void CallToTheDoor()
            {
                CalledToTheDoor++;
            }

            public void WaitWhereHeIs()
            {
                ToldToWait++;
            }

            public void Forget()
            {
                Forgotten = true;
            }

            public void LetGo()
            {
                LetGoNow = true;
            }

            public void Seat()
            {
                Seated = true;
            }

            public void SetDown()
            {
                SetDownNow = true;
            }

            public void Pay(int rupees)
            {
                Paid += rupees;
            }

            public void ShowTheWay(RideStage to)
            {
                WayShownTo = to;
            }

            public void Tell(RideNews news, int rupees, int bumps)
            {
                Told.Add(news);
            }
        }
    }
}
