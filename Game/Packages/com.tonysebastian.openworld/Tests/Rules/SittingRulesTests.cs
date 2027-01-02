using NUnit.Framework;
using OpenWorld.Rules.People;

namespace OpenWorld.Tests.Editor
{
    /// <summary>Sitting on a bench at any size: code tests, no engine.</summary>
    public sealed class SittingRulesTests
    {
        [Test]
        public void WhateverHisSizeHeSitsOnTheSeatNotOverItOrInIt()
        {
            foreach (float size in new[] { 0.85f, 0.896f, 0.94f, 1f, 1.04f, 1.1f })
            {
                float hips = Sitting.HipsOverSeat(size);
                Assert.That(hips, Is.InRange(0.03f, 0.20f), $"size {size}: the hip bone over the seat, as the play test asks");
                float underside = Sitting.FeetUnderSeat(size) + hips - Sitting.HipsOverFeet * size;
                Assert.AreEqual(0f, underside, 0.0001f, $"size {size}: feet, hips and seat agree");
            }
        }

        [Test]
        public void ATallMansFeetBelongLowerUnderTheSeatThanAShortMans()
        {
            Assert.Greater(Sitting.FeetUnderSeat(1.04f), Sitting.FeetUnderSeat(0.9f) + 0.05f);
            Assert.AreEqual(0.39f, Sitting.FeetUnderSeat(0.965f), 0.001f, "the one size for which everybody was sat before");
        }
    }
}
