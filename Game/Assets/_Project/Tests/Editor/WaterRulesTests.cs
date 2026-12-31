using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using Idukki.Rules.Water;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Idukki.Tests
{
    /// <summary>The rules of a person in water (Idukki.Rules.Water), tried without the engine: wading, breath, and swimming.</summary>
    public sealed class WaterRulesTests
    {
        const float Dt = 0.02f;

        static readonly Vector3 North = new Vector3(0f, 0f, 1f);

        [Test]
        public void InTheShallowsHeWalksFreelyAndTheDeeperHeWadesTheSlowerHeGoes()
        {
            Assert.AreEqual(1f, Wading.Pace(0f), "dry");
            Assert.AreEqual(1f, Wading.Pace(0.15f), "ankle deep");
            Assert.AreEqual(0.35f, Wading.Pace(Wading.SwimDepth), 0.001f, "where he begins to float");

            float before = 1f;
            for (float depth = 0.2f; depth <= Wading.SwimDepth; depth += 0.1f)
            {
                float pace = Wading.Pace(depth);
                Assert.Less(pace, before, "slower at " + depth + " m");
                before = pace;
            }
        }

        [Test]
        public void TheCurrentTakesAWaderOnlyFromAboveTheKnee()
        {
            Assert.AreEqual(0f, Wading.PushOfCurrent(0.3f), "below the knee he stands firm");
            Assert.That(Wading.PushOfCurrent(0.8f), Is.InRange(0.05f, 0.5f), "at the waist it takes him a little");
            Assert.AreEqual(0.8f, Wading.PushOfCurrent(Wading.SwimDepth), 0.001f, "at the chest it takes him most of the way");
            Assert.AreEqual(0f, Wading.PushOfCurrent(Wading.SwimDepth + 0.1f), "deeper he swims, and swimming has its own rule");
        }

        [Test]
        public void HeFloatsWhereHeCannotStandAndPutsHisFeetDownOnlyWithRoomToSpare()
        {
            Assert.IsFalse(Wading.Floats(Wading.SwimDepth));
            Assert.IsTrue(Wading.Floats(Wading.SwimDepth + 0.01f));
            Assert.IsTrue(Wading.CanStand(1.15f));
            Assert.IsFalse(
                Wading.CanStand(1.25f),
                "between standing and floating he keeps swimming, so he does not flicker between the two"
            );
            Assert.IsFalse(Wading.HeadIsUnder(1.6f));
            Assert.IsTrue(Wading.HeadIsUnder(1.7f));
        }

        [Test]
        public void TheWaterBreaksAFall()
        {
            Vector3 after = Wading.BrokenFall(new Vector3(2f, -10f, 0f));
            Assert.AreEqual(1.4f, after.X, 0.001f);
            Assert.AreEqual(-8f, after.Y, 0.001f);
        }

        [Test]
        public void ABreathLastsFiftySecondsKeepingStillAndLessSwimmingHard()
        {
            var still = new Lungs();
            float harm = Hold(still, 49f, false);
            Assert.Greater(still.Air, 0f, "air left after 49 seconds");
            Assert.AreEqual(0f, harm, "no harm while there is air");

            harm = Hold(still, 2f, false);
            Assert.AreEqual(0f, still.Air, "gone after 51 seconds");
            Assert.AreEqual(Lungs.DrownPerSecond * Dt, harm, 0.0001f, "then he drowns");

            var hard = new Lungs();
            Hold(hard, 32f, true);
            Assert.AreEqual(0f, hard.Air, "swimming hard it is gone in about 31 seconds");
        }

        [Test]
        public void ABreathComesBackInFourSecondsAtTheSurface()
        {
            var lungs = new Lungs();
            Hold(lungs, 60f, false);
            Assert.AreEqual(0f, lungs.Air);

            for (float time = 0f; time < 3.5f; time += Dt)
            {
                lungs.Step(false, false, Dt);
            }

            Assert.That(lungs.Air, Is.InRange(0.8f, 0.95f), "most of it after three and a half seconds");

            for (float time = 0f; time < 1f; time += Dt)
            {
                lungs.Step(false, false, Dt);
            }

            Assert.AreEqual(1f, lungs.Air, "all of it soon after four");
        }

        [Test]
        public void LeftAloneHeFloatsUprightAtTheSurface()
        {
            var swimmer = new Swimmer(1.6f);
            swimmer.Swim(Stroke(Vector3.Zero), 10f);
            Assert.AreEqual(Swimming.FloatUpright, swimmer.Depth, 0.03f, "he rides with his head out");
            Assert.AreEqual(0f, swimmer.Velocity.Length(), 0.03f, "and comes to rest");
        }

        [Test]
        public void AStrokeBringsHimToHisSwimmingSpeedAndNoFurther()
        {
            var easy = new Swimmer(Swimming.FloatFlat);
            easy.Swim(Stroke(North), 8f);
            Assert.AreEqual(Swimming.EasySpeed, easy.Velocity.Z, 0.05f, "an easy stroke");
            Assert.AreEqual(Swimming.FloatFlat, easy.Depth, 0.05f, "stretched out he rides higher");

            var hard = new Swimmer(Swimming.FloatFlat);
            SwimStroke stroke = Stroke(North);
            stroke.Fast = true;
            hard.Swim(stroke, 8f);
            Assert.AreEqual(Swimming.HardSpeed, hard.Velocity.Z, 0.08f, "swimming hard");
        }

        [Test]
        public void HeMakesHeadwayAgainstTheRiversOfTheHills()
        {
            var easy = new Swimmer(Swimming.FloatFlat);
            SwimStroke upstream = Stroke(North);
            upstream.Current = new Vector3(0f, 0f, -1f);
            easy.Swim(upstream, 8f);
            Assert.Greater(easy.Velocity.Z, 0.2f, "an easy stroke gains ground against a river running at a metre a second");

            var hard = new Swimmer(Swimming.FloatFlat);
            upstream.Current = new Vector3(0f, 0f, -1.5f);
            upstream.Fast = true;
            hard.Swim(upstream, 8f);
            Assert.Greater(hard.Velocity.Z, 0.4f, "swimming hard he gains ground against a river in spate");
        }

        [Test]
        public void AgainstACurrentHeSwimsHarderWithoutBeingTold()
        {
            var swimmer = new Swimmer(Swimming.FloatFlat);
            SwimStroke upstream = Stroke(North);
            upstream.Current = new Vector3(0f, 0f, -0.5f);
            swimmer.Swim(upstream, 8f);
            Assert.AreEqual(Swimming.EasySpeed, swimmer.Velocity.Z, 0.1f, "against a gentle current he still gets on at his easy pace");

            var inAStream = new Swimmer(Swimming.FloatFlat);
            upstream.Current = new Vector3(0f, 0f, -1.4f);
            inAStream.Swim(upstream, 8f);
            Assert.Greater(inAStream.Velocity.Z, 0.5f, "the stream by his house, which held him, no longer does");

            var downstream = new Swimmer(Swimming.FloatFlat);
            SwimStroke withIt = Stroke(North);
            withIt.Current = new Vector3(0f, 0f, 1f);
            downstream.Swim(withIt, 8f);
            Assert.AreEqual(Swimming.EasySpeed + 1f, downstream.Velocity.Z, 0.1f, "with the current he is carried, and swims no harder");
        }

        [Test]
        public void SwimmingHardHeCrossesTheRiverByHisHouseInHalfAMinute()
        {
            const float riverWidth = 44f;
            var swimmer = new Swimmer(Swimming.FloatFlat);
            SwimStroke across = Stroke(North);
            across.Fast = true;
            swimmer.Swim(across, 30f);
            Assert.Greater(swimmer.Gone, riverWidth, "metres swum in thirty seconds");
        }

        [Test]
        public void TheCurrentCarriesASwimmerWhoDoesNothing()
        {
            var swimmer = new Swimmer(Swimming.FloatUpright);
            SwimStroke stroke = Stroke(Vector3.Zero);
            stroke.Current = new Vector3(0.6f, 0f, 0f);
            swimmer.Swim(stroke, 8f);
            Assert.AreEqual(0.6f, swimmer.Velocity.X, 0.03f, "he drifts at the water's own speed");
        }

        [Test]
        public void HeldDownHeDivesAndLetGoHisLungsLiftHim()
        {
            var swimmer = new Swimmer(Swimming.FloatUpright);
            SwimStroke down = Stroke(Vector3.Zero);
            down.Dive = true;
            swimmer.Swim(down, 4f);
            Assert.That(swimmer.Depth, Is.InRange(3.5f, 7f), "four seconds down");
            Assert.IsTrue(Wading.HeadIsUnder(swimmer.Depth));

            float deepest = swimmer.Depth;
            swimmer.Swim(Stroke(Vector3.Zero), 4f);
            Assert.Less(swimmer.Depth, deepest - 0.2f, "let go, he rises");
        }

        [Test]
        public void VeryDeepHisLungsNoLongerLiftHim()
        {
            var swimmer = new Swimmer(11f);
            swimmer.Swim(Stroke(Vector3.Zero), 3f);
            Assert.Less(swimmer.Velocity.Y, 0f, "he sinks slowly");
            Assert.Greater(swimmer.Velocity.Y, -0.3f);
        }

        [Test]
        public void AtTheSurfaceHeDivesByLookingSteeplyDownAsHeSwimsForward()
        {
            // The owner, 2026-12-30: "if I point my mouse downwards and try to swim, it should dive".
            SwimStroke stroke = Stroke(North);
            stroke.Depth = 1.1f;
            stroke.LookUp = -0.2f;
            Assert.AreEqual(0f, Swimming.Pull(stroke).Y, 1e-4f, "looking at the water ahead, as the camera behind him does, he stays up");
            stroke.LookUp = -(Swimming.LooksDownPast + 0.2f);
            Assert.Less(Swimming.Pull(stroke).Y, -0.4f, "looking steeply down he goes under");
            Assert.Greater(Swimming.Pull(stroke).Z * North.Z + Swimming.Pull(stroke).X * North.X, 0.3f, "and still forward");
            stroke.Way = System.Numerics.Vector3.Zero;
            Assert.AreEqual(0f, Swimming.Pull(stroke).Y, 1e-4f, "not swimming, a look down takes him nowhere");
        }

        [Test]
        public void UnderWaterHeSwimsWhereHeLooksAndHisBodyLiesThatWay()
        {
            var swimmer = new Swimmer(3f);
            SwimStroke stroke = Stroke(North);
            stroke.LookUp = -0.5f;
            SwimStep last = swimmer.Swim(stroke, 3f);
            Assert.Less(last.Up, -0.3f, "looking down he goes down");
            Assert.Greater(last.Along, 0.5f, "and forward");

            float lean = Swimming.Lean(swimmer.Depth, swimmer.Velocity, last.Up, last.Along);
            Assert.That(lean, Is.InRange(15f, 75f), "head down");
            Assert.AreEqual(0f, Swimming.Lean(1.2f, swimmer.Velocity, last.Up, last.Along), "at the surface he lies level");
        }

        [Test]
        public void OutOfTheWaterHeFalls()
        {
            SwimStroke stroke = Stroke(Vector3.Zero);
            stroke.Depth = 0f;
            SwimStep step = Swimming.Step(Vector3.Zero, stroke, Dt);
            Assert.AreEqual(-9.81f * Dt, step.Velocity.Y, 0.0001f);
        }

        [Test]
        public void TheBedStopsHimSinkingAndWhatHeSwimsAgainstTakesHisSpeedAlongIt()
        {
            var wanted = new Vector3(1f, -0.5f, 1f);
            var moved = new Vector3(0.2f, 0f, 0.9f);
            Assert.AreEqual(0f, Swimming.AfterMove(wanted, moved, true, false).Y, "on the bed");
            Assert.AreEqual(1f, Swimming.AfterMove(wanted, moved, true, false).X, "free along it");

            Vector3 held = Swimming.AfterMove(wanted, moved, false, true);
            Assert.AreEqual(0.2f, held.X, "against a rock he keeps only the speed he really has");
            Assert.AreEqual(-0.5f, held.Y, "and goes on sinking");
        }

        [Test]
        public void AStepOfSwimmingAllocatesNothingAndItsCostIsKnown()
        {
            SwimStroke stroke = Stroke(North);
            stroke.Depth = 3f;
            Vector3 velocity = Vector3.Zero;
            velocity = Swimming.Step(velocity, stroke, Dt).Velocity;

            Assert.That(
                () =>
                {
                    velocity = Swimming.Step(velocity, stroke, Dt).Velocity;
                },
                Is.Not.AllocatingGCMemory()
            );

            const int steps = 200000;
            Stopwatch watch = Stopwatch.StartNew();
            for (int i = 0; i < steps; i++)
            {
                velocity = Swimming.Step(velocity, stroke, Dt).Velocity;
            }

            watch.Stop();

            double nanoseconds = watch.Elapsed.TotalMilliseconds * 1000000.0 / steps;
            UnityEngine.Debug.Log("IDUKKI_COST a step of swimming: " + nanoseconds.ToString("F0", CultureInfo.InvariantCulture) + " ns");
            Assert.Less(nanoseconds, 5000.0, "a step of swimming should cost far less than a thousandth of a frame");
        }

        static SwimStroke Stroke(Vector3 way)
        {
            return new SwimStroke
            {
                Way = way,
                Facing = North,
                Gravity = 9.81f,
            };
        }

        static float Hold(Lungs lungs, float seconds, bool hard)
        {
            float harm = 0f;
            for (float time = 0f; time < seconds; time += Dt)
            {
                harm = lungs.Step(true, hard, Dt);
            }

            return harm;
        }

        /// <summary>A swimmer in open, bottomless water: the rule moves him and the depth follows, as the engine would do it.</summary>
        sealed class Swimmer
        {
            public float Depth { get; private set; }
            public Vector3 Velocity { get; private set; }
            public float Gone { get; private set; }

            public Swimmer(float depth)
            {
                Depth = depth;
            }

            public SwimStep Swim(SwimStroke stroke, float seconds)
            {
                SwimStep step = default;
                for (float time = 0f; time < seconds; time += Dt)
                {
                    stroke.Depth = Depth;
                    step = Swimming.Step(Velocity, stroke, Dt);
                    Velocity = step.Velocity;
                    Depth -= Velocity.Y * Dt;
                    Gone += Velocity.Z * Dt;
                }

                return step;
            }
        }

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
