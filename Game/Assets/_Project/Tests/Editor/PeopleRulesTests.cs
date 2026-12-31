using Idukki.Rules.People;
using NUnit.Framework;

namespace Idukki.Tests
{
    /// <summary>Out of the way of vehicles, what people pass the time with, and how much is done for those far off (Rules/People).</summary>
    public sealed class PeopleRulesTests
    {
        [Test]
        public void AChildSeesAVehicleSoonerAndIsQuicker()
        {
            Assert.IsTrue(OutOfTheWay.Jumps(true, 20f, 1.8f, 10f), "two seconds off");
            Assert.IsFalse(OutOfTheWay.Jumps(false, 20f, 1f, 10f));
            Assert.IsTrue(OutOfTheWay.Jumps(false, 10f, 1f, 10f));
            Assert.Greater(OutOfTheWay.Quick(true), OutOfTheWay.Quick(false));
        }

        [Test]
        public void AChildIsAlwaysOutOfTheWayInTime()
        {
            for (float speed = 1.3f; speed < 40f; speed += 0.5f)
            {
                float jumpsAt = 0f;
                for (float ahead = 45f; ahead > 0f && jumpsAt == 0f; ahead -= speed * OutOfTheWay.LooksEvery)
                {
                    if (OutOfTheWay.Jumps(true, ahead, 0f, speed))
                    {
                        jumpsAt = ahead;
                    }
                }

                float inTime = jumpsAt / speed;
                Assert.Greater(inTime * OutOfTheWay.Quick(true), 2f, "two metres aside before it is there, at " + speed + " m/s");
            }
        }

        [Test]
        public void NobodyJumpsForOneThatStandsOrHasGoneBy()
        {
            Assert.IsFalse(OutOfTheWay.Jumps(true, 2f, 0f, 0.5f));
            Assert.IsFalse(OutOfTheWay.Jumps(true, -3f, 0f, 10f));
            Assert.IsFalse(OutOfTheWay.Jumps(true, 5f, 4f, 10f), "it goes by beside him");
        }

        [Test]
        public void HeTakesUpHisPastimeDropsItWhenCalledAndTakesItUpAgain()
        {
            var phone = new Pastime(false, 1);
            Assert.AreEqual(PastimeNews.Begins, phone.Step(true, 0.1f));
            Assert.AreEqual(PastimeNews.None, phone.Step(true, 5f));
            Assert.AreEqual(PastimeNews.Drops, phone.Step(false, 0.1f));
            Assert.AreEqual(PastimeNews.None, phone.Step(false, 0.1f));
            Assert.AreEqual(PastimeNews.None, phone.Step(true, 1f), "not at once");
            Assert.AreEqual(PastimeNews.Begins, phone.Step(true, 2f));
        }

        [Test]
        public void HeDrinksLowersTheGlassAndDrinksAgain()
        {
            var tea = new Pastime(true, 0);
            tea.Step(true, 0.1f);
            string told = "";
            for (int i = 0; i < 160; i++)
            {
                PastimeNews news = tea.Step(true, 0.1f);
                if (news != PastimeNews.None)
                {
                    told += news + " ";
                }
            }

            Assert.AreEqual("LowersIt DrinksAgain LowersIt DrinksAgain ", told);
        }

        [Test]
        public void HeWalksHisBeatAndRestsAtTheEnds()
        {
            var beat = new Beat(1);
            Assert.IsTrue(beat.Walks(20f, 0.1f));
            Assert.IsFalse(beat.Walks(0.1f, 0.1f), "he is there");
            Assert.IsFalse(beat.Outbound);
            Assert.IsFalse(beat.Walks(20f, 1f), "he rests");
            Assert.IsTrue(beat.Walks(20f, 3f));
            beat.StandStill(5f);
            Assert.IsFalse(beat.Walks(20f, 1f));
        }

        [Test]
        public void ThoseFarOffThinkLessOftenUnlessItIsPressing()
        {
            Assert.AreEqual(1, Attention.Every(10f, false));
            Assert.AreEqual(2, Attention.Every(50f, false));
            Assert.AreEqual(4, Attention.Every(90f, false));
            Assert.AreEqual(1, Attention.Every(90f, true));
            Assert.IsTrue(Attention.IsGone(13f, 60f));
            Assert.IsFalse(Attention.IsGone(13f, 20f), "he can still be seen");
        }

        [Test]
        public void InTheRainMostHaveAnUmbrella()
        {
            int with = 0;
            for (int voice = 0; voice < 10; voice++)
            {
                with += Attention.TakesAnUmbrella(0.5f, true, false, voice) ? 1 : 0;
            }

            Assert.AreEqual(8, with);
            Assert.IsFalse(Attention.TakesAnUmbrella(0f, true, false, 0), "it is dry");
            Assert.IsFalse(Attention.TakesAnUmbrella(0.5f, false, false, 0), "under a roof");
        }
    }
}
