using System.Collections.Generic;
using Idukki.Planning;
using NUnit.Framework;
using UnityEngine;

namespace Idukki.Tests
{
    /// <summary>Small decisions of the plan: the edge of the world, what stands at a junction, and the surfaces that are handed to the builder.</summary>
    public sealed class PlacesTests
    {
        static readonly Vector2[] Square = { new Vector2(0f, 0f), new Vector2(100f, 0f), new Vector2(100f, 100f), new Vector2(0f, 100f) };

        [TestCase(50f, 50f, 50f)]
        [TestCase(50f, 10f, 10f)]
        [TestCase(50f, -5f, -5f)]
        [TestCase(103f, 104f, -5f)]
        public void HowFarAPlaceIsInsideTheEdge(float x, float y, float inside) =>
            Assert.AreEqual(inside, Outline.Inside(Square, new Vector2(x, y)), 0.001f);

        [Test]
        public void AJunctionKeepsItsLandmarkAndNotAllHaveTheSame()
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < 60; i++)
            {
                var at = new Vector2(i * 137f, i * 61f);
                string landmark = Landmarks.Of(at);
                Assert.AreEqual(landmark, Landmarks.Of(at), "the same place, the same landmark");
                seen.Add(landmark);
            }

            Assert.AreEqual(5, seen.Count, "all five are used");
        }

        [Test]
        public void ASheetKnowsHowFarItReaches()
        {
            var sheet = new Sheet(
                new[] { new Vector3(3f, 1f, -2f), new Vector3(-1f, 5f, 4f), new Vector3(0f, 2f, 9f) },
                new Vector2[3],
                new[] { 0, 1, 2 }
            );
            Assert.AreEqual(new Vector3(-1f, 1f, -2f), sheet.Low);
            Assert.AreEqual(new Vector3(3f, 5f, 9f), sheet.High);
        }

        [Test]
        public void ARoadStripIsAsWideAsTheRoadAndNoPaintIsNoSheet()
        {
            var road = new Run
            {
                Way = new Way { width = 5f, cls = "secondary" },
            };
            for (int i = 0; i < 6; i++)
            {
                road.P.Add(new Vector2(i * 2f, 0f));
                road.H.Add(10f);
                road.Inside.Add(true);
                road.IsNode.Add(false);
            }

            Sheet strip = RoadSheets.Ribbon(road, 0, 5, 5f, 0f);
            Assert.AreEqual(5f, strip.High.z - strip.Low.z, 0.001f);
            Assert.AreEqual(10f, strip.High.x - strip.Low.x, 0.001f);
            Assert.IsNull(RoadSheets.Stripe(road, 0, 5, 0f, 0.1f, 1f, 0f, 0.02f, _ => true), "all of it left out");
        }
    }
}
