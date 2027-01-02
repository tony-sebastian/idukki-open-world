using System.Collections.Generic;
using NUnit.Framework;
using OpenWorld.Rules.Display;
using OpenWorld.Rules.Picture;
using OpenWorld.Rules.World;

namespace OpenWorld.Tests.Editor
{
    /// <summary>How the game opens: the hour, the weather, and what is said to a device that is too slow: code tests, no engine.</summary>
    public sealed class OpeningTests
    {
        static float Apart(float a, float b)
        {
            float d = System.Math.Abs(a - b) % 24f;
            return d > 12f ? 24f - d : d;
        }

        [Test]
        public void EveryOpeningIsAtAnotherPartOfTheDayAndNightsAreAmongThem()
        {
            var seen = new HashSet<int>();
            int nights = 0;
            float hour = 6.6f;
            var chance = new System.Random(7);
            for (int i = 0; i < 300; i++)
            {
                float next = Opening.Hour(hour, (float)chance.NextDouble(), (float)chance.NextDouble());
                Assert.That(next, Is.InRange(0f, 24f));
                Assert.Greater(Apart(next, hour), 0.15f, "not the same as the last time");
                hour = next;
                seen.Add((int)hour);
                nights += hour is > 19.3f or < 5f ? 1 : 0;
            }

            Assert.Greater(seen.Count, 14, "early morning, noon, evening, ten at night, midnight");
            Assert.That(nights, Is.InRange(80, 160), "about as often as one in three");
        }

        [Test]
        public void ItOpensInRainNowAndThenAndInMistOnlyInTheMorning()
        {
            Assert.AreEqual(WeatherKind.Clear, Opening.Weather(12f, 0.1f));
            Assert.AreEqual(WeatherKind.Mist, Opening.Weather(6f, 0.75f));
            Assert.AreEqual(WeatherKind.Cloudy, Opening.Weather(14f, 0.75f));
            Assert.AreEqual(WeatherKind.Rain, Opening.Weather(14f, 0.9f));
            Assert.AreEqual(WeatherKind.Downpour, Opening.Weather(14f, 0.99f));
        }

        [Test]
        public void ADayIsLongEnoughToLiveInAndTheNightGoesTwiceAsFast()
        {
            Assert.That(DayClock.DayMinutes + DayClock.NightMinutes, Is.InRange(60f, 100f));
            float day = DayClock.DayMinutes / (DayClock.Dusk - DayClock.Dawn);
            float night = DayClock.NightMinutes / (24f - DayClock.Dusk + DayClock.Dawn);
            Assert.Greater(day, night * 1.5f);
        }

        static int SaidAfter(float pace, int memory)
        {
            var slow = new TooSlow();
            for (int i = 0; i < 60f * pace; i++)
            {
                if (slow.Drawn(1f / pace, true, memory))
                {
                    Assert.IsFalse(slow.Drawn(1f / pace, true, memory), "only once");
                    return (int)(i / pace);
                }
            }

            return -1;
        }

        [Test]
        public void ADeviceThatCannotRunTheLowestLevelIsToldSoOnce()
        {
            Assert.AreEqual(-1, SaidAfter(30f, 8000));
            Assert.That(SaidAfter(15f, 8000), Is.InRange(12, 20), "not for one bad moment");
            Assert.That(SaidAfter(15f, 2000), Is.InRange(3, 8));
            StringAssert.Contains("phone", TooSlow.Words(true));
            StringAssert.Contains("computer", TooSlow.Words(false));
        }

        [Test]
        public void AutoSaysWhichLevelItHasFound()
        {
            Assert.AreEqual("Auto: High", QualityWords.Auto(true, "High"));
            Assert.AreEqual("Auto", QualityWords.Auto(false, "High"));
            Assert.AreEqual("31 fps, Auto: High", QualityWords.Corner(31.2f, true, "High"));
            Assert.AreEqual("58 fps, Ultra", QualityWords.Corner(58f, false, "Ultra"));
        }
    }
}
