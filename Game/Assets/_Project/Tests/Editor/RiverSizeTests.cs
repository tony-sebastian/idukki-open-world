using Idukki.Rules.Water;
using NUnit.Framework;

namespace Idukki.Tests
{
    /// <summary>The river is one to swim and dive in, and he does dive (the owner, 2026-12-31: "there is no way to swim in that").</summary>
    public sealed class RiverSizeTests
    {
        [Test]
        public void ARiverIsBroadAndDeeperThanAManEverywhere()
        {
            foreach (float km in new[] { 0f, 1f, 10f, 40f, 200f })
            {
                Assert.That(RiverSize.RiverHalf(km), Is.InRange(18f, 27f));
                Assert.GreaterOrEqual(RiverSize.RiverHalf(km + 5f), RiverSize.RiverHalf(km), "it grows on its way");
            }

            Assert.Greater(RiverSize.RiverDepth(0f), Wading.HeadUnder + 1.5f, "also in its shallows");
            Assert.Greater(RiverSize.RiverDepth(1f), 5f);
        }

        [Test]
        public void ABrookIsWadedAndAGrownStreamHasPoolsToSwimIn()
        {
            Assert.Less(RiverSize.StreamDepth(RiverSize.StreamHalf(0.2f), 1f), 1.2f);
            Assert.Greater(RiverSize.StreamDepth(RiverSize.StreamHalf(25f), 0.8f), Wading.SwimDepth + 1f);
        }

        [Test]
        public void GoingToDeepWaterAJumpIsADiveAndSoIsTheKeyForDiving()
        {
            Assert.IsTrue(HeadFirst.TakesOff(false, true, true, true, 0f, 3f), "he goes to the water and jumps");
            Assert.IsTrue(HeadFirst.TakesOff(true, false, false, true, 0.2f, 3f), "he stands on the bank and presses the key");
            Assert.IsFalse(HeadFirst.TakesOff(false, true, false, true, 0f, 3f), "a jump on the spot stays one");
            Assert.IsFalse(HeadFirst.TakesOff(true, true, true, true, 0f, 1.2f), "nobody goes head first into the shallows");
            Assert.IsFalse(HeadFirst.TakesOff(true, true, true, true, 1.1f, 3f), "he stands in it to the chest");
            Assert.IsFalse(HeadFirst.TakesOff(true, true, true, false, 0f, 3f), "a bridge's railing is before him: he climbs over it");
        }
    }
}
