using System.Linq;
using NUnit.Framework;
using OpenWorld.Rules.World;

namespace OpenWorld.Tests
{
    /// <summary>The few real lights at the nearest lamps (Rules/World/LightRound).</summary>
    public sealed class LightRoundTests
    {
        static LightRound<string> Round(int most, params (string lamp, float far)[] lamps)
        {
            var round = new LightRound<string>();
            Look(round, most, lamps);
            return round;
        }

        static void Look(LightRound<string> round, int most, params (string lamp, float far)[] lamps)
        {
            foreach ((string lamp, float far) in lamps)
            {
                round.Tell(lamp, far);
            }

            round.Share(most);
        }

        static string[] Burning(LightRound<string> round) =>
            round.Places.Where(p => p.Lamp != null).Select(p => p.Lamp).OrderBy(l => l).ToArray();

        private static readonly string[] expected = new[] { "near", "nearer" };

        [Test]
        public void TheNearestHaveThemAndNoneOutOfReach()
        {
            LightRound<string> round = Round(2, ("far", 90f), ("near", 10f), ("nearer", 5f), ("beyond", 500f));
            CollectionAssert.AreEqual(expected, Burning(round));
            Look(round, 5, ("beyond", 500f));
            round.Step(10f);
            Assert.IsEmpty(Burning(round));
        }

        [Test]
        public void ALampThatStaysNearKeepsItsLightAndItDoesNotFlicker()
        {
            LightRound<string> round = Round(1, ("a", 10f));
            round.Step(1f);
            Look(round, 1, ("a", 20f), ("b", 30f));
            Assert.AreEqual(1f, round.Places[0].Up, 1e-4f);
            Assert.AreEqual(1, round.Places[0].Moves);
        }

        [Test]
        public void ALightThatIsNoLongerWantedGoesOutBeforeItIsGivenElsewhere()
        {
            LightRound<string> round = Round(1, ("a", 10f));
            round.Step(1f);
            Look(round, 1, ("a", 60f), ("b", 5f));
            Assert.AreEqual("a", round.Places[0].Lamp, "it is still going down there");
            Assert.AreEqual("b", round.Places[1].Lamp, "another begins here");
            round.Step(0.1f);
            Assert.That(round.Places[0].Up, Is.InRange(0.5f, 0.9f));
            round.Step(1f);
            Assert.IsNull(round.Places[0].Lamp);
        }

        [Test]
        public void NoMoreAreMadeThanThereMayBe()
        {
            var round = new LightRound<string>();
            for (int i = 0; i < 60; i++)
            {
                Look(round, 20, Enumerable.Range(0, 20).Select(k => ("lamp " + i + " " + k, 5f + k)).ToArray());
            }

            Assert.AreEqual(EveningLamps.MostMade, round.Places.Count);
        }
    }
}
