using Idukki.Rules;
using Idukki.Rules.World;
using NUnit.Framework;
using OpenWorld.Rules.World;

namespace Idukki.Tests
{
    /// <summary>The festival calendar and the drummers' beats (Idukki.Rules.World), and what is switched on, tried without the engine.</summary>
    public sealed class FestivalRulesTests
    {
        static readonly string[] Towns =
        {
            "Kunnimanikkavu",
            "Elathottam",
            "Vadakkumala",
            "Town 4",
            "Town 5",
            "Town 6",
            "Town 7",
            "Town 8",
            "Town 9",
        };

        [Test]
        public void TheTownTheGameBeginsInHasItsFestivalAtTheStart()
        {
            foreach (string town in Towns)
            {
                Assert.IsTrue(FestivalCalendar.IsOn(town, true, 10f), town);
            }
        }

        [Test]
        public void AboutOneTownInThreeHasItsFestivalAndItMovesOn()
        {
            int on = 0;
            int asked = 0;
            for (int feast = 1; feast <= 40; feast++)
            {
                foreach (string town in Towns)
                {
                    if (FestivalCalendar.IsOn(town, false, feast * FestivalCalendar.Lasts + 5f))
                    {
                        on++;
                    }

                    asked++;
                }
            }

            Assert.That(on / (float)asked, Is.InRange(0.2f, 0.47f), "the share of towns feasting");

            foreach (string town in Towns)
            {
                bool everOn = false;
                bool everOff = false;
                for (int feast = 1; feast <= 40; feast++)
                {
                    bool now = FestivalCalendar.IsOn(town, false, feast * FestivalCalendar.Lasts + 5f);
                    everOn |= now;
                    everOff |= !now;
                }

                Assert.IsTrue(everOn, town + " never has its festival");
                Assert.IsTrue(everOff, town + " feasts for ever");
            }
        }

        [Test]
        public void WithinOneFeastTheAnswerDoesNotChange()
        {
            foreach (string town in Towns)
            {
                float start = 3f * FestivalCalendar.Lasts;
                bool first = FestivalCalendar.IsOn(town, false, start + 1f);
                Assert.AreEqual(first, FestivalCalendar.IsOn(town, false, start + 700f), town);
                Assert.AreEqual(first, FestivalCalendar.IsOn(town, false, start + FestivalCalendar.Lasts - 1f), town);
            }
        }

        [Test]
        public void ADrummersHandLandsOnItsOwnBeats()
        {
            float[] beats = Beats(16, 0.5f);
            float[] even = Strength(16, 1f, 1f);
            Stroke hand = DrumBeats.Around(beats, even, 8f, 0.6f, 2, 0, 0.5f);
            Assert.AreEqual(0.6f, hand.Since, 0.001f, "its last stroke was the first beat");
            Assert.AreEqual(0.4f, hand.Until, 0.001f, "its next is the third");

            Stroke other = DrumBeats.Around(beats, even, 8f, 0.6f, 2, 1, 0.5f);
            Assert.AreEqual(0.1f, other.Since, 0.001f, "the other hand takes the beats between");
            Assert.AreEqual(0.9f, other.Until, 0.001f);
        }

        [Test]
        public void TheMusicGoesRoundAndTheBeatsWithIt()
        {
            float[] beats = Beats(16, 0.5f);
            float[] even = Strength(16, 1f, 1f);
            Stroke atTheEnd = DrumBeats.Around(beats, even, 8f, 7.9f, 2, 0, 0.5f);
            Assert.AreEqual(0.1f, atTheEnd.Until, 0.001f, "the next stroke is the first beat of the next round");
            Assert.AreEqual(0.9f, atTheEnd.Since, 0.001f);

            Stroke atTheStart = DrumBeats.Around(beats, even, 8f, 0f, 4, 2, 0.5f);
            Assert.AreEqual(1f, atTheStart.Until, 0.001f);
            Assert.AreEqual(1f, atTheStart.Since, 0.001f, "its last stroke was in the round before");
        }

        [Test]
        public void AHandThatOnlyTakesHardBeatsWaitsForOne()
        {
            float[] beats = Beats(16, 0.5f);
            float[] soft = Strength(16, 1f, 0.2f);
            Stroke hand = DrumBeats.Around(beats, soft, 8f, 0.1f, 1, 0, 0.5f);
            Assert.AreEqual(0.9f, hand.Until, 0.001f, "it lets the soft beat between go by");
            Assert.AreEqual(1f, hand.Force, 0.001f);
        }

        [Test]
        public void ThePoliceAreSwitchedOff()
        {
            Assert.IsFalse(Features.Police, "the owner put the police and their levels aside on 2026-12-29");
        }

        static float[] Beats(int count, float apart)
        {
            var beats = new float[count];
            for (int i = 0; i < count; i++)
            {
                beats[i] = i * apart;
            }

            return beats;
        }

        static float[] Strength(int count, float onTheBeat, float between)
        {
            var strength = new float[count];
            for (int i = 0; i < count; i++)
            {
                strength[i] = i % 2 == 0 ? onTheBeat : between;
            }

            return strength;
        }
    }
}
