using System.Numerics;
using NUnit.Framework;
using OpenWorld.Rules.OnFoot;

namespace OpenWorld.Tests
{
    /// <summary>The rules of a person on foot (Idukki.Rules.OnFoot), tried without the engine.</summary>
    public sealed class OnFootRulesTests
    {
        const float Gravity = 9.81f;
        const float Walk = 1.45f;
        const float StandingJump = 0.42f;
        const float RunningJump = 0.62f;

        [Test]
        public void HisPaceIsHisOwnOnDryGroundAndLessInWaterAfterAHardLandingAndUpAWetBank()
        {
            Assert.AreEqual(Walk, Stride.Pace(Walk, 0f, false, false));
            Assert.Less(Stride.Pace(Walk, 0.8f, false, false), Walk, "water drags");
            Assert.AreEqual(Walk * 0.35f, Stride.Pace(Walk, 0f, true, false), 0.001f, "walking off a hard landing");
            Assert.AreEqual(1.1f, Stride.Pace(4f, 0.05f, false, true), 0.001f, "up a wet bank on hands and feet, even at a run");
            Assert.AreEqual(Walk * 0.35f, Stride.Pace(Walk, 0f, true, true), 0.001f, "a hard landing counts before the bank");
        }

        [Test]
        public void AStandingJumpReachesItsHeightAndARunningOneIsALeap()
        {
            TakeOff standing = Stride.TakeOff(Vector3.Zero, 0f, Gravity, StandingJump, RunningJump);
            Assert.AreEqual(StandingJump, standing.Up * standing.Up / (2f * Gravity), 0.001f, "how high the jump carries him");
            Assert.AreEqual(0f, standing.Along.Length());

            TakeOff running = Stride.TakeOff(new Vector3(0f, 0f, 4f), 0f, Gravity, StandingJump, RunningJump);
            Assert.AreEqual(RunningJump, running.Up * running.Up / (2f * Gravity), 0.001f);
            Assert.AreEqual(Stride.LeapSpeed, running.Along.Z, 0.001f, "the last step throws him forward");

            TakeOff sprinting = Stride.TakeOff(new Vector3(0f, 0f, 7f), 0f, Gravity, StandingJump, RunningJump);
            Assert.AreEqual(7f, sprinting.Along.Z, 0.001f, "never slower than he already was");

            TakeOff wading = Stride.TakeOff(new Vector3(0f, 0f, 4f), 0.5f, Gravity, StandingJump, RunningJump);
            Assert.AreEqual(4f, wading.Along.Z, 0.001f, "water holds his legs: no throw forward");
        }

        [Test]
        public void TheDropOfAStepIsNotAFallButALongOrFastDropIs()
        {
            Assert.IsFalse(Stride.IsFalling(0.1f, -1.5f), "walking down a step");
            Assert.IsTrue(Stride.IsFalling(0.4f, -1.5f), "long in the air and going down");
            Assert.IsTrue(Stride.IsFalling(0.1f, -3.5f), "dropping fast at once");
            Assert.IsFalse(Stride.IsFalling(0.6f, 2f), "going up is a jump, not a fall");
        }

        [Test]
        public void HeLandsLightlyHeavilyOrRollsOutOfIt()
        {
            Landed light = Landing.After(3f, 0f);
            Assert.AreEqual(HowHeLands.Lightly, light.How);
            Assert.AreEqual(0f, light.Hurt);
            Assert.AreEqual(0.875f, light.Weight, 0.001f);

            Landed heavy = Landing.After(5f, 0f);
            Assert.AreEqual(HowHeLands.Heavily, heavy.How);
            Assert.That(heavy.BusyFor, Is.InRange(0.3f, 0.9f));
            Assert.AreEqual(0f, heavy.Hurt, "a drop of a metre and a quarter does not injure");

            Landed hard = Landing.After(8f, 0f);
            Assert.AreEqual(HowHeLands.Heavily, hard.How, "standing still he cannot roll");
            Assert.AreEqual(18f, hard.Hurt, 0.01f);
            Assert.AreEqual(1f, hard.Weight);

            Landed rolled = Landing.After(8f, 3f);
            Assert.AreEqual(HowHeLands.Rolling, rolled.How);
            Assert.AreEqual(Landing.RollFor, rolled.BusyFor);
            Assert.AreEqual(18f * 0.45f, rolled.Hurt, 0.01f, "rolling he takes less than half");
        }

        [Test]
        public void OffAVehicleAtSpeedHeTumblesAndItHurtsByTheSpeed()
        {
            Landed slow = Landing.After(3f, 6f);
            Assert.AreEqual(HowHeLands.Lightly, slow.How, "a run and a leap of his own are no fall");
            Landed town = Landing.After(3f, 40f / 3.6f);
            Assert.AreEqual(HowHeLands.Rolling, town.How);
            Assert.That(town.Hurt, Is.InRange(8f, 30f), "at forty he is bruised");
            Assert.That(Landing.After(3f, 70f / 3.6f).Hurt, Is.InRange(40f, 75f), "at seventy badly hurt");
            Assert.Greater(Landing.After(3f, 110f / 3.6f).Hurt, 95f, "at a hundred and ten he does not get up");
            Assert.Zero(Landing.HurtByStopping(4f), "running into a wall");
        }

        [Test]
        public void WhatHeCanClimbAndHowLongItTakes()
        {
            Assert.IsFalse(ClimbOver.CanBeClimbed(0.3f), "that is a step");
            Assert.IsTrue(ClimbOver.CanBeClimbed(0.45f));
            Assert.IsTrue(ClimbOver.CanBeClimbed(2.15f));
            Assert.IsFalse(ClimbOver.CanBeClimbed(2.3f), "out of reach");
            Assert.Less(ClimbOver.Seconds(0.5f), ClimbOver.Seconds(2f), "a higher wall takes longer");
            Assert.That(ClimbOver.Seconds(2.15f), Is.InRange(1f, 1.3f));
        }

        [Test]
        public void ClimbingHeGoesInToTheWallUpItAndOverNeverThroughIt()
        {
            var from = new Vector3(0f, 0f, 0f);
            var top = new Vector3(0f, 1.5f, 0.6f);
            var to = new Vector3(0f, 1.53f, 1f);
            Assert.AreEqual(0f, (ClimbOver.Where(from, top, to, 0f) - from).Length(), 0.0001f, "he starts where he stood");
            Assert.AreEqual(0f, (ClimbOver.Where(from, top, to, 1f) - to).Length(), 0.0001f, "and ends where he will stand");

            float before = -1f;
            for (float done = 0f; done <= 1f; done += 0.05f)
            {
                Vector3 at = ClimbOver.Where(from, top, to, done);
                Assert.GreaterOrEqual(at.Y, before - 0.0001f, "he only goes up");
                Assert.LessOrEqual(at.Y, to.Y + 0.0001f, "and never above where he ends");
                bool beyondTheWall = at.Z > top.Z + 0.01f;
                if (beyondTheWall)
                {
                    Assert.Greater(at.Y, top.Y * 0.5f, "he is not past the face of the wall while still low");
                }

                before = at.Y;
            }
        }

        [Test]
        public void AFlipTakesTwoThirdsOfASecondAndGoesTheWayHeAsked()
        {
            float spin = 0f;
            float time = 0f;
            while (!Acrobatics.FlipIsDone(spin))
            {
                spin = Acrobatics.Spun(spin, 1f, 0.01f);
                time += 0.01f;
            }

            Assert.AreEqual(Acrobatics.FlipFor, time, 0.02f);
            Assert.Less(Acrobatics.Spun(0f, -1f, 0.1f), 0f, "backwards");
            Assert.AreEqual(3.7f, Acrobatics.FlipRise(-3f), 0.001f, "falling, the tuck still lifts him");
            Assert.AreEqual(4.5f, Acrobatics.FlipRise(2f), 0.001f, "rising, a little more");
            Assert.IsTrue(Acrobatics.CanFlip(-6f));
            Assert.IsFalse(Acrobatics.CanFlip(-8f), "too late: he is dropping too fast");
        }

        [Test]
        public void TheDiveKeyRollsAtAWalkAndSlidesAtARun()
        {
            Assert.IsFalse(Acrobatics.Slides(1.4f));
            Assert.IsTrue(Acrobatics.Slides(4f));
            Assert.AreEqual(Acrobatics.SlideSpeed, Acrobatics.SlideSpeedWith(Acrobatics.SlideFor), 0.001f, "a slide begins fast");
            Assert.AreEqual(1.4f, Acrobatics.SlideSpeedWith(0f), 0.001f, "and runs out");
            Assert.Less(Acrobatics.SlideSpeedWith(0.3f), Acrobatics.SlideSpeedWith(0.6f));
        }

        [Test]
        public void AlongAWallHeKeepsHisPaceIsHeldToItAndCanKickOff()
        {
            var along = new Vector3(0f, 0f, 1f);
            var outOfTheWall = new Vector3(1f, 0f, 0f);
            Vector3 running = Acrobatics.AlongWall(along, outOfTheWall, 5f, 1f, Gravity, 0.02f);
            Assert.AreEqual(5f - 0.8f * 0.02f, running.Z, 0.001f, "he loses a little pace");
            Assert.AreEqual(-0.5f, running.X, 0.001f, "pressed to the wall");
            Assert.AreEqual(1f - Gravity * 0.32f * 0.02f, running.Y, 0.0001f, "a third of his weight pulls him down");
            Assert.AreEqual(
                3.4f,
                Acrobatics.AlongWall(along, outOfTheWall, 2f, 0f, Gravity, 0.02f).Z,
                0.001f,
                "never slower than a run along it"
            );

            Vector3 kicked = Acrobatics.KickOff(along, outOfTheWall);
            Assert.AreEqual(3.2f, kicked.X, 0.001f, "away from the wall");
            Assert.AreEqual(3.9f, kicked.Y, 0.001f, "up");
            Assert.AreEqual(3.6f, kicked.Z, 0.001f, "and on");
        }
    }
}
