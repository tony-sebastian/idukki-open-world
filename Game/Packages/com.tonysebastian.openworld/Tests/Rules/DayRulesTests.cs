using System.Numerics;
using NUnit.Framework;
using OpenWorld.Rules.World;

namespace OpenWorld.Tests
{
    /// <summary>The clock of the day and where the sun and moon stand (Idukki.Rules.World), tried without the engine.</summary>
    public sealed class DayRulesTests
    {
        [Test]
        public void ADayOfTheGameLastsAnHourAndAQuarterOfThePlayers()
        {
            var clock = new DayClock(9.6f);
            Pass(clock, 75f * 60f);
            Assert.AreEqual(9.6f, clock.Hour, 0.05f, "the same hour again");
            Assert.AreEqual(9.6 + 24.0, clock.Gone, 0.05, "and a whole day gone");
        }

        [Test]
        public void FiftyMinutesOfItAreLightAndTwentyFiveDark()
        {
            var day = new DayClock(DayClock.Dawn + 0.001f);
            Pass(day, 49f * 60f);
            Assert.Less(day.Hour, DayClock.Dusk, "still light after forty-nine minutes");
            Pass(day, 2f * 60f);
            Assert.Greater(day.Hour, DayClock.Dusk, "dark after fifty-one");

            var night = new DayClock(DayClock.Dusk + 0.001f);
            Pass(night, 24f * 60f);
            Assert.That(night.Hour, Is.InRange(5f, DayClock.Dawn), "twenty-four minutes on it is not yet dawn");
            Pass(night, 2f * 60f);
            Assert.That(night.Hour, Is.InRange(DayClock.Dawn, 7f), "twenty-six minutes on it is");
        }

        [Test]
        public void AHeldClockStandsStillAndSleepingBringsTheMorning()
        {
            var clock = new DayClock(14f);
            clock.Hold(21f);
            Pass(clock, 600f);
            Assert.AreEqual(21f, clock.Hour);
            clock.ToMorning();
            Assert.AreEqual(21f, clock.Hour, "a held clock is not slept past");

            clock.Release();
            clock.ToMorning();
            Assert.AreEqual(DayClock.MorningHour, clock.Hour);
            Assert.AreEqual(14.0 + 7.0 + 9.6, clock.Gone, 0.001, "the hours slept through count as gone");
        }

        [Test]
        public void PeopleGoToBedLateInTheEveningAndAreUpByMorning()
        {
            Assert.AreEqual(0f, new DayClock(20f).Late);
            Assert.AreEqual(1f, new DayClock(23.5f).Late);
            Assert.AreEqual(1f, new DayClock(3f).Late);
            Assert.AreEqual(0f, new DayClock(6f).Late);
            Assert.That(new DayClock(22f).Late, Is.InRange(0.3f, 0.8f));
        }

        [Test]
        public void TheTimeIsSaidAsAPersonSaysIt()
        {
            Assert.AreEqual("9:35 am", new DayClock(9.6f).Text);
            Assert.AreEqual("12:00 am", new DayClock(0f).Text);
            Assert.AreEqual("12:00 pm", new DayClock(12f).Text);
            Assert.AreEqual("1:30 pm", new DayClock(13.5f).Text);
            Assert.AreEqual("11:55 pm", new DayClock(23.99f).Text);
        }

        [Test]
        public void TheSunRisesInTheEastStandsHighInTheSouthAtNoonAndSetsInTheWest()
        {
            Vector3 morning = SunAndMoon.SunAt(8f);
            Vector3 noon = SunAndMoon.SunAt(SunAndMoon.SolarNoon);
            Vector3 evening = SunAndMoon.SunAt(17f);
            Assert.Greater(morning.X, 0.5f, "in the east in the morning");
            Assert.Less(evening.X, -0.5f, "in the west in the evening");
            Assert.Less(noon.Z, 0f, "to the south at noon, in this season");
            Assert.AreEqual(
                90f - (SunAndMoon.Latitude - SunAndMoon.SunSouth),
                SunAndMoon.Elevation(SunAndMoon.SolarNoon),
                0.05f,
                "as high as the latitude allows"
            );
            Assert.Less(SunAndMoon.Elevation(0.35f), -60f, "far below at midnight");
            Assert.AreEqual(1f, morning.Length(), 0.0001f);
        }

        [Test]
        public void TheDayIsAsLongAsADayNearTheEquatorIs()
        {
            float rises = 0f;
            float sets = 0f;
            for (float hour = 0.01f; hour < 24f; hour += 0.01f)
            {
                bool wasUp = SunAndMoon.Elevation(hour - 0.01f) > 0f;
                bool isUp = SunAndMoon.Elevation(hour) > 0f;
                if (!wasUp && isUp)
                {
                    rises = hour;
                }

                if (wasUp && !isUp)
                {
                    sets = hour;
                }
            }

            Assert.That(sets - rises, Is.InRange(11.3f, 12.3f), "hours of daylight");
            Assert.That(rises, Is.InRange(6f, 7f));
        }

        [Test]
        public void TheMoonIsUpWhenTheSunIsDown()
        {
            Assert.Greater(SunAndMoon.MoonAt(0.5f).Y, 0.3f, "a moon to see by at midnight");
            Assert.IsTrue(new DayClock(22f).IsNight);
            Assert.IsFalse(new DayClock(12f).IsNight);
        }

        static void Pass(DayClock clock, float seconds)
        {
            const float step = 0.05f;
            for (float time = 0f; time < seconds; time += step)
            {
                clock.Step(step);
            }
        }
    }
}
