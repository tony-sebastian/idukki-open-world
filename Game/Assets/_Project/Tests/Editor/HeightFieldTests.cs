using Idukki.Editor.World;
using NUnit.Framework;
using UnityEngine;

namespace Idukki.Tests
{
    /// <summary>Code tests for the terrain carving that roads, rivers and building pads rely on.</summary>
    public sealed partial class HeightFieldTests
    {
        static HeightField Slope(int res = 65, float size = 64f) // 1 m cells, ground rising 1 m per metre towards +X
        {
            var h = new float[res, res];
            for (int z = 0; z < res; z++)
            {
                for (int x = 0; x < res; x++)
                {
                    h[z, x] = x * (size / (res - 1));
                }
            }

            return new HeightField(h, size, size);
        }

        [Test]
        public void SampleInterpolatesBetweenCells() => Assert.AreEqual(10.5f, Slope().Sample(new Vector2(10.5f, 20f)), 0.01f);

        [Test]
        public void StampFlattensInsideItsRadius()
        {
            HeightField hf = Slope();
            hf.BeginCarve();
            hf.Stamp(new Vector2(32f, 32f), 5f, 4f, 6f);
            hf.EndCarve(false);
            Assert.AreEqual(5f, hf.Sample(new Vector2(32f, 32f)), 0.01f);
            Assert.AreEqual(5f, hf.Sample(new Vector2(34f, 33f)), 0.05f);
        }

        [Test]
        public void StampLeavesGroundBeyondItsFalloffUntouched()
        {
            HeightField hf = Slope();
            hf.BeginCarve();
            hf.Stamp(new Vector2(32f, 32f), 5f, 4f, 6f);
            hf.EndCarve(false);
            Assert.AreEqual(50f, hf.Sample(new Vector2(50f, 32f)), 0.01f);
        }

        [Test]
        public void LowerOnlyNeverRaisesGround() // a river channel must not build a wall on its downhill side
        {
            HeightField hf = Slope();
            var before = (float[,])hf.H.Clone();
            hf.BeginCarve();
            hf.Stamp(new Vector2(32f, 32f), 30f, 4f, 6f);
            hf.EndCarve(true);
            for (int z = 0; z < hf.Res; z++)
            {
                for (int x = 0; x < hf.Res; x++)
                {
                    Assert.LessOrEqual(hf.H[z, x], before[z, x] + 1e-4f);
                }
            }
        }

        [Test]
        public void RaiseOnlyNeverLowersGround() // a bank must not dig into the uphill side
        {
            HeightField hf = Slope();
            var before = (float[,])hf.H.Clone();
            hf.BeginCarve();
            hf.Stamp(new Vector2(32f, 32f), 30f, 4f, 6f);
            hf.EndCarve(false, true);
            for (int z = 0; z < hf.Res; z++)
            {
                for (int x = 0; x < hf.Res; x++)
                {
                    Assert.GreaterOrEqual(hf.H[z, x], before[z, x] - 1e-4f);
                }
            }
        }

        [Test]
        public void SlopeIsMeasuredInDegrees() => Assert.AreEqual(45f, Slope().SlopeDegrees(new Vector2(30f, 30f)), 0.5f);

        [Test]
        public void ProximityGridReportsDistanceToNearestStamp()
        {
            var grid = new ProximityGrid(100f, 100f, 100);
            grid.Stamp(new Vector2(50f, 50f), 30f);
            Assert.AreEqual(10f, grid.Distance(new Vector2(60f, 50f)), 1.5f);
            Assert.AreEqual(float.MaxValue, grid.Distance(new Vector2(95f, 95f)));
        }

        // A road at height 5 running north-south through the middle of a 100 m square of ground at one height.
        static HeightField GroundWithRoad(float ground, out System.Collections.Generic.List<(Vector2, float, float)> road)
        {
            var h = new float[65, 65];
            for (int z = 0; z < 65; z++)
            {
                for (int x = 0; x < 65; x++)
                {
                    h[z, x] = ground;
                }
            }

            road = new System.Collections.Generic.List<(Vector2, float, float)>();
            for (float z = 0f; z <= 100f; z += 1f)
            {
                road.Add((new Vector2(50f, z), 5f, 3f));
            }

            return new HeightField(h, 100f, 100f);
        }

        [Test]
        public void ACuttingRisesNoSteeperThanAllowed()
        {
            HeightField hf = GroundWithRoad(20f, out var road);
            hf.LimitSlopes(road, 1f, 1f / 1.5f, 40f);
            Assert.AreEqual(5f, hf.Sample(new Vector2(50f, 50f)), 0.01f, "the road bed");
            Assert.AreEqual(5f, hf.Sample(new Vector2(52f, 50f)), 0.6f, "the verge is level with it");
            Assert.LessOrEqual(
                hf.Sample(new Vector2(57f, 50f)),
                5f + 4f + 0.9f,
                "four metres past the verge the cut face is at most four metres up"
            );
            Assert.Greater(hf.Sample(new Vector2(57f, 50f)), 5f + 2f, "and it is a face, not a flattened hill");
            Assert.AreEqual(20f, hf.Sample(new Vector2(75f, 50f)), 0.01f, "ground the cut never reaches is untouched");
        }

        [Test]
        public void AnEmbankmentFallsNoSteeperThanAllowed()
        {
            HeightField hf = GroundWithRoad(-10f, out var road);
            hf.LimitSlopes(road, 1f, 1f / 1.5f, 40f);
            Assert.AreEqual(5f, hf.Sample(new Vector2(50f, 50f)), 0.01f);
            Assert.GreaterOrEqual(
                hf.Sample(new Vector2(59f, 50f)),
                5f - 6f / 1.5f - 0.9f,
                "six metres past the verge the bank is at most four metres down"
            );
            Assert.AreEqual(-10f, hf.Sample(new Vector2(90f, 50f)), 0.01f, "the valley floor is untouched");
        }

        [Test]
        public void GentleGroundBesideARoadIsLeftAlone()
        {
            HeightField hf = GroundWithRoad(5.5f, out var road);
            hf.LimitSlopes(road, 1f, 1f / 1.5f, 40f, (x, z) => false);
            Assert.AreEqual(5.5f, hf.Sample(new Vector2(60f, 50f)), 0.01f);
        }

        [Test]
        public void MarkedCellsAreNotReshaped()
        {
            HeightField hf = GroundWithRoad(20f, out var road);
            hf.LimitSlopes(road, 1f, 1f / 1.5f, 40f, (x, z) => x > 32);
            Assert.AreEqual(20f, hf.Sample(new Vector2(57f, 50f)), 0.01f, "east of the road was to be left alone");
            Assert.Less(hf.Sample(new Vector2(43f, 50f)), 10f, "west was cut");
        }

        [Test]
        public void RoadsThatMeetAreBroughtToOneHeightWithoutAStep()
        {
            var a = new Run { Way = new Way() };
            var b = new Run { Way = new Way() };
            for (int i = 0; i <= 50; i++)
            {
                a.P.Add(new Vector2(i, 0f));
                a.H.Add(10f);
                a.IsNode.Add(i == 0 || i == 50);
                a.Inside.Add(true);
            }
            for (int i = 0; i <= 50; i++)
            {
                b.P.Add(new Vector2(50f + i, 0f));
                b.H.Add(10f + 0.4f * Mathf.Clamp01(1f - i / 20f));
                b.IsNode.Add(i == 0 || i == 50);
                b.Inside.Add(true);
            } // b ends on a raised approach
            RoadSteps.CloseSteps(new System.Collections.Generic.List<Run> { a, b }, null);
            Assert.AreEqual(b.H[0], a.H[50], 0.006f, "they meet at one height");
            Assert.AreEqual(10.4f, b.H[0], 0.001f, "the raised one did not come down");
            for (int i = 1; i <= 50; i++)
            {
                Assert.Less(Mathf.Abs(a.H[i] - a.H[i - 1]), 0.06f, "no step along the road that was lifted");
            }

            Assert.AreEqual(10f, a.H[20], 0.001f, "and far from the joint it is untouched");
        }

        [Test]
        public void WhereTwoRoadSurfacesOverlapTheLesserMeetsTheGreaterFlush()
        {
            // Two 6 m roads leaving one point: for the first twenty metres their surfaces overlap. The first stays level; the second climbs.
            var level = new Run { Way = new Way { width = 6f } };
            var climbing = new Run { Way = new Way { width = 6f } };
            for (int i = 0; i <= 60; i++)
            {
                level.P.Add(new Vector2(i, 0f));
                level.H.Add(10f);
                level.IsNode.Add(false);
                level.Inside.Add(true);
                climbing.P.Add(new Vector2(i, i * 0.25f));
                climbing.H.Add(10f + i * 0.03f);
                climbing.IsNode.Add(false);
                climbing.Inside.Add(true);
            }
            RoadLevels.ConformOverlaps(new System.Collections.Generic.List<Run> { level, climbing }, null);
            for (int i = 0; i <= 60; i++)
            {
                Assert.AreEqual(10f, level.H[i], 0.0001f, "the greater road never moves");
            }

            for (int i = 0; i <= 18; i++)
            {
                Assert.AreEqual(10f, climbing.H[i], 0.01f, "side by side at " + i + " m the two are one surface");
            }

            Assert.AreEqual(10f + 45 * 0.03f, climbing.H[45], 0.01f, "clear of the other road it is back on its own line");
            for (int i = 1; i <= 60; i++)
            {
                Assert.Less(Mathf.Abs(climbing.H[i] - climbing.H[i - 1]), 0.16f, "with no step on the way");
            }
        }

        [Test]
        public void AnExactCellTakesItsTargetAndYieldsOnlyToLowerGroundCutForAnotherRoad()
        {
            var h = new float[65, 65];
            for (int z = 0; z < 65; z++)
            {
                for (int x = 0; x < 65; x++)
                {
                    h[z, x] = 10f;
                }
            }

            var hf = new HeightField(h, 64f, 64f);
            hf.BeginCarve();
            hf.Stamp(new Vector2(30f, 30f), 6f, 3f, 2f, 1); // ground cut to 6 m for road 1
            hf.StampCell(30, 30, 8f, 2f, 2); // road 2 would have 8 m there: the lower stays
            hf.StampCell(31, 30, 4f, 2f, 2); // and 4 m here: the lower wins
            hf.StampCell(50, 50, 7f, 2f, 2); // nobody else's ground
            hf.EndCarve(true);
            Assert.AreEqual(6f, hf.H[30, 30], 0.001f);
            Assert.AreEqual(4f, hf.H[30, 31], 0.001f);
            Assert.AreEqual(7f, hf.H[50, 50], 0.001f);
            Assert.AreEqual(10f, hf.H[50, 52], 0.001f, "the cell beside it is untouched");
        }

        [Test]
        public void GroundIsKeptBelowATriangleOfTarmacEverywhereOnIt()
        {
            HeightField hf = Slope(); // ground at height x
            Vector3 a = new Vector3(10.3f, 20f, 10.2f);
            Vector3 b = new Vector3(30.7f, 20f, 12.4f);
            Vector3 c = new Vector3(18.1f, 20f, 31.6f); // level tarmac at 20 m: the ground east of x = 20 stands above it
            float before = hf.Sample(new Vector2(12f, 12f));
            int lowered = hf.KeepBelow(a, b, c, 0.04f);
            Assert.Greater(lowered, 0);
            for (int i = 0; i <= 20; i++)
            {
                for (int j = 0; j <= 20 - i; j++)
                {
                    Vector3 p = a + (b - a) * (i / 20f) + (c - a) * (j / 20f);
                    Assert.LessOrEqual(hf.Sample(new Vector2(p.x, p.z)), 20f - 0.04f + 0.001f, $"ground under the tarmac at {p}");
                }
            }

            Assert.AreEqual(before, hf.Sample(new Vector2(12f, 12f)), 0.0001f, "ground already well below is not touched");
            Assert.AreEqual(0, hf.KeepBelow(a, b, c, 0.04f), "a second pass finds nothing left to do");
        }
    }
}
