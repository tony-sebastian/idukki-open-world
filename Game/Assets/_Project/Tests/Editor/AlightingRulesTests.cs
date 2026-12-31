using Idukki.Rules.Vehicles;
using Idukki.Rules.Water;
using NUnit.Framework;

namespace Idukki.Tests
{
    public sealed class AlightingRulesTests
    {
        [Test]
        public void OnLandHeGetsOutOfAVehicleThatStands()
        {
            Assert.IsTrue(Alighting.Can(0f, 0f));
            Assert.IsTrue(Alighting.Can(Alighting.StandsBelowKmh - 0.1f, 0f));
            Assert.IsFalse(Alighting.Can(Alighting.StandsBelowKmh, 0f), "not out of one that rolls");
            Assert.IsFalse(Alighting.Can(40f, 0.3f), "a ford he can wade is land to him");
        }

        [Test]
        public void InWaterHeCanSwimInHeGetsOutWhateverTheVehicleDoes()
        {
            // The owner's find of 2026-12-30: carried by the river at speed, he sat locked in until the vehicle lay on the bed.
            Assert.IsTrue(Alighting.Can(12f, Wading.SwimDepth + 0.5f));
            Assert.IsTrue(Alighting.Can(60f, 9f));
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
