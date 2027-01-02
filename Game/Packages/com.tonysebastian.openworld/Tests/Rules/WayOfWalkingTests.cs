using System.Linq;
using NUnit.Framework;
using OpenWorld.Rules.People;

namespace OpenWorld.Tests
{
    /// <summary>No two people walk alike (Rules/People/WayOfWalking).</summary>
    public sealed class WayOfWalkingTests
    {
        const float Walk = 1.39f;
        const float Run = 5.7f;

        static WayOfWalking[] Thousand(bool old) => Enumerable.Range(0, 1000).Select(i => WayOfWalking.Of(i, old)).ToArray();

        [Test]
        public void TheSamePersonWalksTheSameEveryTime()
        {
            Assert.AreEqual(WayOfWalking.Of(17, false), WayOfWalking.Of(17, false));
        }

        [Test]
        public void NeighboursByNumberDoNotWalkAlike()
        {
            WayOfWalking[] all = Thousand(false);
            int alike = Enumerable
                .Range(1, 999)
                .Count(i =>
                    System.Math.Abs(all[i].LeftArm - all[i - 1].LeftArm) < 0.05f && System.Math.Abs(all[i].Steps - all[i - 1].Steps) < 0.01f
                );
            Assert.Less(alike, 20);
        }

        [Test]
        public void TogetherTheyAreAsTheMeasuredOnes()
        {
            WayOfWalking[] all = Thousand(false);
            Assert.AreEqual(1f, all.Average(w => w.Steps), 0.02f);
            Assert.AreEqual(0.083f, Spread(all.Select(w => w.Steps).ToArray()), 0.01f, "steps a minute: 110, give or take 9");
            Assert.AreEqual(5.6f, Spread(all.Select(w => w.ToesOut).ToArray()), 0.6f);
            Assert.Greater(all.Average(w => w.LeftArm), all.Average(w => w.RightArm), "most swing the left arm more");
            Assert.That(all.Count(w => w.LeftArm > w.RightArm), Is.InRange(540, 720), "two in three, as in 'Arm swing asymmetry', 2018");
            Assert.IsTrue(all.All(w => w.LeftArm is > 0.2f and < 2f && w.RightArm is > 0.2f and < 2f), "nobody is a caricature");
        }

        [Test]
        public void TheOldAreBentAndSlower()
        {
            Assert.Greater(Thousand(true).Average(w => w.Lean), Thousand(false).Average(w => w.Lean) + 6f);
            Assert.Less(Thousand(true).Average(w => w.Speed), Thousand(false).Average(w => w.Speed) - 0.1f);
        }

        [Test]
        public void TheStepsAreAsLongAsHeGoesFar()
        {
            foreach (WayOfWalking w in Thousand(false))
            {
                foreach (float size in new[] { 0.6f, 0.9f, 1.05f })
                {
                    (float clip, float rate) = w.Legs(1.3f, Walk, Run, size);
                    Assert.AreEqual(1.3f, clip * rate * size, 1e-3f, "his feet stay where he sets them");
                }
            }
        }

        [Test]
        public void SomebodySmallTakesMoreSteps()
        {
            WayOfWalking w = WayOfWalking.Of(3, false);
            Assert.Greater(w.Legs(1.3f, Walk, Run, 0.7f).Rate, w.Legs(1.3f, Walk, Run, 1f).Rate * 1.1f);
            Assert.AreEqual(1f, w.Legs(0f, Walk, Run, 1f).Rate, "standing he breathes as everybody");
        }

        static float Spread(float[] all)
        {
            float mean = all.Average();
            return (float)System.Math.Sqrt(all.Average(a => (a - mean) * (a - mean)));
        }
    }
}
