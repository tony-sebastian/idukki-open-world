using NUnit.Framework;
using OpenWorld.Rules.Vehicles;

namespace OpenWorld.Tests.Editor
{
    /// <summary>The low range a driver takes when he stands against a ledge: code tests, no engine.</summary>
    public sealed class LowRangeLeverRulesTests
    {
        const float Dt = 0.02f;

        static float After(LowRangeLever lever, float seconds, float pedal, float speed, float slip = 0f, bool braked = false)
        {
            float taken = lever.Taken;
            for (float t = 0f; t < seconds; t += Dt)
            {
                taken = lever.Step(Dt, pedal, speed, slip, braked);
            }

            return taken;
        }

        [Test]
        public void StandingWithThePedalDownAndTheWheelsGrippingHeTakesLowRange()
        {
            var lever = new LowRangeLever();
            Assert.AreEqual(
                0f,
                After(lever, LowRangeLever.WaitsFor * 0.8f, 1f, 0.05f),
                "not at once: a pause on the way off the line is not a ledge"
            );
            Assert.AreEqual(
                1f,
                After(lever, LowRangeLever.WaitsFor + LowRangeLever.TakesToMove, 1f, 0.05f),
                0.001f,
                "he stands, he pulls the lever"
            );
        }

        [Test]
        public void HeKeepsItOverTheLedgeAndLetsItGoWhenHeIsMoving()
        {
            var lever = new LowRangeLever();
            After(lever, 2f, 1f, 0.05f);
            Assert.AreEqual(1f, After(lever, 2f, 1f, 1.2f), 0.001f, "crawling over it, the lever stays in");
            Assert.AreEqual(
                0f,
                After(lever, LowRangeLever.TakesToMove + 0.1f, 1f, LowRangeLever.LetsGoAbove + 0.5f),
                0.001f,
                "moving again, he lets it go"
            );
        }

        [Test]
        public void LiftingThePedalLetsItGo()
        {
            var lever = new LowRangeLever();
            After(lever, 2f, 1f, 0.05f);
            Assert.AreEqual(0f, After(lever, LowRangeLever.TakesToMove + 0.1f, 0f, 0.05f), 0.001f);
        }

        [Test]
        public void SpinningWheelsABrakeOrALightFootAreNotAReasonForIt()
        {
            Assert.AreEqual(0f, After(new LowRangeLever(), 3f, 1f, 0.05f, slip: 0.9f), "spinning wheels want less pull, not more");
            Assert.AreEqual(0f, After(new LowRangeLever(), 3f, 1f, 0.05f, braked: true), "he is holding it on the hand brake");
            Assert.AreEqual(0f, After(new LowRangeLever(), 3f, 0.3f, 0.05f), "he is not trying");
            Assert.AreEqual(0f, After(new LowRangeLever(), 3f, 1f, 3f), "he is not standing");
        }

        [Test]
        public void TheLeverGivesFirstGearItsWholeLowRangeFromRestAndNothingAtSpeed()
        {
            foreach (VehicleSpec spec in new[] { VehicleSpec.MahindraMajor(), VehicleSpec.BajajRE(), VehicleSpec.Bus() })
            {
                Assert.AreEqual(
                    1f,
                    spec.CrawlWith(0f, 0f, 0f),
                    0.001f,
                    spec.Name + ": on the level, without the lever, first gear is first gear"
                );
                Assert.AreEqual(spec.LowRange, spec.CrawlWith(0f, 0f, 1f), 0.001f, spec.Name + ": with it, the whole low range");
                Assert.AreEqual(1f, spec.CrawlWith(spec.CrawlKmh / 3.6f, 0f, 1f), 0.001f, spec.Name + ": and none of it at speed");
                Assert.AreEqual(
                    spec.Crawl(0.5f, 0.2f * spec.MassKg * 9.81f),
                    spec.CrawlWith(0.5f, 0.2f * spec.MassKg * 9.81f, 0f),
                    0.0001f,
                    spec.Name + ": without the lever nothing changes"
                );
            }
        }
    }
}
