using NUnit.Framework;
using OpenWorld.Rules.Vehicles;

namespace OpenWorld.Tests
{
    public sealed class HearingTests
    {
        [Test]
        public void AVehicleNearByIsHeardAsItIsAndOneBeyondItsReachNotAtAll()
        {
            Assert.AreEqual(1f, Hearing.Share(0f, 260f));
            Assert.AreEqual(1f, Hearing.Share(80f, 260f));
            Assert.AreEqual(0f, Hearing.Share(260f, 260f));
            Assert.AreEqual(0f, Hearing.Share(2000f, 260f));
        }

        [Test]
        public void ItFadesWithoutAStep()
        {
            float before = 1f;
            for (float metres = 0f; metres <= 300f; metres += 1f)
            {
                float now = Hearing.Share(metres, 260f);
                Assert.LessOrEqual(now, before, $"louder at {metres} m");
                Assert.Less(before - now, 0.02f, $"a step at {metres} m");
                before = now;
            }
        }

        [Test]
        public void APhoneMakesTheSoundOfOnlyWhatIsNear()
        {
            Assert.AreEqual(Hearing.OnAPhone, Hearing.Reach(260f, true));
            Assert.AreEqual(260f, Hearing.Reach(260f, false));
            Assert.AreEqual(50f, Hearing.Reach(50f, true));
        }
    }
}
