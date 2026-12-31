using System;
using Idukki.Rules.Water;
using NUnit.Framework;

namespace Idukki.Tests
{
    /// <summary>Where the crocodiles are (Rules/Water/CrocodileWaters).</summary>
    public sealed class CrocodileWatersTests
    {
        [Test]
        public void TheSameBayHasItsCrocodileEveryTime()
        {
            for (int x = -4; x < 4; x++)
            {
                Random once = CrocodileWaters.DiceOf(x, 3);
                Random again = CrocodileWaters.DiceOf(x, 3);
                Assert.AreEqual(CrocodileWaters.HasOne(once), CrocodileWaters.HasOne(again));
                Assert.AreEqual(CrocodileWaters.PlaceIn(x, once), CrocodileWaters.PlaceIn(x, again));
            }
        }

        [Test]
        public void AboutHalfTheSquaresHaveOneAndItsPlaceLiesInItsSquare()
        {
            int have = 0;
            for (int x = -20; x < 20; x++)
            {
                for (int z = -20; z < 20; z++)
                {
                    Random dice = CrocodileWaters.DiceOf(x, z);
                    if (CrocodileWaters.HasOne(dice))
                    {
                        have++;
                    }

                    Assert.AreEqual(x, CrocodileWaters.SquareOf(CrocodileWaters.PlaceIn(x, dice)));
                }
            }

            Assert.That(have, Is.InRange(640, 960), "of 1600");
        }

        [Test]
        public void ItLiesInWaterItCanHideInAndNeverBesideHim()
        {
            Assert.IsTrue(CrocodileWaters.Suits(2f, 80f));
            Assert.IsFalse(CrocodileWaters.Suits(0.5f, 80f), "too shallow");
            Assert.IsFalse(CrocodileWaters.Suits(9f, 80f), "too deep");
            Assert.IsFalse(CrocodileWaters.Suits(2f, 10f), "beside him");
        }

        [Test]
        public void ItStaysUntilHeIsFurtherOffThanWhereItAppeared()
        {
            Assert.IsTrue(CrocodileWaters.TooFarToSay(250f));
            Assert.IsFalse(CrocodileWaters.Left(250f), "it does not come and go at one line");
            Assert.IsTrue(CrocodileWaters.Left(340f));
        }

        [Test]
        public void TheFishFearAManOnlyWhenHeIsInTheWater()
        {
            Assert.IsFalse(CrocodileWaters.FishFear(0.2f, out _));
            Assert.IsTrue(CrocodileWaters.FishFear(1.6f, out float height));
            Assert.AreEqual(0.8f, height, 1e-4f);
        }
    }
}
