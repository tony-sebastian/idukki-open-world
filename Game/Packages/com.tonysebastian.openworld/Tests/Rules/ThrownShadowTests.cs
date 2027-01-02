using System.Numerics;
using NUnit.Framework;
using OpenWorld.Rules.World;

namespace OpenWorld.Tests
{
    /// <summary>Which trees throw a shadow into the picture. Code tests, no engine.</summary>
    public sealed class ThrownShadowTests
    {
        // The light goes east and down at 30 degrees: a tree of 30 metres throws one of 60 along the light, 52 over the ground.
        static readonly ThrownShadow s_morning = new ThrownShadow(new Vector3(0.866f, -0.5f, 0f));

        [Test]
        public void ATallTreeTowardsTheSunThrowsItsShadowIn()
        {
            Assert.AreEqual(60f, s_morning.Length(30f), 0.01f);
            Assert.IsTrue(s_morning.FallsWithin(new Vector3(-95f, 15f, 0f), 30f, 50f), "95 metres off, and its shadow lies 43 from him");
            Assert.IsFalse(s_morning.FallsWithin(new Vector3(95f, 15f, 0f), 30f, 50f), "on the other side it falls away from him");
            Assert.IsFalse(s_morning.FallsWithin(new Vector3(-95f, 2f, 0f), 2f, 50f), "a bush does not reach so far");
        }

        [Test]
        public void WhatStandsAmongTheShadowsAlwaysThrowsOne()
        {
            Assert.IsTrue(s_morning.FallsWithin(new Vector3(40f, 1f, 20f), 3f, 50f));
            Assert.IsTrue(new ThrownShadow(-Vector3.UnitY).FallsWithin(new Vector3(0f, 1f, 45f), 3f, 50f), "at noon as well");
        }

        [Test]
        public void TheCornersOfThePictureAreFurtherOffThanItsMiddle()
        {
            Assert.AreEqual(60f, ThrownShadow.Corner(60f, 0.01f, 1f), 0.01f);
            Assert.AreEqual(
                92.6f,
                ThrownShadow.Corner(60f, 60f, 16f / 9f),
                0.5f,
                "trees at its edge stood in the light (the first version, 2027-01-02)"
            );
        }

        [Test]
        public void AtSunsetShadowsEndSomewhere()
        {
            Assert.AreEqual(ThrownShadow.Longest, new ThrownShadow(Vector3.UnitX).Length(20f));
            Assert.AreEqual(
                ThrownShadow.Longest,
                new ThrownShadow(new Vector3(0.99f, 0.1f, 0f)).Length(20f),
                "and the light from below is no trouble"
            );
        }
    }
}
