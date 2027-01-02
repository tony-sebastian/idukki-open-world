using NUnit.Framework;
using OpenWorld.Rules.OnFoot;

namespace OpenWorld.Tests
{
    /// <summary>His steps, and which trick a key brings (Rules/OnFoot: Footfalls, Trick).</summary>
    public sealed class FootfallsAndTricksTests
    {
        static int Steps(Footfalls feet, float metres, bool running)
        {
            int steps = 0;
            for (float gone = 0f; gone < metres; gone += 0.02f)
            {
                steps += feet.Move(0.02f, true, true, running) > 0f ? 1 : 0;
            }

            return steps;
        }

        [Test]
        public void ARunHasLongerStepsThanAWalk()
        {
            Assert.That(Steps(new Footfalls(), 10f, false), Is.InRange(13, 14));
            Assert.That(Steps(new Footfalls(), 10f, true), Is.InRange(8, 9));
        }

        [Test]
        public void TheFirstStepAfterStandingComesQuickly()
        {
            var feet = new Footfalls();
            feet.Move(0f, true, true, false);
            Assert.AreEqual(1, Steps(feet, 0.4f, false));
        }

        [Test]
        public void InTheAirAndRollingNoFootComesDown()
        {
            var feet = new Footfalls();
            Assert.AreEqual(0f, feet.Move(5f, false, true, true));
            Assert.AreEqual(0f, feet.Distance, "he has not walked it");
            Assert.AreEqual(0f, feet.Move(5f, true, false, true));
            Assert.AreEqual(5f, feet.Distance);
        }

        [Test]
        public void TheDiveKeyRollsAndAtARunSlides()
        {
            var sight = new TrickSight
            {
                Grounded = true,
                Walking = true,
                DiveAsked = true,
                AlongSpeed = 1f,
            };
            Assert.AreEqual(Trick.Roll, sight.Which());
            sight.AlongSpeed = 4f;
            Assert.AreEqual(Trick.Slide, sight.Which());
            sight.WaterDepth = 0.6f;
            Assert.AreEqual(Trick.None, sight.Which(), "not in the river");
        }

        [Test]
        public void ASecondJumpIsAFlipOnceUntilHeStandsAgain()
        {
            var sight = new TrickSight
            {
                Jumping = true,
                JumpAsked = true,
                InTheAirFor = 0.3f,
                Rising = 1f,
            };
            Assert.AreEqual(Trick.Flip, sight.Which());
            sight.Flipped = true;
            Assert.AreEqual(Trick.None, sight.Which());
            sight.Flipped = false;
            sight.Rising = -12f;
            Assert.AreEqual(Trick.None, sight.Which(), "too fast down");
        }

        [Test]
        public void AlongAWallOnlyFromAJumpAtARun()
        {
            var sight = new TrickSight
            {
                Jumping = true,
                Steered = true,
                InTheAirFor = 0.3f,
                AlongSpeed = 4f,
            };
            Assert.AreEqual(Trick.WallRun, sight.Which());
            sight.HadHisWall = true;
            Assert.AreEqual(Trick.None, sight.Which());
            sight.HadHisWall = false;
            sight.AlongSpeed = 1f;
            Assert.AreEqual(Trick.None, sight.Which());
        }
    }
}
