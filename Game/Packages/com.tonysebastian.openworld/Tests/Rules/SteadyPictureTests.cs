using NUnit.Framework;
using OpenWorld.Rules.Picture;

namespace OpenWorld.Tests.Editor
{
    /// <summary>Fewer points for a moment rather than every second picture lost (P-0115). Code tests, no engine.</summary>
    public sealed class SteadyPictureTests
    {
        // The chip takes so many milliseconds for all the points; with fewer lines it takes less, by their square.
        static void Run(SteadyPicture steady, float seconds, float chip)
        {
            for (float t = 0f; t < seconds; t += 0.033f)
            {
                steady.Drawn(0.033f, chip * steady.Sharpness * steady.Sharpness, true);
            }
        }

        [Test]
        public void WhenTheChipRunsOutOfTimeItIsInTimeAgainWithinASecond()
        {
            var steady = new SteadyPicture();
            Run(steady, 1.2f, 42f);
            Assert.LessOrEqual(42f * steady.Sharpness * steady.Sharpness, SteadyPicture.Budget);
            Assert.GreaterOrEqual(steady.Sharpness, 0.75f, "and no softer than it has to be");
        }

        [Test]
        public void ItDoesNotGoUpAndDownForEver()
        {
            var steady = new SteadyPicture();
            Run(steady, 5f, 40f);
            float had = steady.Sharpness;
            int changes = 0;
            for (float t = 0f; t < 30f; t += 0.033f)
            {
                changes += steady.Drawn(0.033f, 40f * steady.Sharpness * steady.Sharpness, true) ? 1 : 0;
            }

            Assert.Zero(changes, $"steady at {had}");
        }

        [Test]
        public void WithTimeToSpareAllPointsComeBack()
        {
            var steady = new SteadyPicture();
            Run(steady, 2f, 50f);
            Assert.Less(steady.Sharpness, 0.85f);
            Run(steady, 30f, 20f);
            Assert.AreEqual(1f, steady.Sharpness, 0.001f);
        }

        [Test]
        public void ItNeverGoesBelowWhatOneSeesAndDoesNothingWhereTheChipDoesNotTell()
        {
            var steady = new SteadyPicture();
            Run(steady, 10f, 300f);
            Assert.AreEqual(SteadyPicture.Least, steady.Sharpness, 0.001f);
            var silent = new SteadyPicture();
            Run(silent, 10f, 0f);
            Assert.AreEqual(1f, silent.Sharpness);
        }
    }
}
