using Idukki.Rules.Water;
using NUnit.Framework;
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
        public void ComingToWhereHeCanStandHeGetsHisFeetUnderHimOnce()
        {
            var bank = new Landfall();
            Assert.AreEqual("Swim", bank.Step(0.02f, true, 1.4f, "Swim"), "swimming, he swims");
            Assert.AreEqual(
                Landfall.Movement,
                bank.Step(0.02f, false, 1.1f, null),
                "the stroke ends in water he can stand in: he comes upright"
            );
            Assert.IsTrue(bank.ComingUpright);
            float took = 0.02f;
            while (bank.Step(0.02f, false, 1.0f, null) == Landfall.Movement)
            {
                took += 0.02f;
            }

            Assert.AreEqual(Landfall.Lasts, took, 0.05f, "for a little over a second");
            Assert.IsNull(bank.Step(0.02f, false, 1.0f, null), "and then he walks; it is not made twice");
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

            Assert.IsFalse(standing.Diving, "a hop from a stand is not a dive");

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
