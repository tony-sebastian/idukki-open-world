using System;
using System.Numerics;
using NUnit.Framework;
using OpenWorld.Rules.Nature;

namespace OpenWorld.Tests
{
    /// <summary>How birds fly, soar and stand about (Rules/Nature).</summary>
    public sealed class BirdRulesTests
    {
        private static readonly float[] commonness = new[] { 3f, 0f, 1f };

        [Test]
        public void TheCommonOnesAreSeenMoreOften()
        {
            var seen = new int[3];
            for (int i = 0; i < 1000; i++)
            {
                seen[Flight.Pick(commonness, i / 1000f)]++;
            }

            Assert.That(seen[0], Is.InRange(740, 760));
            Assert.AreEqual(0, seen[1], "one that is not there today");
            Assert.AreEqual(-1, Flight.Pick(new[] { 0f, 0f }, 0.5f));
        }

        [Test]
        public void APartyClimbsToItsHeightAndNeverIntoAHill()
        {
            float rise = 0f;
            float time = 0f;
            for (; rise < 1f && time < 60f; time += 0.1f)
            {
                rise = Flight.Risen(rise, 16f, 0.1f);
            }

            Assert.That(time, Is.InRange(4.5f, 5.6f), "sixteen metres");
            Assert.AreEqual(66f, Flight.Height(60f, 10f, 20f, 0f, 1f), "a hill rises under one of them");
            Assert.AreEqual(30.1f, Flight.Height(10f, 10f, 20f, 0f, 1f), 1e-3f);
        }

        [Test]
        public void TheyFlyInARaggedVBehindTheFirst()
        {
            Assert.AreEqual(Vector3.Zero, Flight.PlaceInTheParty(0, 0.5f, 0.5f, 0.5f));
            Vector3 left = Flight.PlaceInTheParty(1, 0.5f, 0.5f, 0.5f);
            Vector3 right = Flight.PlaceInTheParty(2, 0.5f, 0.5f, 0.5f);
            Assert.Less(left.X, 0f);
            Assert.Greater(right.X, 0f);
            Assert.Less(right.Z, left.Z, "further back");
        }

        [Test]
        public void AKiteGoesRoundItsCircle()
        {
            var kite = new Soaring(0f, 50f, 60f, 1f, 3f);
            Vector3 from = kite.Out;
            float around = 2f * MathF.PI * 50f / 10f;
            for (int i = 0; i < 1000; i++)
            {
                kite.Step(10f, around / 1000f);
            }

            Assert.Less(Vector3.Distance(from, kite.Out), 0.1f);
            Assert.AreEqual(0f, Vector3.Dot(kite.Out, kite.Way), 1e-2f, "always along the circle");
            Assert.That(kite.High(12f), Is.InRange(54f, 66f));
        }

        [Test]
        public void SomebodyNearOrAVehicleThatGoesPutsThemToFlight()
        {
            Assert.IsTrue(OnTheGround.StartledBySomebody(5f, 0f));
            Assert.IsFalse(OnTheGround.StartledBySomebody(5f, 30f), "on the hill above");
            Assert.IsTrue(OnTheGround.StartledByAVehicle(12f, 8f));
            Assert.IsFalse(OnTheGround.StartledByAVehicle(12f, 0f), "it stands there");
        }

        [Test]
        public void TheySettleOnOpenGroundAndSomeByTheWater()
        {
            Assert.IsTrue(OnTheGround.Suits(5f, true, 0.99f, false));
            Assert.IsFalse(OnTheGround.Suits(5f, true, 0.7f, false), "too steep");
            Assert.IsFalse(OnTheGround.Suits(5f, false, 1f, false), "a roof");
            Assert.IsFalse(OnTheGround.SettlesHere(true, false, false, 0.2f));
            Assert.IsTrue(OnTheGround.SettlesHere(true, true, false, 0.2f));
            Assert.IsTrue(OnTheGround.SettlesHere(false, false, false, 0.2f));
        }
    }
}
