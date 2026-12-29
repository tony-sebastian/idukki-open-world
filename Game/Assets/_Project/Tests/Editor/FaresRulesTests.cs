using Idukki.Rules.Work;
using NUnit.Framework;

namespace Idukki.Tests
{
    /// <summary>What work pays (Idukki.Rules.Work), tried without the engine.</summary>
    public sealed class FaresRulesTests
    {
        [Test]
        public void AShortRideCostsTheLeastFareAndALongOneSoMuchAKilometre()
        {
            Assert.AreEqual(30, Fares.ForARide(400f, false), "the least fare");
            Assert.AreEqual(30, Fares.ForARide(1500f, false), "the first kilometre and a half");
            Assert.AreEqual(45, Fares.ForARide(2500f, false), "fifteen rupees for each kilometre after it");
            Assert.AreEqual(105, Fares.ForARide(6500f, false));
        }

        [Test]
        public void AJeepCostsMoreThanAnAuto()
        {
            Assert.AreEqual(48, Fares.ForARide(1000f, true));
            Assert.Greater(Fares.ForARide(5000f, true), Fares.ForARide(5000f, false));
        }

        [Test]
        public void ASmoothRideEarnsATipAndEveryBumpCostsATenthButNeverMoreThanHalf()
        {
            Assert.AreEqual(110, Fares.PaidForARide(100, 0), "a tip of a tenth");
            Assert.AreEqual(90, Fares.PaidForARide(100, 1));
            Assert.AreEqual(70, Fares.PaidForARide(100, 3));
            Assert.AreEqual(50, Fares.PaidForARide(100, 5));
            Assert.AreEqual(50, Fares.PaidForARide(100, 20), "never under half");
        }

        [Test]
        public void ALoadPaysByTheDistanceAndAnAutoCarriesLess()
        {
            Assert.AreEqual(142, Fares.ForALoad(2000f, false));
            Assert.AreEqual(350, Fares.ForALoad(10000f, false));
            Assert.AreEqual(210, Fares.ForALoad(10000f, true), "an auto is paid six tenths");
        }

        [Test]
        public void ABrokenLoadIsPaidForByWhatArrivedWhole()
        {
            Assert.AreEqual(350, Fares.PaidForALoad(350, 1f));
            Assert.AreEqual(175, Fares.PaidForALoad(350, 0.5f));
            Assert.AreEqual(0, Fares.PaidForALoad(350, 0f));
        }
    }
}
