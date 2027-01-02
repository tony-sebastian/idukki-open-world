using NUnit.Framework;
using OpenWorld.Rules.Vehicles;

namespace OpenWorld.Tests
{
    /// <summary>What is seen and heard of a crash (Rules/Vehicles/Dent).</summary>
    public sealed class DentTests
    {
        [Test]
        public void AParkingKnockLeavesNoDentAndNoBlowGoesDeeperThanMetal()
        {
            Assert.AreEqual(0f, new Dent(1f).Depth);
            Assert.AreEqual(Dent.Deepest, new Dent(60f).Depth);
            Assert.Greater(new Dent(10f).Reach, new Dent(3f).Reach);
        }

        [Test]
        public void ItIsDeepestInTheMiddleAndNothingMovesBeyondItsReach()
        {
            var dent = new Dent(7f);
            Assert.AreEqual(dent.Depth, dent.At(0f, 0.5f), 1e-5f);
            float last = float.MaxValue;
            for (float d = 0f; d < dent.Reach; d += 0.05f)
            {
                float at = dent.At(d, 0.5f);
                Assert.Less(at, last);
                last = at;
            }

            Assert.AreEqual(0f, dent.At(dent.Reach, 0.5f));
        }

        [Test]
        public void AHarderCrashIsLouderAndHeardFurther()
        {
            Assert.AreEqual("Knock", new CrashSound(2f).Name);
            Assert.AreEqual("Crash", new CrashSound(5f).Name);
            Assert.AreEqual("Crash_Hard", new CrashSound(12f).Name);
            Assert.Greater(new CrashSound(12f).Near, new CrashSound(2f).Near);
            Assert.AreEqual(1f, new CrashSound(50f).Loudness);
        }

        [Test]
        public void SmokeGrowsDarkAndThickAndThereAreFlamesOnlyOnceItBurns()
        {
            var state = new Condition();
            Assert.IsFalse(new SmokeAndFlames(state).Smokes, "as new");
            state.Lose(83f, 0.5f);
            var wisp = new SmokeAndFlames(state);
            state.Lose(14f, 0.5f);
            var thick = new SmokeAndFlames(state);
            Assert.Greater(thick.Smoke, wisp.Smoke);
            Assert.Less(thick.Grey, wisp.Grey);
            Assert.AreEqual(0f, thick.Flames);
            state.Lose(45f, 0.5f);
            Assert.Greater(new SmokeAndFlames(state).Flames, 0f, "on fire");
            state.Explode();
            for (int i = 0; i < 20; i++)
            {
                state.Step(1f);
            }

            Assert.AreEqual(0f, new SmokeAndFlames(state).Flames, "burnt out");
        }
    }
}
