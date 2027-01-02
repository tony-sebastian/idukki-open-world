using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using OpenWorld.Rules.World;

namespace OpenWorld.Tests
{
    /// <summary>What of the far forest is drawn. Code tests, no engine.</summary>
    public sealed class FarForestRulesTests
    {
        [Test]
        public void EveryPartHasItsOwnNumber()
        {
            var numbers = new HashSet<int> { ForestRuns.Whole };
            for (int row = 0; row < ForestRuns.Across; row++)
            {
                for (int from = 0; from < ForestRuns.Across; from++)
                {
                    for (int to = from; to < ForestRuns.Across; to++)
                    {
                        Assert.IsTrue(numbers.Add(ForestRuns.Part(row, from, to)));
                    }
                }
            }

            Assert.AreEqual(ForestRuns.Count, numbers.Count);
            Assert.AreEqual(ForestRuns.Count - 1, numbers.Max());
        }

        [Test]
        public void WhatIsSeenIsDrawnInFourDrawsAtTheMost()
        {
            var random = new Random(3);
            for (int i = 0; i < 3000; i++)
            {
                int there = random.Next(1, 1 << 16);
                int seen = random.Next(0, 1 << 16);
                var parts = new List<int>();
                ForestRuns.Choose(there, seen, parts);
                Assert.LessOrEqual(parts.Count, ForestRuns.Across);
                int drawn = parts.Aggregate(0, (all, part) => all | CellsOf(part));
                Assert.AreEqual(seen & there, drawn & seen & there, "nothing he sees is missing");
                Assert.AreEqual((seen & there) == 0, parts.Count == 0, "and what he does not see at all costs nothing");
            }
        }

        static int CellsOf(int part)
        {
            int cells = 0;
            for (int row = 0; row < ForestRuns.Across; row++)
            {
                for (int column = 0; column < ForestRuns.Across; column++)
                {
                    bool within = part == ForestRuns.Whole;
                    for (int from = 0; from <= column; from++)
                    {
                        for (int to = column; to < ForestRuns.Across; to++)
                        {
                            within |= part == ForestRuns.Part(row, from, to);
                        }
                    }

                    cells |= within ? ForestRuns.Bit(row, column) : 0;
                }
            }

            return cells;
        }

        // A plain at 100 metres with a ridge of 200 across it, 500 to 600 metres north.
        static BehindLand Ridge()
        {
            var lowest = new float[64 * 64];
            for (int i = 0; i < lowest.Length; i++)
            {
                float north = (i / 64 + 0.5f) * 32f;
                lowest[i] = north > 500f && north < 600f ? 200f : 100f;
            }

            var land = new BehindLand();
            land.Add(new LowestLand(lowest, 0f, 0f, 2048f));
            return land;
        }

        [Test]
        public void TheForestBehindTheRidgeIsHiddenAndThatBeforeItIsNot()
        {
            BehindLand land = Ridge();
            var he = new Vector3(1000f, 102f, 100f);
            Assert.IsTrue(land.Hides(he, new Vector3(900f, 100f, 800f), new Vector3(1028f, 130f, 928f)), "behind it");
            Assert.IsFalse(land.Hides(he, new Vector3(900f, 100f, 300f), new Vector3(1028f, 130f, 428f)), "before it");
            Assert.IsFalse(land.Hides(he, new Vector3(900f, 200f, 480f), new Vector3(1028f, 230f, 608f)), "on top of it");
            Assert.IsFalse(land.Hides(he, new Vector3(900f, 100f, 800f), new Vector3(1028f, 400f, 928f)), "a mountain looks over it");
        }

        [Test]
        public void FromAboveAndWhereNoLandIsKnownNothingIsHidden()
        {
            BehindLand land = Ridge();
            Assert.IsFalse(land.Hides(new Vector3(1000f, 400f, 100f), new Vector3(900f, 100f, 800f), new Vector3(1028f, 130f, 928f)));
            Assert.IsFalse(
                land.Hides(new Vector3(-3000f, 102f, 100f), new Vector3(-3000f, 100f, 800f), new Vector3(-2900f, 130f, 928f)),
                "no square there"
            );
        }
    }
}
