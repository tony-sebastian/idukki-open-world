using System.Numerics;
using NUnit.Framework;
using OpenWorld.Rules.Water;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Idukki.Tests
{
    public sealed partial class WaterRulesTests
    {
        [Test]
        public void StayingHeTreadsAlongHeSwimsAndUnderWaterHeSwimsUnder()
        {
            Assert.AreEqual(Strokes.Tread, Strokes.Now(0f, false), "still, head out");
            Assert.AreEqual(
                Strokes.Tread,
                Strokes.Now(Strokes.SwimsAbove, false),
                "drifting no faster than a hand's breadth a moment is not swimming"
            );
            Assert.AreEqual(Strokes.Tread, Strokes.Now(0.1f, true), "hanging under the water he does not stroke");
            Assert.AreEqual(Strokes.Swim, Strokes.Now(1.2f, false), "along the surface: the breast stroke");
            Assert.AreEqual(Strokes.SwimUnder, Strokes.Now(1.2f, true), "head under: the whole body under");
        }

        [Test]
        public void ComingToASteepBankHeTreadsForAMomentBeforeHeWalks()
        {
            var bank = new Landfall();
            Assert.AreEqual(Strokes.Swim, bank.Step(0.02f, true, 1.4f, Strokes.Swim), "swimming, he swims");
            float took = 0f;
            while (bank.Step(0.02f, false, 1.0f, null) == Strokes.Tread)
            {
                took += 0.02f;
            }

            Assert.AreEqual(Landfall.TreadsFor, took, 0.05f);
            Assert.IsNull(bank.Step(0.02f, false, 1.0f, null), "and then he walks; it is not made twice");

            for (int i = 0; i < 40; i++)
            {
                bank.Step(0.02f, true, 1.3f, Strokes.Tread);
            }

            Assert.IsNull(bank.Step(0.02f, false, 1.1f, null), "he has trodden water already: he walks at once");
        }

        /// <summary>
        /// The owner, 2027-01-02: "instead of swimming, first treading ... the legs may slowly touch the ground, at that time he should start walking.
        /// Right now it's very some breakings". He was set on his feet up to 0.3 m over the ground, fell, floated and was set down again.
        /// </summary>
        [TestCase(0.08f)]
        [TestCase(0.25f)]
        [TestCase(0.6f)]
        public void OutOfTheWaterHeSwimsTreadsTouchesAndWalksWithoutABreak(float slope)
        {
            const float dt = 1f / 60f;
            var stroke = new SwimStroke
            {
                Way = Vector3.UnitZ,
                Facing = Vector3.UnitZ,
                Gravity = 9.81f,
            };
            Vector3 speed = Vector3.UnitZ * 1.3f;
            float bed = 3f;
            float depth = Swimming.FloatFlat;
            var shown = new System.Collections.Generic.List<string>();
            for (int i = 0; i < 6000 && !Footing.Bears(depth, bed); i++)
            {
                stroke.Depth = depth;
                stroke.Upright = Footing.Upright(bed, Wading.HeadIsUnder(depth));
                speed = Swimming.Step(speed, stroke, dt).Velocity;
                float was = depth;
                bed -= speed.Z * dt * slope;
                depth = System.Math.Min(bed, depth - speed.Y * dt);
                Assert.Less(System.Math.Abs(depth - was), 0.03f, "no jerk up or down");
                string now = Strokes.Now(speed.Z, false, stroke.Upright);
                if (shown.Count == 0 || shown[shown.Count - 1] != now)
                {
                    shown.Add(now);
                }
            }

            CollectionAssert.AreEqual(new[] { Strokes.Swim, Strokes.Tread }, shown);
            Assert.Less(bed - depth, 0.1f, "his feet are on the ground when he begins to walk");
            Assert.IsFalse(Wading.Floats(bed), "and he does not float again with the next step");
        }

        [Test]
        public void LiftedStraightOntoDryGroundHeSimplyWalksAndAJumpComesBeforeIt()
        {
            var bank = new Landfall();
            bank.Step(0.02f, true, 1.4f, "Swim");
            Assert.IsNull(bank.Step(0.02f, false, 0.2f, null), "no water to speak of: nothing to rise out of");

            bank.Step(0.02f, true, 1.4f, "Swim");
            Assert.AreEqual("JumpStart", bank.Step(0.02f, false, 1.0f, "JumpStart"), "whatever else he does comes first");
        }

        [Test]
        public void RunningHeDivesWhereTheWaterAheadIsDeepAndHisBodyFollowsHisFlight()
        {
            var dive = new HeadFirst();
            Assert.AreEqual(0f, dive.Step(0.02f, false, 5f, 0f, 9f, 0f, 1f), "on the ground nothing turns him");
            Assert.AreEqual("JumpStart", dive.Now("JumpStart"));

            float added = dive.Step(0.02f, true, 5f, 4f, 9f, 0f, 0f);
            Assert.AreEqual(
                dive.Pitch,
                added,
                0.01f,
                "while the leap is not yet shown he is not turned for it: he would be thrown onto his back"
            );
            added = dive.Step(0.02f, true, 5f, 4f, 9f, 0f, 0.5f);
            Assert.AreEqual(dive.Pitch - HeadFirst.MovementLies * 0.5f, added, 0.01f, "half shown, half of it");
            for (int i = 0; i < 8; i++)
            {
                added = dive.Step(0.02f, true, 5f, 4f, 9f, 0f, 1f);
            }

            Assert.IsTrue(dive.Diving);
            Assert.AreEqual(HeadFirst.Movement, dive.Now("JumpStart"), "the jump has become a dive");
            Assert.That(dive.Pitch, Is.InRange(30f, 60f), "leaving the bank he leans forward, about as steeply as he rises");
            Assert.AreEqual(
                dive.Pitch - HeadFirst.MovementLies,
                added,
                0.01f,
                "the leap already shows him level: only the difference is added"
            );

            for (int i = 0; i < 25; i++)
            {
                added = dive.Step(0.02f, true, 5f, 0f, 9f, 0f, 1f);
            }

            Assert.AreEqual(90f, dive.Pitch, 1f, "level at the top");
            Assert.AreEqual(0f, added, 1f, "at the top the movement is shown as it is");

            for (int i = 0; i < 40; i++)
            {
                added = dive.Step(0.02f, true, 3f, -9f, 9f, 0f, 1f);
            }

            Assert.That(dive.Pitch, Is.InRange(150f, HeadFirst.Steepest), "head down as he drops");
            Assert.That(added, Is.InRange(60f, HeadFirst.Steepest - HeadFirst.MovementLies), "and never turned past it");
            Assert.AreEqual(added, dive.Turn(0.02f, false, 35f, added), "out of the water he is turned as he flies");
            float under = dive.Turn(0.02f, true, 0f, 0f);
            Assert.That(under, Is.InRange(added - 5f, added), "going in, the dive carries on under the water");
            for (int i = 0; i < 60; i++)
            {
                under = dive.Turn(0.02f, true, 35f, 0f);
            }

            Assert.AreEqual(35f, under, 0.01f, "and a moment later he is turned as he swims");

            Assert.AreEqual(0f, dive.Step(0.02f, false, 0f, 0f, 9f, 0f, 1f), "in the water the dive is over");
            Assert.IsFalse(dive.Diving);
        }

        [Test]
        public void NobodyGoesHeadFirstIntoShallowWaterOrFromAStandOrOutOfAFlip()
        {
            var shallow = new HeadFirst();
            for (int i = 0; i < 20; i++)
            {
                shallow.Step(0.02f, true, 5f, 3f, HeadFirst.DeepEnough - 0.3f, 0f, 1f);
            }

            Assert.IsFalse(shallow.Diving, "too shallow: feet first");

            var standing = new HeadFirst();
            for (int i = 0; i < 20; i++)
            {
                standing.Step(0.02f, true, HeadFirst.RunsAbove - 0.5f, 3f, 9f, 0f, 1f);
            }

            Assert.IsFalse(standing.Diving, "hardly moving over the ground he does not turn head down");

            var flipping = new HeadFirst();
            Assert.AreEqual(120f, flipping.Step(0.02f, true, 5f, 3f, 9f, 120f, 1f), "a flip keeps its own turn");
            Assert.IsFalse(flipping.Diving);

            var dry = new HeadFirst();
            for (int i = 0; i < 20; i++)
            {
                dry.Step(0.02f, true, 6f, 3f, 0f, 0f, 1f);
            }

            Assert.IsFalse(dry.Diving, "over dry ground a jump is a jump");
        }

        [Test]
        public void TheWaterRulesOfTheBodyAllocateNothing()
        {
            var bank = new Landfall();
            var dive = new HeadFirst();
            void Frame()
            {
                bank.Step(0.02f, true, 1.4f, "Swim");
                dive.Step(0.02f, true, 5f, 2f, 9f, 0f, 1f);
                dive.Turn(0.02f, true, 10f, 0f);
                dive.Now("Fall");
                Strokes.Now(1f, false);
            }
            Frame(); // the first call of anything is made ready by the runtime, which is not the rule's doing
            Assert.That(Frame, Is.Not.AllocatingGCMemory());
        }
    }
}
