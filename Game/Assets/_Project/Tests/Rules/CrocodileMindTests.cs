using System;
using System.Collections.Generic;
using Idukki.Rules.Water;
using NUnit.Framework;

namespace Idukki.Tests
{
    /// <summary>The mind of a crocodile (Rules/Water/CrocodileMind).</summary>
    public sealed class CrocodileMindTests
    {
        const float Picture = 0.05f;

        static CrocodileMind Mind(CrocodileMood mood) => new CrocodileMind(mood, new Random(3));

        static CrocodileSight InTheWater(float away) =>
            new CrocodileSight
            {
                Away = away,
                FromTheSnout = away - 1.3f,
                Prey = true,
                Swimming = true,
                ToTheGoal = away,
            };

        static CrocodileSight Alone(float toTheGoal = 5f, bool swimming = true) =>
            new CrocodileSight
            {
                Away = 999f,
                FromTheSnout = 999f,
                Swimming = swimming,
                ToTheGoal = toTheGoal,
            };

        [Test]
        public void ASwimmerIsStalkedDeepAndSlowlyThenRushedAndBittenOnceAndItLetsGo()
        {
            CrocodileMind mind = Mind(CrocodileMood.Drifting);
            float away = 20f;
            float deepest = 0f;
            float harm = 0f;
            int bites = 0;
            var moods = new List<CrocodileMood>();
            for (int i = 0; i < 1200 && mind.Now != CrocodileMood.Leaving; i++)
            {
                mind.Step(InTheWater(away), 0f, Picture);
                away = Math.Max(0.5f, away - mind.Speed * Picture);
                deepest = Math.Max(deepest, mind.Depth);
                harm += mind.Bite;
                if (mind.Bite > 0f)
                {
                    bites++;
                }

                if (moods.Count == 0 || moods[moods.Count - 1] != mind.Now)
                {
                    moods.Add(mind.Now);
                }
            }

            CollectionAssert.AreEqual(new[] { CrocodileMood.Stalking, CrocodileMood.Rushing, CrocodileMood.Leaving }, moods);
            Assert.Greater(deepest, 1f, "it comes from below");
            Assert.AreEqual(1, bites);
            Assert.Less(harm, 50f, "one bite does not kill");
            Assert.AreEqual(CrocodileGoal.AwayFromHim, mind.Goal);
        }

        [Test]
        public void AfterABiteItLeavesHimInPeaceForAWhile()
        {
            CrocodileMind mind = Mind(CrocodileMood.Rushing);
            mind.Step(InTheWater(1f), 0f, Picture);
            Assert.Greater(mind.Bite, 0f);
            float peace = 0f;
            for (; peace < 60f && mind.Now != CrocodileMood.Stalking; peace += Picture)
            {
                mind.Step(InTheWater(10f), 0f, Picture);
            }

            Assert.That(peace, Is.InRange(6f, 20f));
        }

        [Test]
        public void AManOnTheBankIsNotHunted()
        {
            CrocodileMind mind = Mind(CrocodileMood.Drifting);
            for (int i = 0; i < 2000; i++)
            {
                CrocodileSight sight = Alone();
                sight.Away = 6f;
                mind.Step(sight, 0f, Picture);
                Assert.AreNotEqual(CrocodileMood.Stalking, mind.Now);
                if (mind.Goal == CrocodileGoal.ABank)
                {
                    mind.FoundABank(false);
                }
            }
        }

        [Test]
        public void OnLandItWarnsThenBitesWhoComesTooNearAndSlipsAway()
        {
            CrocodileMind mind = Mind(CrocodileMood.Basking);
            CrocodileSight sight = Alone(0f, false);
            sight.Away = 4.5f;
            mind.Step(sight, 0f, Picture);
            Assert.IsTrue(mind.FacesHim);
            Assert.Greater(mind.Jaw, 20f);
            Assert.AreEqual(0f, mind.Bite);
            sight.Away = 1.5f;
            mind.Step(sight, 0f, Picture);
            Assert.Greater(mind.Bite, 0f);
            Assert.AreEqual(CrocodileGoal.DeepWater, mind.Goal);
            mind.FoundWater(true);
            Assert.AreEqual(CrocodileMood.Walking, mind.Now);
        }

        [Test]
        public void AVehicleDrivesItOffItsBank()
        {
            CrocodileMind mind = Mind(CrocodileMood.Basking);
            CrocodileSight sight = Alone(0f, false);
            sight.Noise = true;
            mind.Step(sight, 0f, Picture);
            Assert.AreEqual(CrocodileGoal.DeepWater, mind.Goal);
        }

        [Test]
        public void ItGoesAshoreNowAndThenAndLiesInTheSun()
        {
            CrocodileMind mind = Mind(CrocodileMood.Drifting);
            bool lay = false;
            for (int i = 0; i < 40000 && !lay; i++)
            {
                mind.Step(Alone(0.3f, mind.Now != CrocodileMood.Walking), 0f, Picture);
                if (mind.Goal == CrocodileGoal.ABank)
                {
                    mind.FoundABank(true);
                }

                lay = mind.Now == CrocodileMood.Basking;
            }

            Assert.IsTrue(lay);
        }
    }
}
