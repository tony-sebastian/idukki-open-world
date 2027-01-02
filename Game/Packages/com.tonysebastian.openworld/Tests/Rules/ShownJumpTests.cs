using NUnit.Framework;
using OpenWorld.Rules.Body;

namespace OpenWorld.Tests
{
    /// <summary>A jump is one movement from the ground to the ground.</summary>
    public sealed class ShownJumpTests
    {
        const float Step = 0.02f;

        [Test]
        public void OnTheSpotHeGoesUpComesDownAndTakesItUpWithHisKnees()
        {
            var jump = new ShownJump();
            Assert.IsNull(jump.Step(Step, false, false, 0f, null));
            for (int i = 0; i < 17; i++)
            {
                Assert.AreEqual("Jump", jump.Step(Step, true, false, 0f, null));
            }

            for (int i = 0; i < 12; i++)
            {
                Assert.AreEqual("Jump", jump.Step(Step, false, true, 0f, "Fall"), "the second half of a jump is no fall");
            }

            Assert.AreEqual("JumpLand", jump.Step(Step, false, false, 0f, null));
            for (int i = 0; i < 40; i++)
            {
                jump.Step(Step, false, false, 0f, null);
            }

            Assert.IsNull(jump.Step(Step, false, false, 0f, null));
        }

        [Test]
        public void AtARunHeLeapsAndRunsOn()
        {
            var jump = new ShownJump();
            Assert.AreEqual("Leap", jump.Step(Step, true, false, 5f, null));
            Assert.AreEqual("Leap", jump.Step(Step, false, true, 1f, "Fall"), "slower in the air, it is the same leap");
            Assert.IsNull(jump.Step(Step, false, false, 5f, null));
        }

        [Test]
        public void OffAnEdgeTheJumpBecomesAFall()
        {
            var jump = new ShownJump();
            jump.Step(Step, true, false, 5f, null);
            string now = null;
            for (int i = 0; i < 50; i++)
            {
                now = jump.Step(Step, false, true, 5f, "Fall");
            }

            Assert.AreEqual("Fall", now);
        }

        [Test]
        public void ThePlayerNeedNotWaitForTheKnees()
        {
            var jump = new ShownJump();
            jump.Step(Step, true, false, 0f, null);
            Assert.AreEqual("JumpLand", jump.Step(Step, false, false, 0f, null));
            Assert.IsNull(jump.Step(Step, false, false, 1.4f, null), "he walks on");
        }

        [Test]
        public void AHeavyLandingOrARollIsShownAsWhatItIs()
        {
            var jump = new ShownJump();
            jump.Step(Step, true, false, 0f, null);
            Assert.AreEqual("Roll", jump.Step(Step, false, false, 3f, "Roll"));
        }
    }
}
