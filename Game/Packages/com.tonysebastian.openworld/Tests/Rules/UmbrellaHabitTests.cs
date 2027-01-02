using System.Linq;
using NUnit.Framework;
using OpenWorld.Rules.People;

namespace OpenWorld.Tests
{
    /// <summary>Everybody with his umbrella in his own time (Rules/People/UmbrellaHabit).</summary>
    public sealed class UmbrellaHabitTests
    {
        const float Dt = 0.1f;

        static UmbrellaNow Out(float rain) => new UmbrellaNow { Rain = rain, HandsAreFree = true };

        static UmbrellaNow Under(float rain) =>
            new UmbrellaNow
            {
                Rain = rain,
                HandsAreFree = true,
                UnderARoof = true,
            };

        static UmbrellaNow Aboard(float rain) =>
            new UmbrellaNow
            {
                Rain = rain,
                HandsAreFree = true,
                InAVehicle = true,
            };

        static float Until(UmbrellaHabit he, UmbrellaNow now, UmbrellaIs wanted, float atMost)
        {
            for (float t = 0f; t < atMost; t += Dt)
            {
                if (he.Step(Dt, now) == wanted)
                {
                    return t;
                }
            }

            return float.MaxValue;
        }

        static UmbrellaHabit DryOne(int voice)
        {
            var he = new UmbrellaHabit(voice);
            Assert.AreEqual(UmbrellaIs.Away, he.Step(Dt, Out(0f)));
            return he;
        }

        [Test]
        public void FourInFiveHaveOneAndNobodyOpensItAtTheSameMoment()
        {
            float[] when = Enumerable
                .Range(0, 50)
                .Select(DryOne)
                .Where(h => h.HasOne)
                .Select(h => Until(h, Out(0.5f), UmbrellaIs.Up, 30f))
                .ToArray();
            Assert.AreEqual(40, when.Length);
            Assert.Less(when.Max(), 9f);
            Assert.Greater(when.Max() - when.Min(), 4f);
            Assert.Less(when.GroupBy(t => (int)t).Max(g => g.Count()), 14, "no second in which the whole street does it");
        }

        [Test]
        public void InADownpourTheyAreQuicker()
        {
            Assert.Less(Until(DryOne(2), Out(1f), UmbrellaIs.Up, 30f), Until(DryOne(2), Out(0.2f), UmbrellaIs.Up, 30f));
        }

        [Test]
        public void SomebodyWhoComesIntoSightInTheRainHasItUpAlready()
        {
            Assert.AreEqual(UmbrellaIs.Up, new UmbrellaHabit(0).Step(Dt, Out(0.6f)));
        }

        [Test]
        public void UnderARoofItIsFoldedAndOutsideItIsUpAgainAtOnce()
        {
            var he = new UmbrellaHabit(0);
            he.Step(Dt, Out(0.6f));
            Assert.AreEqual(UmbrellaIs.Up, he.Step(Dt, Under(0.6f)), "not under every beam he passes");
            Assert.Less(Until(he, Under(0.6f), UmbrellaIs.Folded, 10f), 4f);
            Assert.Less(Until(he, Out(0.6f), UmbrellaIs.Up, 10f), 0.5f);
        }

        [Test]
        public void NobodySitsInAVehicleUnderAnOpenOne()
        {
            var he = new UmbrellaHabit(0);
            he.Step(Dt, Out(1f));
            Assert.AreEqual(UmbrellaIs.Folded, he.Step(0f, Aboard(1f)), "at once, and in his hand");
            Assert.Less(Until(he, Out(1f), UmbrellaIs.Up, 10f), 0.8f, "up again when he gets down");
        }

        [Test]
        public void AfterTheRainHeFoldsItCarriesItAWhileAndPutsItAway()
        {
            var he = new UmbrellaHabit(0);
            he.Step(Dt, Out(1f));
            Assert.That(Until(he, Out(0f), UmbrellaIs.Folded, 30f), Is.InRange(2f, 16f));
            Assert.That(Until(he, Out(0f), UmbrellaIs.Away, 400f), Is.InRange(200f, 260f));
        }

        [Test]
        public void WhoRunsOrFightsLowersItAtOnce()
        {
            var he = new UmbrellaHabit(0);
            he.Step(Dt, Out(1f));
            Assert.AreEqual(UmbrellaIs.Folded, he.Step(Dt, new UmbrellaNow { Rain = 1f }));
        }

        [Test]
        public void ItIsRaisedAndThenOpenedFoldedAndThenLowered()
        {
            var it = new UmbrellaMotion();
            for (int i = 0; i < 100; i++)
            {
                it.Step(0.02f, UmbrellaIs.Up, false);
                Assert.IsTrue(it.Open <= 0f || it.Raised > 0.7f, "not opened in front of his face");
            }

            Assert.AreEqual(1f, it.Open);
            for (int i = 0; i < 100; i++)
            {
                it.Step(0.02f, UmbrellaIs.Folded, false);
                Assert.IsTrue(it.Raised >= 1f || it.Open <= 0.35f, "not lowered while it is open");
            }

            Assert.AreEqual(0f, it.Raised);
            Assert.IsTrue(it.Held);
        }

        [Test]
        public void TheOldHaveTheLongOneAndWomenMostlyTheOneForTheBag()
        {
            int Long(bool old, bool woman) => Enumerable.Range(0, 300).Count(v => UmbrellaHabit.HasTheLongOne(v, old, woman));
            Assert.AreEqual(250, Long(true, false));
            Assert.AreEqual(150, Long(false, false));
            Assert.AreEqual(50, Long(false, true));
        }
    }
}
