using System;
using NUnit.Framework;
using OpenWorld.Rules.World;

namespace OpenWorld.Tests.Editor
{
    /// <summary>The course of the weather, lightning, and what rain and cloud do: code tests, no engine.</summary>
    public sealed class WeatherRulesTests
    {
        const float Dt = 0.1f;

        static void Run(WeatherCourse course, float seconds)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                course.Step(Dt);
            }
        }

        [Test]
        public void TheRoadDriesFirstAndThePuddlesLast()
        {
            var course = new WeatherCourse(1f);
            course.Set(WeatherKind.Rain, false, true, 0f);
            Run(course, 60f);
            Assert.Less(course.Pools, course.Wet, "the ground is wet before water stands on it");
            Run(course, 240f);
            Assert.AreEqual(1f, course.Pools, 1e-3f, "after some minutes of rain they are full");
            course.Set(WeatherKind.Clear, false, true, 0f);
            Run(course, WeatherCourse.GoesOver + WeatherCourse.DryIn);
            Assert.AreEqual(0f, course.Wet, 1e-3f, "the road is dry");
            Assert.Greater(course.Pools, 0.4f, "and the puddles stand in it");
            Run(course, WeatherCourse.PoolsDryIn);
            Assert.AreEqual(0f, course.Pools, 1e-3f);
        }

        [Test]
        public void TheMapOfRoofsIsNailedToTheWorldAndHasHimInTheMiddle()
        {
            float begins = RoofMap.Begins(100f);
            Assert.AreEqual(begins, RoofMap.Begins(100.15f), 1e-4f, "a small step does not shift it");
            Assert.AreEqual(100f, begins + RoofMap.Wide / 2f, RoofMap.Square);
            Assert.AreEqual(-100.1f, RoofMap.Begins(-100.1f) + RoofMap.Wide / 2f, RoofMap.Square, "south and west of nought too");
            Assert.AreEqual(RoofMap.Square, RoofMap.Middle(begins, 5) - RoofMap.Middle(begins, 4), 1e-4f);
            Assert.IsFalse(RoofMap.IsStale(1f, 1f));
            Assert.IsTrue(RoofMap.IsStale(8f, 0f), "he has walked on");
            Assert.IsTrue(RoofMap.IsStale(0f, 5f), "a jeep may have driven off");
            Assert.AreEqual(RoofMap.Side, RoofMap.RowsToRead(0.5f));
            Assert.Less(RoofMap.RowsToRead(1f / 30f), RoofMap.Side / 4, "the work is spread over some pictures");
            Assert.IsTrue(RoofMap.KeepsRainOff(false, 0f), "a roof, or a jeep that stands");
            Assert.IsFalse(RoofMap.KeepsRainOff(false, 6f), "not one that drives by");
            Assert.IsFalse(RoofMap.KeepsRainOff(true, 0f), "nor a tree");
        }

        [Test]
        public void ItIsDryUnderAParkedAutoWhereverItStandsInTheNet()
        {
            const float half = 0.61f; // its hood is 1.22 m wide and 1.66 m high
            for (float at = 0f; at < RoofMap.Square; at += 0.05f)
            {
                float Kept(int square) => Math.Abs(RoofMap.Middle(0f, square) - 3f - at) < half ? 1.66f : 0f;
                float Dry(float aside)
                {
                    float place = (3f + at + aside) / RoofMap.Square - 0.5f; // as the graphics card reads between two squares
                    int west = (int)Math.Floor(place);
                    return RoofMap.Dry(Kept(west) + (Kept(west + 1) - Kept(west)) * (place - west));
                }

                Assert.Greater(Dry(0f), 0.95f, $"under its middle, {at} m along");
                Assert.Greater(Dry(0.3f), 0.5f, $"under its right side, {at} m along");
                Assert.Greater(Dry(-0.3f), 0.5f, $"under its left side, {at} m along");
                Assert.Less(Dry(1.25f), 0.05f, $"and wet beside it, {at} m along");
            }
        }

        [Test]
        public void ItCloudsOverBeforeItRainsAndADownpourThinsOutBeforeItStops()
        {
            foreach (float roll in new[] { 0.01f, 0.3f, 0.6f, 0.99f })
            {
                Assert.AreNotEqual(WeatherKind.Rain, WeatherCourse.After(WeatherKind.Clear, roll), "never rain out of a clear sky");
                Assert.AreNotEqual(WeatherKind.Downpour, WeatherCourse.After(WeatherKind.Clear, roll));
                Assert.AreNotEqual(WeatherKind.Downpour, WeatherCourse.After(WeatherKind.Cloudy, roll), "a downpour comes out of rain");
                Assert.AreNotEqual(WeatherKind.Clear, WeatherCourse.After(WeatherKind.Downpour, roll), "and does not stop at once");
                foreach (WeatherKind kind in System.Enum.GetValues(typeof(WeatherKind)))
                {
                    Assert.AreNotEqual(kind, WeatherCourse.After(kind, roll), "the weather that follows is another weather");
                }
            }
            Assert.AreEqual(WeatherKind.Cloudy, WeatherCourse.After(WeatherKind.Clear, 0.5f));
            Assert.AreEqual(WeatherKind.Mist, WeatherCourse.After(WeatherKind.Clear, 0.9f));
            Assert.AreEqual(WeatherKind.Rain, WeatherCourse.After(WeatherKind.Downpour, 0.5f));
        }

        [Test]
        public void OneWeatherGoesOverIntoTheNextInUnderAMinuteAndTheCloudComesBeforeTheRain()
        {
            var course = new WeatherCourse(10f);
            course.Set(WeatherKind.Rain, false, true, 0.5f);
            Assert.AreEqual(0f, course.Air.Rain, "not at once");
            Run(course, WeatherCourse.GoesOver * 0.4f);
            Assert.Greater(course.Air.Cloud, 0.2f, "cloud first");
            Assert.AreEqual(0f, course.Air.Rain, 0.001f, "no rain yet");
            Run(course, WeatherCourse.GoesOver * 0.7f);
            Air full = WeatherCourse.FullyThere(WeatherKind.Rain);
            Assert.AreEqual(full.Rain, course.Air.Rain, 0.001f);
            Assert.AreEqual(full.Cloud, course.Air.Cloud, 0.001f);
            Assert.AreEqual(full.Mist, course.Air.Mist, 0.001f);

            course.Set(WeatherKind.Cloudy, false, true, 0.5f);
            Run(course, WeatherCourse.GoesOver * 0.75f);
            Assert.Less(course.Air.Rain, 0.02f, "the rain stops");
            Assert.Greater(course.Air.Cloud, 0.8f, "while the cloud is still there");
        }

        [Test]
        public void TheGroundTakesAMinuteToGetWetAndLongerToDryAndAWetRoadHoldsLess()
        {
            var course = new WeatherCourse(10f);
            Assert.AreEqual(1f, course.Hold, "dry: all its hold");
            course.Set(WeatherKind.Rain, true, true, 0.5f);
            Assert.AreEqual(1f, course.Wet, "set at once, it is wet at once");
            Assert.AreEqual(1f - WeatherCourse.LessHoldWhenWet, course.Hold, 0.0001f);

            course.Set(WeatherKind.Clear, true, true, 0.5f);
            Assert.AreEqual(0f, course.Wet);
            course.Set(WeatherKind.Rain, false, true, 0.5f);
            Run(course, WeatherCourse.GoesOver);
            float wetAfterItCame = course.Wet;
            Assert.Greater(wetAfterItCame, 0.05f);
            Assert.Less(wetAfterItCame, 1f, "not wet through the moment it rains");
            Run(course, WeatherCourse.WetIn);
            Assert.AreEqual(1f, course.Wet, "wet through within a minute of steady rain");

            course.Set(WeatherKind.Clear, false, true, 0.5f);
            Run(course, WeatherCourse.GoesOver + WeatherCourse.DryIn * 0.5f);
            Assert.Greater(course.Wet, 0.2f, "still drying");
            Run(course, WeatherCourse.DryIn);
            Assert.AreEqual(0f, course.Wet, "dry in the end");
        }

        [Test]
        public void EachWeatherLastsItsTimeUnlessItIsHeld()
        {
            var course = new WeatherCourse(1f);
            Assert.IsFalse(course.Due(59f));
            Assert.IsTrue(course.Due(2f), "the first clear spell is over");
            course.Set(WeatherKind.Downpour, false, false, 0f);
            Assert.IsFalse(course.Due(59f), "a downpour lasts a minute at least");
            Assert.IsTrue(course.Due(2f));
            course.Set(WeatherKind.Downpour, false, false, 1f);
            Assert.IsFalse(course.Due(359f), "and six at most");
            Assert.IsTrue(course.Due(2f));
            course.Set(WeatherKind.Mist, false, true, 0f);
            Assert.IsFalse(course.Due(100000f), "held, it stays, and its time does not run");
            course.Release();
            Assert.IsFalse(course.Due(179f), "let go, it still has the three minutes mist lasts at least");
            Assert.IsTrue(course.Due(2f), "and then moves on");
        }

        [Test]
        public void ItBlowsHardestInADownpourAndIsStillInThickMist()
        {
            var course = new WeatherCourse(10f);
            float fair = course.Wind;
            course.Set(WeatherKind.Mist, true, true, 0.5f);
            float mist = course.Wind;
            course.Set(WeatherKind.Downpour, true, true, 0.5f);
            float downpour = course.Wind;
            Assert.AreEqual(0.85f, fair, 0.001f);
            Assert.Less(mist, fair * 0.6f, "mist lies still");
            Assert.Greater(downpour, fair * 2f, "a downpour comes with wind");
        }

        [Test]
        public void LightningComesOnlyUnderDarkCloudAndThunderFollowsIt()
        {
            var storm = new Lightning();
            Assert.IsFalse(storm.Due(100f, Lightning.DarkEnough - 0.1f), "not under light cloud");
            Assert.IsTrue(storm.Due(Dt, 0.8f), "the first one at once");
            storm.Strike(0f, 1f, 0f);
            Assert.AreEqual(1f, storm.Flash);
            Assert.Greater(storm.Flicker(0.3f), 0.15f);
            Assert.IsFalse(storm.Step(1f), "light is faster than sound");
            Assert.AreEqual(0f, storm.Flash, "the flash is over in a quarter of a second");
            Assert.AreEqual(0f, storm.Flicker(0.3f));
            Assert.IsTrue(storm.Step(0.3f), "thunder, 1.2 seconds after at the nearest");
            Assert.IsFalse(storm.Step(10f), "once");
            Assert.IsFalse(storm.Due(13f, 0.8f), "the next one not before 14 seconds");
            Assert.IsTrue(storm.Due(1.5f, 0.8f));
        }

        [Test]
        public void RainIsHeardByHowHardItFallsAndDulledUnderARoof()
        {
            Assert.AreEqual(0f, RainFall.LightSound(0f, 0f));
            Assert.AreEqual(0f, RainFall.HeavySound(0.3f, 0f), "light rain has no roar");
            Assert.Greater(RainFall.LightSound(0.4f, 0f), RainFall.LightSound(1f, 0f), "the patter gives way to the roar");
            Assert.Greater(RainFall.HeavySound(1f, 0f), 0.9f);
            Assert.Less(RainFall.HeavySound(1f, 1f), RainFall.HeavySound(1f, 0f), "dulled under a roof");
            Assert.AreEqual(0f, RainFall.RoofSound(1f, 0f), "no roof, no drumming on it");
            Assert.Greater(RainFall.RoofSound(1f, 1f), 0.7f);
            Assert.Greater(RainFall.Speed(1f), RainFall.Speed(0.2f), "heavy drops fall faster");
            Assert.Less(RainFall.Share(1f, 0), RainFall.Share(1f, 3), "fewer drops are drawn on the lowest graphics level");
            Assert.AreEqual(1f, RainFall.Share(1f, 3));
            Assert.AreEqual(3, RainFall.Splashes(0.9f));
            Assert.AreEqual(1, RainFall.Splashes(0.3f));
        }

        [Test]
        public void CloudTakesLightAwayAndNeverAddsAny()
        {
            Assert.AreEqual(1f, Overcast.Sun(0f, 0f), "a clear day keeps all its sun");
            Assert.AreEqual(1f, Overcast.Shadow(0f));
            Assert.AreEqual(1f, Overcast.Reflections(0f, 0f));
            Assert.Less(Overcast.Sun(1f, 0.8f), Overcast.Sun(1f, 0.2f), "darker cloud, less sun");
            Assert.Less(Overcast.Sun(1f, 0f), 0.5f);
            Assert.Less(Overcast.Shadow(1f), 0.5f, "under cloud shadows are faint");
            Assert.Less(Overcast.SkyLight(1f), 1f);
            Assert.Less(Overcast.HazeLight(1f), 0.5f);
            Assert.AreEqual(0f, Overcast.EyesOpen(0f, 0f, 1f), "on a fair day the picture is as it was made");
            Assert.That(Overcast.EyesOpen(1f, 1f, 1f), Is.InRange(0.8f, 1.5f), "in a downpour by day his eyes open");
            Assert.That(
                Overcast.EyesOpen(1f, 1f, 0.1f),
                Is.InRange(0.7f, 1.1f),
                "at night without a moon they find the road, and make no day of it"
            );
            Assert.That(Overcast.EyesOpen(0f, 0f, 0.1f), Is.InRange(0.3f, 0.7f), "on a clear night the moon helps them");
            Assert.IsFalse(Mirroring.OnTheRoads(0f), "a dry road mirrors nothing");
            Assert.IsTrue(Mirroring.OnTheRoads(1f), "a wet one what stands by it");
        }

        [Test]
        public void AFairDaysColoursAreLeftAsTheyAre()
        {
            var colour = new System.Numerics.Vector3(0.4f, 0.55f, 0.8f);
            Assert.AreEqual(colour, Overcast.SunColour(colour, 0f));
            Assert.AreEqual(colour, Overcast.SkyColour(colour, 1.15f, 0f, 0f, 0f));
            Assert.AreEqual(colour, Overcast.HazeColour(colour, 0f, 0f, 1f, 0f));
        }

        [Test]
        public void CloudTakesTheBlueOutOfTheSkyAndAFlashLightsIt()
        {
            var blue = new System.Numerics.Vector3(0.2f, 0.4f, 0.9f);
            System.Numerics.Vector3 dull = Overcast.SkyColour(blue, 1f, 1f, 0f, 0f);
            Assert.Less(dull.Z / dull.X, 1.2f, "hardly blue");
            Assert.Greater(Overcast.SkyColour(blue, 1f, 1f, 1f, 1f).X, Overcast.SkyColour(blue, 1f, 1f, 1f, 0f).X + 0.3f);
        }
    }
}
