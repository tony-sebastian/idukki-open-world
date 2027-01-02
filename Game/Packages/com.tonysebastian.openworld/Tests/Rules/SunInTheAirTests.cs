using NUnit.Framework;
using OpenWorld.Rules.World;

namespace OpenWorld.Tests
{
    /// <summary>When sunbeams are seen in the air (Rules/World/SunInTheAir).</summary>
    public sealed class SunInTheAirTests
    {
        static readonly Air Clear = new Air(0f, 0f, 0f, 0f);

        [Test]
        public void NoneAtNight()
        {
            Assert.AreEqual(0f, SunInTheAir.Strength(-0.2f, Clear, 0f));
            Assert.AreEqual(0f, SunInTheAir.Strength(0f, new Air(0f, 0f, 2f, 0f), 1f));
        }

        [Test]
        public void MoreWithTheSunLowInHazeAndAfterRain()
        {
            float noon = SunInTheAir.Strength(0.95f, Clear, 0f);
            Assert.That(noon, Is.InRange(0.001f, 0.08f), "hardly any at a clear noon");
            Assert.Greater(SunInTheAir.Strength(0.2f, Clear, 0f), noon * 2f, "a low sun");
            Assert.Greater(SunInTheAir.Strength(0.95f, new Air(0f, 0f, 1.5f, 0f), 0f), noon * 2f, "haze");
            Assert.Greater(SunInTheAir.Strength(0.95f, Clear, 1f), noon, "after rain");
        }

        [Test]
        public void HardlyAnyUnderCloudAndNeverABlindingWhite()
        {
            Assert.Less(SunInTheAir.Strength(0.3f, new Air(1f, 1f, 3f, 1f), 1f), 0.01f);
            Assert.LessOrEqual(SunInTheAir.Strength(0.2f, new Air(0f, 0f, 9f, 0f), 1f), 0.45f);
        }
    }
}
