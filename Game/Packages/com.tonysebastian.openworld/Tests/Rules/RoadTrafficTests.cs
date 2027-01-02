using NUnit.Framework;
using OpenWorld.Rules.Vehicles;

namespace OpenWorld.Tests
{
    /// <summary>The other vehicles on the roads (Rules/Vehicles/RoadTraffic).</summary>
    public sealed class RoadTrafficTests
    {
        [Test]
        public void ByDayTheSuperFastRunsAndByNightTheMinnal()
        {
            foreach (float hour in new[] { 6.5f, 9f, 12f, 18f })
            {
                Assert.IsFalse(RoadTraffic.MinnalRuns(hour), $"{hour}");
            }

            foreach (float hour in new[] { 19f, 23f, 0f, 5f })
            {
                Assert.IsTrue(RoadTraffic.MinnalRuns(hour), $"{hour}");
            }

            Assert.IsTrue(RoadTraffic.BusIsNext(false, 3, 12f), "by day the fourth on the road");
            Assert.IsFalse(RoadTraffic.BusIsNext(false, 0, 12f));
            Assert.IsTrue(RoadTraffic.BusIsNext(false, 0, 23f), "at night, when hardly anything drives, the first");
            Assert.IsFalse(RoadTraffic.BusIsNext(true, 6, 12f), "one is enough");
            Assert.IsFalse(RoadTraffic.BusMayGo(200f, true), "never before his eyes");
        }

        [Test]
        public void FewerDriveLateAndOnTheLowestGraphicsButNeverNone()
        {
            Assert.AreEqual(7, RoadTraffic.Wanted(7, 3, false, 0f), "by day");
            Assert.AreEqual(3, RoadTraffic.Wanted(7, 3, true, 0f), "on the lowest graphics");
            Assert.AreEqual(2, RoadTraffic.Wanted(7, 3, false, 1f), "late in the evening");
            Assert.AreEqual(1, RoadTraffic.Wanted(1, 1, true, 1f), "never none");
        }

        [Test]
        public void OneLeftBehindIsSentAgainWhoeverSeesIt()
        {
            Assert.IsTrue(RoadTraffic.SentAgain(300f, true, 0f, false, 1f));
            Assert.IsFalse(RoadTraffic.SentAgain(280f, true, 0f, false, 1f));
        }

        [Test]
        public void OneThatIsStuckVanishesOnlyWhereNobodySeesItAndNotBesideHim()
        {
            Assert.IsTrue(RoadTraffic.SentAgain(100f, false, 10f, false, 1f), "stuck");
            Assert.IsTrue(RoadTraffic.SentAgain(100f, false, 0f, true, 1f), "lost");
            Assert.IsTrue(RoadTraffic.SentAgain(100f, false, 0f, false, 0.1f), "on its side");
            Assert.IsFalse(RoadTraffic.SentAgain(100f, false, 3f, false, 1f), "only waiting");
            Assert.IsFalse(RoadTraffic.SentAgain(100f, true, 60f, true, 0f), "he sees it");
            Assert.IsFalse(RoadTraffic.SentAgain(30f, false, 60f, true, 0f), "it is beside him");
        }

        [Test]
        public void ItIsPutWhereTheRoadIsWideEnoughNeitherNearNorFar()
        {
            Assert.IsTrue(RoadTraffic.FitsThere(120f, 3.2f, 2.8f));
            Assert.IsFalse(RoadTraffic.FitsThere(60f, 3.2f, 2.8f), "too near");
            Assert.IsFalse(RoadTraffic.FitsThere(240f, 3.2f, 2.8f), "too far");
            Assert.IsFalse(RoadTraffic.FitsThere(120f, 2.4f, 2.8f), "a bus on a lane");
            Assert.IsTrue(RoadTraffic.WouldBeNoticed(100f));
            Assert.IsFalse(RoadTraffic.WouldBeNoticed(180f));
        }
    }
}
