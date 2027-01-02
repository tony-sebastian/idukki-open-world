using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using OpenWorld.Rules.World;

namespace OpenWorld.Tests
{
    /// <summary>The roads as they are driven (Rules/World/RoadNet): a straight road with another that leaves it at a right angle in the middle.</summary>
    public sealed class RoadNetTests
    {
        const int Middle = 5;
        const int FirstOfTheOther = 11;
        private static readonly int[] expected = new[] { 1, 2, 3 };

        static RoadNet Net()
        {
            var points = new List<Vector3>();
            var road = new List<int>();
            for (int i = 0; i <= 10; i++)
            {
                Add(new Vector3(0f, 0f, i * 2f), 0);
            }

            for (int i = 0; i <= 5; i++)
            {
                Add(new Vector3(i * 2f, 0f, Middle * 2f), 1);
            }

            var half = new float[points.Count];
            Array.Fill(half, 2.5f);
            return RoadNet.Unpack(RoadNet.Pack(points.ToArray(), half, road.ToArray(), new[] { Middle, FirstOfTheOther }));

            void Add(Vector3 at, int which)
            {
                points.Add(at);
                road.Add(which);
            }
        }

        [Test]
        public void PackedAndUnpackedItIsTheSame()
        {
            RoadNet net = Net();
            Assert.AreEqual(17, net.Count);
            Assert.AreEqual(new Vector3(4f, 0f, 10f), net.Point(FirstOfTheOther + 2));
            Assert.AreEqual(2.5f, net.HalfWidth(3));
            Assert.IsFalse(net.SameRoad(Middle, FirstOfTheOther));
        }

        [Test]
        public void WhatIsNearIsFoundAlsoAcrossTheSquaresOfTheGrid()
        {
            var near = new List<int>();
            Net().Around(new Vector3(-0.5f, 50f, 4f), 2.2f, near);
            CollectionAssert.AreEquivalent(expected, near, "however high one stands");
            Net().Around(new Vector3(500f, 0f, 0f), 50f, near);
            Assert.IsEmpty(near);
        }

        [Test]
        public void ARoadEndsAndAJunctionLeadsThreeWays()
        {
            var on = new List<int>();
            RoadNet net = Net();
            net.Next(0, on);
            CollectionAssert.AreEquivalent(new[] { 1 }, on);
            net.Next(Middle, on);
            CollectionAssert.AreEquivalent(new[] { 4, 6, FirstOfTheOther }, on);
        }

        [Test]
        public void HeGoesOnAheadNeverSharplyBackAndSometimesTurnsOff()
        {
            RoadNet net = Net();
            var chance = new Random(1);
            var scratch = new List<int>();
            var north = new Vector3(0f, 0f, 1f);
            for (int i = 0; i < 20; i++)
            {
                Assert.AreEqual(3, net.GoOn(north, 1, 2, chance, scratch));
            }

            Assert.AreEqual(-1, net.GoOn(north, 9, 10, chance, scratch), "the end of the road");
            Assert.AreEqual(-1, net.GoOn(north, -1, 10, chance, scratch), "and nobody turns on the spot");
            var taken = new HashSet<int>();
            for (int i = 0; i < 60; i++)
            {
                taken.Add(net.GoOn(north, 4, Middle, chance, scratch));
            }

            CollectionAssert.AreEquivalent(new[] { 6, FirstOfTheOther }, taken);
        }
    }
}
