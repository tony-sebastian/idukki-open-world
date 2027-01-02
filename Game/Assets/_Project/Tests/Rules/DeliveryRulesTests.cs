using System.Collections.Generic;
using Idukki.Rules.Work;
using NUnit.Framework;

namespace Idukki.Tests
{
    /// <summary>The course of a delivery (Idukki.Rules.Work.Delivery), tried without the engine, in a world that only keeps count.</summary>
    public sealed class DeliveryRulesTests
    {
        const float Dt = 0.1f;

        [Test]
        public void TheKeyTakesALoadOnlyBeforeATraderWhoHasSomewhereToSendIt()
        {
            var world = new World();
            var delivery = new Delivery(world);
            Assert.IsFalse(delivery.WorkKey(false), "away from a trader the key is not for this work");
            Assert.AreEqual(DeliveryStage.None, delivery.Stage);

            Assert.IsTrue(delivery.WorkKey(true));
            Assert.AreEqual(DeliveryStage.Loading, delivery.Stage);
            Assert.AreEqual(350, delivery.Pay, "ten kilometres by jeep");
            CollectionAssert.Contains(world.Told, DeliveryNews.Loading);

            var nowhere = new World { SomewhereToSendIt = false };
            Assert.IsFalse(new Delivery(nowhere).WorkKey(true), "a trader with nowhere to send it gives nothing");
        }

        [Test]
        public void LoadingTakesFiveSecondsASackASecondAndThenTheWayIsShown()
        {
            var world = new World();
            Delivery delivery = Loading(world);
            Pass(delivery, Standing(5000f), 4.8f);
            Assert.AreEqual(DeliveryStage.Loading, delivery.Stage);
            Assert.IsFalse(world.OnBoard);

            Pass(delivery, Standing(5000f), 0.4f);
            Assert.AreEqual(DeliveryStage.Carrying, delivery.Stage);
            Assert.IsTrue(world.OnBoard);
            Assert.That(world.Sacks, Is.InRange(5, 6), "a sack a second");
            Assert.AreEqual(1, world.WayShown);
            CollectionAssert.Contains(world.Told, DeliveryNews.WhereTo);
        }

        [Test]
        public void DrivingOffWhileLoadingLeavesTheLoadBehind()
        {
            var world = new World();
            Delivery delivery = Loading(world);
            DeliverySight off = Standing(5000f);
            off.SpeedKmh = 12f;
            delivery.Step(off, Dt);
            Assert.AreEqual(DeliveryStage.None, delivery.Stage);
            Assert.AreEqual(0, world.Paid);
            CollectionAssert.Contains(world.Told, DeliveryNews.DroveOffWithoutIt);
        }

        [Test]
        public void ALoadBroughtThereWholeIsPaidInFull()
        {
            var world = new World();
            Delivery delivery = Carrying(world);
            DeliverySight passing = Standing(10f);
            passing.SpeedKmh = 25f;
            delivery.Step(passing, Dt);
            Assert.AreEqual(DeliveryStage.Carrying, delivery.Stage, "driving past is not delivering");

            delivery.Step(Standing(10f), Dt);
            Assert.AreEqual(DeliveryStage.None, delivery.Stage);
            Assert.AreEqual(350, world.Paid);
            Assert.IsFalse(world.OnBoard, "the sacks are off");
            CollectionAssert.Contains(world.Told, DeliveryNews.DeliveredWhole);
        }

        [Test]
        public void KnocksSpoilSomeOfItButNeverAllOfIt()
        {
            var world = new World();
            Delivery delivery = Carrying(world);
            delivery.Struck(3f);
            Assert.AreEqual(1f, delivery.Whole, "an ordinary bump spoils nothing");
            delivery.Struck(10f);
            Assert.AreEqual(0.8f, delivery.Whole, 0.001f, "a crash spoils a fifth");
            delivery.Step(Standing(10f), Dt);
            Assert.AreEqual(280, world.Paid);
            CollectionAssert.Contains(world.Told, DeliveryNews.DeliveredSpoilt);

            var wreck = new World();
            Delivery rough = Carrying(wreck);
            for (int i = 0; i < 20; i++)
            {
                rough.Struck(12f);
            }

            Assert.AreEqual(Delivery.LeastLeftWhole, rough.Whole, 0.001f);
        }

        [Test]
        public void TheKeyGivesTheLoadBackAndALostVehicleLosesIt()
        {
            var world = new World();
            Delivery delivery = Carrying(world);
            Assert.IsTrue(delivery.WorkKey(false));
            Assert.AreEqual(DeliveryStage.None, delivery.Stage);
            Assert.AreEqual(0, world.Paid);
            CollectionAssert.Contains(world.Told, DeliveryNews.GivenBack);

            var other = new World();
            Delivery lost = Carrying(other);
            DeliverySight gone = Standing(3000f);
            gone.VehicleLost = true;
            lost.Step(gone, Dt);
            Assert.AreEqual(DeliveryStage.None, lost.Stage);
            Assert.IsFalse(other.OnBoard);
            CollectionAssert.Contains(other.Told, DeliveryNews.Lost);
        }

        [Test]
        public void FarFromThePlaceTheWayIsShownAgainIfItWasLost()
        {
            var world = new World();
            Delivery delivery = Carrying(world);
            DeliverySight far = Standing(900f);
            far.SpeedKmh = 30f;
            far.WayIsShown = false;
            delivery.Step(far, Dt);
            Assert.AreEqual(2, world.WayShown);
        }

        static Delivery Loading(World world)
        {
            var delivery = new Delivery(world);
            delivery.WorkKey(true);
            return delivery;
        }

        static Delivery Carrying(World world)
        {
            Delivery delivery = Loading(world);
            Pass(delivery, Standing(5000f), 5.2f);
            Assert.AreEqual(DeliveryStage.Carrying, delivery.Stage);
            return delivery;
        }

        static DeliverySight Standing(float toDestination)
        {
            return new DeliverySight { ToDestination = toDestination, WayIsShown = true };
        }

        static void Pass(Delivery delivery, DeliverySight sight, float seconds)
        {
            for (float time = 0f; time < seconds; time += Dt)
            {
                delivery.Step(sight, Dt);
            }
        }

        /// <summary>A world that does nothing but remember what it was asked.</summary>
        sealed class World : IDeliveryWorld
        {
            public bool SomewhereToSendIt { get; set; } = true;
            public bool OnBoard { get; set; }
            public int Sacks { get; set; }
            public int Paid { get; set; }
            public int WayShown { get; set; }
            public List<DeliveryNews> Told { get; } = new List<DeliveryNews>();

            public bool FindDestination(out float metresByRoad, out bool byAuto)
            {
                metresByRoad = 10000f;
                byAuto = false;
                return SomewhereToSendIt;
            }

            public void ASackGoesOn()
            {
                Sacks++;
            }

            public void PutOn()
            {
                OnBoard = true;
            }

            public void TakeOff()
            {
                OnBoard = false;
            }

            public void Pay(int rupees)
            {
                Paid += rupees;
            }

            public void ShowTheWay()
            {
                WayShown++;
            }

            public void Tell(DeliveryNews news, int rupees)
            {
                Told.Add(news);
            }
        }
    }
}
