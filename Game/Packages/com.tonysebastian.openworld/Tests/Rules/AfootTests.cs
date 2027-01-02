using NUnit.Framework;
using OpenWorld.Rules.OnFoot;

namespace OpenWorld.Tests
{
    /// <summary>How one thing follows from another on foot (Rules/OnFoot/Afoot).</summary>
    public sealed class AfootTests
    {
        const float Dt = 1f / 60f;

        static Afoot InTheAirAfterAJump()
        {
            var him = new Afoot();
            him.Jumps();
            for (int i = 0; i < 12; i++)
            {
                him.InTheAir(2f, Dt);
            }

            return him;
        }

        [Test]
        public void AJumpIsAJumpUntilHeDropsAndEndsOnHisFeet()
        {
            Afoot him = InTheAirAfterAJump();
            Assert.AreEqual(Doing.Jumping, him.Now);
            for (int i = 0; i < 30; i++)
            {
                him.InTheAir(-2f, Dt);
            }

            Assert.AreEqual(Doing.Falling, him.Now);
            Landed? landed = him.OnTheGround(2f, 0f);
            Assert.AreEqual(HowHeLands.Lightly, landed.Value.How);
            Assert.AreEqual(Doing.Walking, him.Now);
            Assert.AreEqual(0f, him.InTheAirFor);
            Assert.IsNull(him.OnTheGround(0f, 0f), "he lands once");
        }

        [Test]
        public void DownAStepIsNoFall()
        {
            var him = new Afoot();
            for (int i = 0; i < 6; i++)
            {
                him.InTheAir(-1f, Dt);
            }

            Assert.AreEqual(Doing.Walking, him.Now);
        }

        [Test]
        public void AHeavyLandingHoldsHimForAMomentAndARunIsRolledOut()
        {
            Afoot heavy = InTheAirAfterAJump();
            Landed landed = heavy.OnTheGround(5f, 0f).Value;
            Assert.AreEqual(Doing.Landing, heavy.Now);
            Assert.IsTrue(heavy.Busy);
            heavy.Pass(landed.BusyFor + Dt);
            Assert.AreEqual(Doing.Walking, heavy.Now);

            Afoot running = InTheAirAfterAJump();
            running.OnTheGround(7f, 4f);
            Assert.AreEqual(Doing.Rolling, running.Now);
            Assert.AreEqual(Acrobatics.RollSpeed, running.OwnSpeed());
        }

        [Test]
        public void UnderSomethingLowHeGoesOnSlidingUntilHeIsThrough()
        {
            var him = new Afoot();
            him.Slides();
            Assert.IsTrue(him.Low);
            Assert.IsFalse(him.WouldGetUp(true));
            him.Pass(Acrobatics.SlideFor + Dt);
            Assert.IsTrue(him.WouldGetUp(true));
            him.GetsUp(false);
            Assert.IsTrue(him.Low, "no room over him");
            Assert.IsFalse(him.WouldGetUp(true), "and it is not looked at in every picture");
            him.Pass(0.2f);
            him.GetsUp(true);
            Assert.IsFalse(him.Low);
            Assert.AreEqual(Doing.Walking, him.Now);
        }

        [Test]
        public void OneFlipAJumpRoundOnceAndThenHeFalls([Values(1f, -1f)] float ahead)
        {
            Afoot him = InTheAirAfterAJump();
            var asks = new TrickSight { JumpAsked = true, Rising = 1f };
            Assert.AreEqual(Trick.Flip, him.Which(asks));
            him.Flips(ahead);
            float furthest = 0f;
            for (int i = 0; i < 60 && him.Now == Doing.Flipping; i++)
            {
                him.Pass(Dt);
                if (him.Spin != 0f)
                {
                    furthest = him.Spin;
                }
            }

            Assert.Greater(furthest * ahead, 330f, "round the way he is pushed");
            Assert.AreEqual(Doing.Falling, him.Now);
            Assert.AreEqual(Trick.None, him.Which(asks), "one is enough");
        }

        [Test]
        public void AlongAWallForAMomentAndKickedOffAFlipIsHisAgain()
        {
            Afoot him = InTheAirAfterAJump();
            him.RunsAlongAWall(-1f);
            Assert.AreEqual(-1f, him.WallSide);
            Assert.IsTrue(him.GoesOnAlongIt(true, false, Dt));
            him.KicksOff();
            Assert.AreEqual(Doing.Jumping, him.Now);
            Assert.AreEqual(0f, him.WallSide);
            Assert.AreEqual(
                Trick.None,
                him.Which(new TrickSight { Steered = true, AlongSpeed = 5f }),
                "no second wall before he has stood"
            );
            Assert.AreEqual(Trick.Flip, him.Which(new TrickSight { JumpAsked = true }));

            him.RunsAlongAWall(1f);
            Assert.IsFalse(him.GoesOnAlongIt(false, false, Dt), "the wall is at its end");
            Assert.AreEqual(Doing.Falling, him.Now);
        }

        [Test]
        public void IntoWaterFromAFlipHeIsUprightAgain()
        {
            Afoot him = InTheAirAfterAJump();
            him.Flips(1f);
            him.Swims();
            Assert.AreEqual(0f, him.Spin);
            Assert.AreEqual(Doing.Swimming, him.Now);
            him.LeavesTheWater(true);
            Assert.IsNull(him.OnTheGround(3f, 0f), "standing up in it is no landing");
        }

        [Test]
        public void AClimbGoesOverTheTopToItsEnd()
        {
            var from = new System.Numerics.Vector3(0f, 0f, 0f);
            var to = new System.Numerics.Vector3(0f, 1.2f, 1f);
            var climb = new UpAndOver(from, to, to, 1.2f);
            System.Numerics.Vector3 at = from;
            for (float t = 0f; t < climb.Seconds + Dt && !climb.Done; t += Dt)
            {
                at = climb.Step(Dt);
            }

            Assert.IsTrue(climb.Done);
            Assert.Less((at - to).Length(), 0.01f);
        }

        [Test]
        public void UpAWetBankOnHandsAndFeetUntilTheGroundIsEasier()
        {
            Assert.IsTrue(WetBank.Scrambles(false, 0.3f, null, 48f), "from the water");
            Assert.IsTrue(WetBank.Scrambles(true, 0f, 55f, 48f));
            Assert.IsTrue(WetBank.Scrambles(true, 0f, null, 48f), "no ground found: as it was");
            Assert.IsFalse(WetBank.Scrambles(true, 0f, 20f, 48f));
            Assert.IsFalse(WetBank.Scrambles(false, 0f, 55f, 48f), "never from dry land");
        }
    }
}
