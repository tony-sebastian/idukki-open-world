using System.Collections.Generic;
using NUnit.Framework;
using OpenWorld.Rules.Water;

namespace OpenWorld.Tests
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

        // A stream down a slope, a point every two metres, flatter from 40 to 70 metres.
        static (List<float> along, List<float> height, List<bool> free) Hillside(float length)
        {
            var along = new List<float>();
            var height = new List<float>();
            var free = new List<bool>();
            float h = 100f;
            for (float m = 0f; m <= length; m += 2f)
            {
                along.Add(m);
                height.Add(h);
                free.Add(true);
                h -= m is > 40f and < 70f ? 0.02f : 0.15f;
            }

            return (along, height, free);
        }

        [Test]
        public void NearItsSourceAStreamHasAPoolToSwimAndDiveIn()
        {
            (List<float> along, List<float> height, List<bool> free) = Hillside(700f);
            List<int> pools = StreamPools.Choose(along, height, free);
            Assert.That(along[pools[0]], Is.InRange(40f, 70f), "where it is flattest");
            Assert.That(pools.Count, Is.InRange(3, 5), "and more on the way down");
            Assert.Greater(RiverSize.StreamDepth(StreamPools.Half, 0f), Wading.SwimDepth + 0.8f, "whatever the place");
            Assert.AreEqual(1f, StreamPools.Share(0f));
            Assert.AreEqual(0f, StreamPools.Share(StreamPools.Reach));
        }

        [Test]
        public void APoolLiesLevelAndNoWaterRunsUphill()
        {
            (List<float> along, List<float> height, List<bool> free) = Hillside(700f);
            var before = new List<float>(height);
            List<int> pools = StreamPools.Choose(along, height, free);
            foreach (int pool in pools)
            {
                StreamPools.Level(along, height, pool);
                Assert.AreEqual(height[pool - 2], height[pool + 2], 1e-4f, "level in its middle");
            }

            for (int i = 1; i < height.Count; i++)
            {
                Assert.LessOrEqual(height[i], height[i - 1] + 1e-4f, $"at {along[i]} m");
                Assert.LessOrEqual(height[i], before[i] + 1e-4f, "dug in, never heaped up");
            }
        }

        [Test]
        public void NoPoolIsDugUnderARoadOrIntoASteepSlope()
        {
            (List<float> along, List<float> height, List<bool> free) = Hillside(120f);
            for (int i = 0; i < free.Count; i++)
            {
                free[i] = along[i] is < 40f or > 70f;
            }

            foreach (int pool in StreamPools.Choose(along, height, free))
            {
                Assert.That(along[pool], Is.Not.InRange(40f - StreamPools.Reach, 70f + StreamPools.Reach));
            }

            for (int i = 0; i < height.Count; i++)
            {
                height[i] = 100f - along[i] * 0.4f;
                free[i] = true;
            }

            Assert.IsEmpty(StreamPools.Choose(along, height, free), "it tumbles down there");
        }

        [Test]
        public void GoingToDeepWaterAJumpIsADiveAndSoIsTheKeyForDiving()
        {
            float[] bank = { 0f, 0.2f, 0.6f, 1.1f, 1.6f, 2f, 2.5f, 3f, 3f, 3f, 3f, 3f };
            float? leap = HeadFirst.Leap(true, true, 0f, bank, 0.3f);
            Assert.IsNotNull(leap, "a metre from the water, standing or running (the owner, 2027-01-02)");
            float lands =
                leap.Value * (HeadFirst.LeapUp + (float)System.Math.Sqrt(HeadFirst.LeapUp * HeadFirst.LeapUp + 2 * 9.81 * 0.3)) / 9.81f;
            Assert.That(lands, Is.InRange(2.5f, 3.3f), "and comes down where it is deep");
            Assert.IsNotNull(HeadFirst.Leap(true, true, 0.3f, bank, 0f), "with his feet in it already");
            Assert.IsNull(HeadFirst.Leap(true, true, 0f, new[] { 0f, 0f, 0f, 0f, 2f, 2f, 2f, 2f }, 0f), "further off he only jumps");
            Assert.IsNotNull(HeadFirst.Leap(true, true, 0f, new[] { 2f, 2f, 2f, 2f }, 12f), "off a bridge");
            Assert.IsNull(HeadFirst.Leap(false, true, 0f, bank, 0f), "he did not ask for it");
            Assert.IsNull(
                HeadFirst.Leap(true, true, 0f, new[] { 0.5f, 1f, 1.2f, 1.2f, 1.2f, 1.2f }, 0f),
                "nobody goes head first into the shallows"
            );
            Assert.IsNull(HeadFirst.Leap(true, true, 1.1f, bank, 0f), "he stands in it to the chest");
            Assert.IsNull(HeadFirst.Leap(true, false, 0f, bank, 0f), "a bridge's railing is before him: he climbs over it");
        }
    }
}
