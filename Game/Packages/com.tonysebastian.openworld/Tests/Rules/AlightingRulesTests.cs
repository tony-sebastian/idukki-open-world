using System.Numerics;
using NUnit.Framework;
using OpenWorld.Rules.Vehicles;
using OpenWorld.Rules.Water;

namespace OpenWorld.Tests
{
    public sealed class AlightingRulesTests
    {
        [Test]
        public void OnLandHeGetsOutOfAVehicleThatStands()
        {
            Assert.IsTrue(Alighting.Steps(0f, 0f));
            Assert.IsTrue(Alighting.Steps(Alighting.StandsBelowKmh - 0.1f, 0f));
            Assert.IsFalse(Alighting.Steps(Alighting.StandsBelowKmh, 0f), "out of one that rolls he leaps");
            Assert.IsFalse(Alighting.Steps(40f, 0.3f), "a ford he can wade is land to him");
        }

        [Test]
        public void OffOneThatGoesHeLeapsOnlyWhenItIsMeantAndInTheAirAtOnce()
        {
            // The owner, 2027-01-02: "while it is flying into the river, during flying, can I jump out?"
            Assert.IsFalse(Alighting.AtOnce(40f, 0f, true), "along the road a press by mistake throws nobody off");
            Assert.IsTrue(Alighting.AtOnce(40f, 0f, false), "in the air there is no time to hold a key");
            Assert.IsTrue(Alighting.AtOnce(0f, 0f, true));

            var asks = new AskingOut();
            Assert.IsTrue(asks.Step(true, true, true, 0.02f));
            Assert.IsFalse(asks.Step(false, true, true, 0.02f), "once for each press");
            Assert.IsFalse(asks.Step(true, true, false, 0.02f));
            Assert.IsFalse(asks.Step(false, false, false, 0.5f), "let go too early");
            Assert.IsFalse(asks.Step(true, true, false, 0.02f));
            Assert.IsTrue(asks.Step(false, true, false, AskingOut.HeldFor), "held");
            Assert.IsFalse(asks.Step(true, true, false, 0.02f));
            Assert.IsTrue(asks.Step(false, true, true, 0.02f), "held while it comes to stand: he steps out");
        }

        [Test]
        public void HeTakesItsSpeedWithHimAndGoesClearOfIt()
        {
            Vector3 speed = Alighting.Leap(new Vector3(0f, -3f, 15f), Vector3.UnitX);
            Assert.AreEqual(15f, speed.Z);
            Assert.Greater(speed.X, 1.5f);
            Assert.Greater(speed.Y, -3f);
        }

        [Test]
        public void OverTheRiverIsNotInItAndInItHeIsAsDeepAsItLies()
        {
            Assert.IsFalse(Alighting.IsIn(3f), "it still flies");
            Assert.IsTrue(Alighting.IsIn(0.2f));
            Assert.IsTrue(Alighting.IsIn(-5f));
            Assert.AreEqual(4f, Alighting.AfloatAt(10f, 4f, 3.5f), 0.001f, "beside it, far down");
            Assert.AreEqual(3.55f, Alighting.AfloatAt(10f, 3f, 3.5f), 0.001f, "never in the bed");
            Assert.Less(Alighting.AfloatAt(10f, 9.9f, 2f), 10f - Wading.SwimDepth, "afloat, he swims at once");
        }

        [Test]
        public void SittingInItHisHeadGoesUnderWhenHisSeatIsDeepEnough()
        {
            Assert.IsFalse(Alighting.HeadIsUnder(0.5f));
            Assert.IsTrue(Alighting.HeadIsUnder(1f));
            Assert.IsFalse(Alighting.HeadIsUnder(-1000f), "no water here");
        }

        [Test]
        public void InWaterHeCanSwimInHeGetsOutWhateverTheVehicleDoes()
        {
            // The owner's find of 2026-12-30: carried by the river at speed, he sat locked in until the vehicle lay on the bed.
            Assert.IsTrue(Alighting.Steps(12f, Wading.SwimDepth + 0.5f));
            Assert.IsTrue(Alighting.Steps(60f, 9f));
        }

        [Test]
        public void BesideItHeStepsOntoGroundThatIsNear()
        {
            Assert.AreEqual(WayOut.OnFoot, Alighting.At(true, 0.6f, true, 0f));
            Assert.AreEqual(WayOut.None, Alighting.At(false, 0f, true, 0f), "nothing to stand on");
            Assert.AreEqual(
                WayOut.None,
                Alighting.At(true, Alighting.StepDownAtMost + 0.2f, true, 0f),
                "a drop beside the road is no way out"
            );
            Assert.AreEqual(
                WayOut.OnFoot,
                Alighting.At(true, 2.4f, false, 0f),
                "out of one that lies on its side he climbs down as far as he must"
            );
            Assert.AreEqual(WayOut.OnFoot, Alighting.At(true, 0.5f, true, 0.4f), "shallow water is ground with wet feet");
        }

        [Test]
        public void BesideItInDeepWaterHeSwims()
        {
            Assert.AreEqual(WayOut.Swimming, Alighting.At(false, 0f, true, 6f), "no ground within reach, and none needed");
            Assert.AreEqual(
                WayOut.Swimming,
                Alighting.At(true, 3.0f, true, Wading.SwimDepth + 0.2f),
                "the bed far below does not hold him in"
            );
        }
    }
}
