using System.Numerics;
using NUnit.Framework;
using OpenWorld.Rules.World;

namespace OpenWorld.Tests.Editor
{
    /// <summary>The light of each hour by the height of the sun: code tests, no engine.</summary>
    public sealed class HourLightRulesTests
    {
        static readonly Vector3 NoonSky = new Vector3(0.9f, 0.92f, 0.95f);
        static readonly Vector3 NoonSun = new Vector3(1f, 0.97f, 0.90f);

        [Test]
        public void WhileTheSunIsHighTheLightIsTheScenesOwnAndTheNightIsFarDarker()
        {
            Assert.AreEqual(NoonSky, HourLight.Sky(40f, NoonSky), "high sun: the scene as it was lit");
            Assert.AreEqual(NoonSun, HourLight.SunColour(60f, NoonSun));
            float night = HourLight.Brightness(HourLight.Sky(-18f, NoonSky));
            float dusk = HourLight.Brightness(HourLight.Sky(0f, NoonSky));
            float day = HourLight.Brightness(HourLight.Sky(40f, NoonSky));
            Assert.Less(night, dusk * 0.8f);
            Assert.Less(dusk, day * 0.5f);
            Assert.AreEqual(1f, HourLight.Level(HourLight.Sky(40f, NoonSky), NoonSky), 0.0001f);
            Assert.Less(HourLight.Level(HourLight.Sky(-18f, NoonSky), NoonSky), 0.30f, "a night, though one can see in it");
        }

        [Test]
        public void TheLightChangesWithoutAJumpFromMidnightToNoon()
        {
            for (float height = -25f; height < 45f; height += 0.1f)
            {
                Vector3 step = HourLight.Sky(height + 0.1f, NoonSky) - HourLight.Sky(height, NoonSky);
                Assert.Less(step.Length(), 0.02f, $"the sky at {height:0.0} degrees");
                Vector3 haze = HourLight.Haze(height + 0.1f, NoonSky) - HourLight.Haze(height, NoonSky);
                Assert.Less(haze.Length(), 0.02f, $"the haze at {height:0.0} degrees");
                Assert.Less(
                    System.Math.Abs(HourLight.SunStrength(height + 0.1f) - HourLight.SunStrength(height)),
                    0.08f,
                    $"the sun's strength at {height:0.0} degrees"
                );
            }
        }

        [Test]
        public void ALowSunIsRedAndWeakAndBelowTheHorizonTheMoonTakesOver()
        {
            Vector3 low = HourLight.SunColour(0f, NoonSun);
            Assert.Greater(low.X, low.Z * 4f, "red at the horizon");
            Assert.AreEqual(1f, HourLight.SunStrength(35f), 0.0001f);
            Assert.Less(HourLight.SunStrength(3f), 0.6f);
            Assert.AreEqual(0f, HourLight.SunStrength(-2f));
            Assert.IsFalse(HourLight.ByMoon(-2f));
            Assert.IsTrue(HourLight.ByMoon(-3f));
            Assert.AreEqual(0f, HourLight.MoonStrength(-2.5f, 1f), "it comes in gently");
            Assert.AreEqual(HourLight.FullMoon, HourLight.MoonStrength(-12f, 0.5f), 0.0001f);
            Assert.That(HourLight.FullMoon, Is.InRange(0.3f, 0.5f), "a night one can see in, and still a night (P-0117)");
            Assert.AreEqual(0f, HourLight.MoonStrength(-12f, 0f), "no light from a moon that is down");
        }

        [Test]
        public void LampsStarsAndThePaintedSkyComeWithTheDark()
        {
            Assert.AreEqual(0f, HourLight.Dark(10f, 0f), "no lamps by day");
            Assert.AreEqual(1f, HourLight.Dark(-10f, 0f));
            Assert.AreEqual(0.55f, HourLight.Dark(20f, 1f), 0.0001f, "dark cloud brings them on early, half way");
            Assert.AreEqual(0f, HourLight.Stars(0f));
            Assert.AreEqual(1f, HourLight.Stars(-16f));
            Assert.AreEqual(1f, HourLight.Photograph(40f), "the photograph of a forenoon while the sun is high");
            Assert.AreEqual(0f, HourLight.Photograph(20f), "painted when it is low");
            Assert.AreEqual(0f, HourLight.MoonShows(5f));
            Assert.AreEqual(1f, HourLight.MoonShows(-8f));
            Assert.Greater(HourLight.SkyBrightness(40f), HourLight.SkyBrightness(0f));
            Assert.Greater(
                HourLight.Brightness(HourLight.Glow(0f)),
                HourLight.Brightness(HourLight.Glow(35f)),
                "the glow round the sun belongs to dawn and dusk"
            );
            Assert.Greater(HourLight.Zenith(35f).Z, HourLight.Zenith(-18f).Z * 20f, "a blue sky by day, near black at night");
        }

        [Test]
        public void TheHillsBreatheOutInTheMorningAndTheSunGoesBehindThem()
        {
            Assert.AreEqual(1f, HourLight.MorningMist(12f), "clear at noon");
            Assert.AreEqual(1f, HourLight.MorningMist(2f));
            Assert.Greater(HourLight.MorningMist(6.6f), 2.2f, "thick at sunrise");
            Assert.AreEqual(1f, HourLight.Reaches(30f, 5f), "the sun stands clear of the ridge");
            Assert.AreEqual(0.38f, HourLight.Reaches(6f, 12f), 0.0001f, "behind the ridge: what farther slopes throw back");
            Assert.AreEqual(1f, HourLight.Reaches(-10f, 12f), "the moon's light is not taken away by it");
        }

        [Test]
        public void TheLightOnCloudsAndFarHillsFadesWithTheSunAndTheStarsTurn()
        {
            Vector4 noon = HourLight.Lit(40f);
            Assert.AreEqual(1f, noon.W, 0.0001f);
            Assert.AreEqual(0.97f, noon.Y, 0.0001f);
            Vector4 night = HourLight.Lit(-12f);
            Assert.AreEqual(0.035f, night.W, 0.0001f, "only a little of the moon's");
            Assert.Greater(night.Z, night.X, "and it is blue");
            Assert.AreEqual(0f, HourLight.StarsTurned(9.6), 0.0001f);
            Assert.AreEqual(35f, HourLight.StarsTurned(19.6), 0.001f, "three and a half degrees an hour");
        }
    }
}
