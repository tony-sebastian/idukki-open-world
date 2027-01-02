using System;
using NUnit.Framework;
using OpenWorld.Rules.Vehicles;

namespace OpenWorld.Tests
{
    /// <summary>How the other drivers drive (Rules/Vehicles/AtTheWheel, Patience, BusStops).</summary>
    public sealed class DrivingRulesTests
    {
        const float Dt = 0.02f;

        [Test]
        public void HeSteersTowardsTheSpotAndNeverPastTheLock()
        {
            Assert.AreEqual(0f, AtTheWheel.Steer(0f, 8f, 2.4f, 35f));
            Assert.Greater(AtTheWheel.Steer(20f, 8f, 2.4f, 35f), 0f);
            Assert.AreEqual(-1f, AtTheWheel.Steer(-90f, 2f, 2.4f, 30f));
            Assert.Greater(AtTheWheel.Reach(14f), AtTheWheel.Reach(4f));
        }

        [Test]
        public void ASharperAndNearerBendSlowsHimMore()
        {
            Assert.AreEqual(float.MaxValue, AtTheWheel.ForABend(0.5f, 6f, 10f), "as good as straight");
            Assert.Less(AtTheWheel.ForABend(60f, 6f, 0f), AtTheWheel.ForABend(20f, 6f, 0f));
            Assert.Less(AtTheWheel.ForABend(60f, 6f, 0f), AtTheWheel.ForABend(60f, 6f, 40f));
            Assert.Less(AtTheWheel.WhileTurning(60f), 3f);
        }

        [Test]
        public void HeKeepsLeftSwingsOutIntoASharpLeftTurnAndHugsTheEdgeWhenSomebodyComes()
        {
            float straight = AtTheWheel.LeftOfTheMiddle(3f, 0.8f, 0f, 0f, 0f);
            float swings = AtTheWheel.LeftOfTheMiddle(3f, 0.8f, 90f, 0f, 0f);
            float meets = AtTheWheel.LeftOfTheMiddle(3f, 0.8f, 90f, 0f, 1f);
            Assert.Greater(straight, 0f);
            Assert.Less(swings, 0f);
            Assert.Greater(meets, straight, "at the edge, turning or not");
            Assert.Less(meets + 0.8f, 3f, "and on the tarmac");
            Assert.AreEqual(-straight, AtTheWheel.LeftOfTheMiddle(3f, 0.8f, 0f, 1f, 0f), 1e-5f, "round something that stands there");
        }

        [Test]
        public void WhatStandsInHisLaneIsDrivenRound()
        {
            var he = new Patience();
            for (float t = 0f; t < 6f; t += Dt)
            {
                he.Step(Dt, 1f, false, 0f, 0f, 5f);
            }

            Assert.IsTrue(he.Passes);
            Assert.AreEqual(1f, he.Over, 1e-3f);
            Assert.AreEqual(0f, he.Edge);
        }

        [Test]
        public void SomebodyWhoComesTowardsHimIsMetOnTheLeftNeverPassedOnTheRight()
        {
            var he = new Patience();
            for (float t = 0f; t < 6f; t += Dt)
            {
                he.Step(Dt, 1f, true, 0f, 0f, 5f);
                Assert.IsFalse(he.Passes);
            }

            Assert.AreEqual(1f, he.Edge, 1e-3f);
            Assert.AreEqual(0f, he.Over);
            for (float t = 0f; t < 5f; t += Dt)
            {
                he.Step(Dt, 99f, false, 6f, 0f, 8f);
            }

            Assert.AreEqual(0f, he.Edge, "back into his lane when the other is gone");
        }

        [Test]
        public void WedgedHeBacksOffAndWhoWaitsAtAStopIsNotStuck()
        {
            var he = new Patience();
            bool backed = false;
            for (float t = 0f; t < 6f; t += Dt)
            {
                he.Step(Dt, 99f, false, 0f, 0f, 5f);
                backed |= he.Backs;
            }

            Assert.IsTrue(backed);
            he.Waits();
            Assert.AreEqual(0f, he.StuckFor);
        }

        // P-0099: forward against the thing, back, forward again, for a minute and a half, and never given up.
        [Test]
        public void BackingOffAndTryingAgainAtTheSamePlaceIsNotGettingOn()
        {
            var he = new Patience();
            float at = 0f;
            for (float t = 0f; t < 60f; t += Dt)
            {
                float speed = he.Backs ? -2f : (at < 0f ? 2f : 0f);
                at += speed * Dt;
                he.Step(Dt, Math.Max(0.5f, -at), false, speed, 0f, 5f);
            }

            Assert.Less(he.StuckFor, 12f, "this alone never tells");
            Assert.Greater(he.NowhereFor, 50f);
            for (float t = 0f; t < 4f; t += Dt)
            {
                he.Step(Dt, 99f, false, 6f, 0f, 8f);
            }

            Assert.Less(he.NowhereFor, 2f, "the way is free: he gets on");
        }

        [Test]
        public void ABusStopsAtTheSheltersOfItsRoad()
        {
            Assert.IsTrue(BusStops.Serves(30f, 5f, 1f));
            Assert.IsFalse(BusStops.Serves(30f, 40f, 1f), "another road's");
            Assert.IsFalse(BusStops.Serves(30f, 5f, 20f), "the road above");
            Assert.IsTrue(BusStops.IsThere(1f, 2f));
            Assert.Less(BusStops.Speed(5f), BusStops.Speed(40f));
        }
    }
}
