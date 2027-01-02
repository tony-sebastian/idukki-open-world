using NUnit.Framework;
using OpenWorld.Rules.Look;

namespace OpenWorld.Tests
{
    /// <summary>Where the player looks while he drives (Rules/Look/EyesOnTheRoad).</summary>
    public sealed class EyesOnTheRoadTests
    {
        const float Dt = 1f / 60f;

        static void LeftAlone(EyesOnTheRoad eyes, float seconds, float kmh)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                eyes.Hand(0f, 0f, Dt);
                eyes.GoRound(0f, 0f, kmh, Dt);
                eyes.TurnTheHead(0f, 0f, Dt);
            }
        }

        static EyesOnTheRoad TurnedAside()
        {
            var eyes = new EyesOnTheRoad();
            eyes.Hand(70f, 0f, Dt);
            eyes.GoRound(70f, 0f, 0f, Dt);
            eyes.TurnTheHead(70f, 0f, Dt);
            return eyes;
        }

        [Test]
        public void LeftAloneAtSpeedItSettlesBehindTheVehicleButNotAtOnce()
        {
            EyesOnTheRoad eyes = TurnedAside();
            Assert.IsTrue(eyes.Looking);
            Assert.AreEqual(0f, eyes.IntoTheRoad, "looking aside, not into the road");
            LeftAlone(eyes, 2f, 40f);
            Assert.AreEqual(70f, eyes.OrbitYaw, 1e-3f);
            LeftAlone(eyes, 3f, 40f);
            Assert.Less(eyes.OrbitYaw, 2f);
            Assert.Greater(eyes.IntoTheRoad, 0.9f);
        }

        [Test]
        public void StandingTheViewStaysWhereItWasPutAndOnlyTheHeadComesBack()
        {
            EyesOnTheRoad eyes = TurnedAside();
            LeftAlone(eyes, 6f, 0f);
            Assert.AreEqual(70f, eyes.OrbitYaw, 1e-3f);
            Assert.Less(eyes.HeadYaw, 1f);
        }

        [Test]
        public void RoundAndRoundButNeverUnderTheGroundAndNoHeadTurnsRound()
        {
            var eyes = new EyesOnTheRoad();
            for (int i = 0; i < 50; i++)
            {
                eyes.Hand(30f, 30f, Dt);
                eyes.GoRound(30f, 30f, 0f, Dt);
                eyes.TurnTheHead(30f, 30f, Dt);
                Assert.That(eyes.OrbitYaw, Is.InRange(-180f, 180f));
            }

            Assert.AreEqual(-8f, eyes.OrbitPitch);
            Assert.AreEqual(120f, eyes.HeadYaw);
            Assert.AreEqual(-35f, eyes.HeadPitch);
        }
    }
}
