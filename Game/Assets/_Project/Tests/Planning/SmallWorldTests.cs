using System;
using System.Collections.Generic;
using System.Linq;
using Idukki.Planning;
using NUnit.Framework;
using UnityEngine;

namespace Idukki.Tests
{
    /// <summary>What has to be true of every world that is planned, asked of a small one in a second.</summary>
    public sealed class SmallWorldTests
    {
        Func<float, float, float> _noise;
        SmallWorld _world;

        [OneTimeSetUp]
        public void PlanIt()
        {
            _noise = Noise.Of;
            Noise.Of = SmallWorld.Waves;
            _world = new SmallWorld();
        }

        [OneTimeTearDown]
        public void PutTheNoiseBack() => Noise.Of = _noise;

        [Test]
        public void TheSameMapGivesTheSameWorld()
        {
            var again = new SmallWorld();
            for (int i = 0; i < _world.Squares.Length; i++)
            {
                CollectionAssert.AreEqual(_world.Squares[i].Ground.H, again.Squares[i].Ground.H, "the ground");
                CollectionAssert.AreEqual(Planting.Trees(_world.Squares[i]), Planting.Trees(again.Squares[i]), "every plant");
                CollectionAssert.AreEqual(_world.Squares[i].Sites.Select(s => s.P), again.Squares[i].Sites.Select(s => s.P), "every house");
            }
        }

        [Test]
        public void TheSquaresMeet()
        {
            WorldWindow west = _world.Squares[0];
            WorldWindow east = _world.Squares[1];
            for (float z = west.Core.yMin; z <= west.Core.yMax; z += 2f)
            {
                float here = west.Ground.Sample(new Vector2(west.Core.xMax, z));
                float there = east.Ground.Sample(new Vector2(east.Core.xMin, z));
                Assert.AreEqual(here, there, 0.02f, $"the ground at the seam, {z} m up");
            }
        }

        [Test]
        public void NoGroundShowsThroughARoad()
        {
            foreach (WorldWindow square in _world.Squares)
            {
                for (int r = 0; r < square.Roads.Count; r++)
                {
                    Run road = square.Roads[r];
                    for (int i = 1; i + 1 < road.Count; i++)
                    {
                        if (!square.OnOwnGround(r, i) || !square.Owns(road.P[i]))
                        {
                            continue;
                        }

                        Vector2 along = (road.P[i + 1] - road.P[i - 1]).normalized;
                        var across = new Vector2(-along.y, along.x);
                        foreach (float side in new[] { -0.45f, 0f, 0.45f })
                        {
                            Vector2 p = road.P[i] + across * (side * road.Way.width);
                            Assert.Less(square.Ground.Sample(p), road.H[i], $"road {r} at {road.P[i]}");
                        }
                    }
                }
            }
        }

        [Test]
        public void WaterRunsDownhillAndTheRoadGoesOverIt()
        {
            Run stream = _world.Plan.Waters.Single();
            for (int i = 1; i < stream.Count; i++)
            {
                Assert.LessOrEqual(stream.H[i], stream.H[i - 1] + 0.002f, $"uphill at {stream.P[i]}");
            }

            Assert.AreEqual(1, _world.Plan.Crossings.Count, "one bridge");
            Crossing bridge = _world.Plan.Crossings[0];
            Run road = _world.Plan.Roads[bridge.Run];
            for (int i = bridge.Start; i <= bridge.End; i++)
            {
                Assert.Greater(road.H[i], bridge.WaterLevel + 0.5f, "the deck is clear of the water");
            }
        }

        [Test]
        public void NothingGrowsOnARoadInTheWaterOrInAHouse()
        {
            int plants = 0;
            foreach (WorldWindow square in _world.Squares)
            {
                foreach (Plant plant in Planting.Trees(square))
                {
                    plants++;
                    Assert.IsTrue(square.Owns(plant.At), "each plant belongs to one square");
                    foreach (Run road in square.Roads)
                    {
                        Assert.Greater(Nearest(road, plant.At), road.Way.width * 0.5f, $"{plant.Kind} on a road at {plant.At}");
                    }

                    foreach (Run water in square.Waters)
                    {
                        Assert.Greater(Nearest(water, plant.At), WorldWindow.BedHalf(water), $"{plant.Kind} in the water at {plant.At}");
                    }

                    Assert.IsFalse(square.Sites.Any(s => In(s, plant.At)), $"{plant.Kind} in a house at {plant.At}");
                }
            }

            Assert.Greater(plants, 500, "and there are plants");
        }

        [Test]
        public void NoGrassOnTheTar()
        {
            const int Cells = 256;
            WorldWindow square = _world.Squares[0];
            int[][,] grass = Planting.Grass(square, Cells);
            Assert.AreEqual(Planting.Grasses.Length, grass.Length);
            Assert.Greater(grass.Sum(kind => kind.Cast<int>().Sum()), 1000, "there is grass");
            foreach (Run road in square.Roads)
            {
                foreach (Vector2 p in road.P.Where(square.Owns))
                {
                    int x = (int)((p.x - square.Core.x) / square.Core.width * Cells);
                    int z = (int)((p.y - square.Core.y) / square.Core.height * Cells);
                    Assert.AreEqual(0, grass.Sum(kind => kind[z, x]), $"grass on the road at {p}");
                }
            }
        }

        [Test]
        public void AVillageHasShopsWithATeaShopAndNobodyBuildsOnTheRoad()
        {
            var trades = new List<int>();
            foreach (WorldWindow square in _world.Squares)
            {
                foreach (Site site in square.Sites.Where(s => s.Landmark == null))
                {
                    foreach (Run road in square.Roads)
                    {
                        Assert.Greater(
                            Nearest(road, site.P),
                            road.Way.width * 0.5f + site.Depth * 0.5f - 0.5f,
                            $"a house on the road at {site.P}"
                        );
                    }

                    if (site.Shop)
                    {
                        Assert.AreEqual(ShopTrades.Units(site.Width), site.Trades.Length, "a trade for every door");
                        trades.AddRange(site.Trades);
                    }
                }
            }

            Assert.Greater(trades.Count, 3, "shops");
            CollectionAssert.Contains(trades, 0, "a tea shop");
        }

        static float Nearest(Run run, Vector2 p) => run.P.Min(q => Vector2.Distance(q, p));

        static bool In(Site site, Vector2 p)
        {
            Vector3 q = Yaw.Of(-site.Yaw) * new Vector3(p.x - site.P.x, 0f, p.y - site.P.y);
            return Mathf.Abs(q.x) < site.Width * 0.5f && Mathf.Abs(q.z) < site.Depth * 0.5f;
        }
    }
}
