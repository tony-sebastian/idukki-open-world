using Idukki.Editor.World;
using NUnit.Framework;
using UnityEngine;

namespace Idukki.Tests
{
    /// <summary>Code tests for the terrain carving that roads, rivers and building pads rely on.</summary>
    public sealed class HeightFieldTests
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
            RoadNetwork.CloseSteps(new System.Collections.Generic.List<Run> { a, b }, null);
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
            RoadNetwork.ConformOverlaps(new System.Collections.Generic.List<Run> { level, climbing }, null);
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

        // ---------------------------------------------------------------- junctions, paint and the ground under tarmac

        static Run Road(float width, System.Func<int, Vector2> at, System.Func<int, float> height, int count, params int[] nodes)
        {
            var r = new Run { Way = new Way { width = width } };
            for (int i = 0; i < count; i++)
            {
                r.P.Add(at(i));
                r.H.Add(height(i));
                r.IsNode.Add(System.Array.IndexOf(nodes, i) >= 0);
                r.Inside.Add(true);
            }
            return r;
        }

        /// <summary>The height of a mesh's surface straight above or below a point on the map, or NaN where it has none.</summary>
        static float SurfaceAt(Mesh mesh, Vector2 p)
        {
            Vector3[] v = mesh.vertices;
            int[] t = mesh.triangles;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]];
                Vector3 b = v[t[i + 1]];
                Vector3 c = v[t[i + 2]];
                float area = (b.x - a.x) * (c.z - a.z) - (b.z - a.z) * (c.x - a.x);
                if (Mathf.Abs(area) < 1e-7f)
                {
                    continue;
                }

                float wb = ((p.x - a.x) * (c.z - a.z) - (p.y - a.z) * (c.x - a.x)) / area;
                float wc = ((b.x - a.x) * (p.y - a.z) - (b.z - a.z) * (p.x - a.x)) / area;
                if (wb >= -1e-4f && wc >= -1e-4f && wb + wc <= 1.0001f)
                {
                    return a.y + wb * (b.y - a.y) + wc * (c.y - a.y);
                }
            }
            return float.NaN;
        }

        [Test]
        public void AJunctionIsOneSurfaceThatMeetsTheEndOfEveryRoadStrip()
        {
            // A side road climbing at 5% meets a level 6 m main road at a T.
            Run main = Road(6f, i => new Vector2(i * 2f, 50f), i => 10f, 51, 25),
                side = Road(6f, i => new Vector2(50f, 50f + i * 2f), i => 10f + i * 0.1f, 26, 0);
            var runs = new System.Collections.Generic.List<Run> { main, side };
            var junctions = RoadNetwork.JoinAtJunctions(runs);
            Assert.AreEqual(1, junctions.Count, "one junction");
            var dry = new[] { new bool[main.Count], new bool[side.Count] };
            var patches = JunctionBuilder.Build(runs, junctions, dry, out bool[][] taken);
            Assert.AreEqual(1, patches.Count, "built as one surface");
            Vector3[] fan = patches[0].Surface.vertices;
            int ends = 0;
            for (int r = 0; r < runs.Count; r++)
            {
                Assert.IsTrue(taken[r][runs[r].IsNode.IndexOf(true)], "the junction takes the point where the roads meet");
                foreach (var (a, b) in RoadNetwork.Spans(runs[r], taken[r]))
                {
                    Vector3[] strip = RoadNetwork.Ribbon(runs[r], a, b, runs[r].Way.width, 0f).vertices;
                    foreach (int k in new[] { 0, 1, strip.Length - 2, strip.Length - 1 })
                    {
                        if (Vector2.Distance(new Vector2(strip[k].x, strip[k].z), new Vector2(50f, 50f)) > 30f)
                        {
                            continue; // the far end of the road, not the junction's
                        }

                        float nearest = float.MaxValue;
                        foreach (Vector3 q in fan)
                        {
                            nearest = Mathf.Min(nearest, (q - strip[k]).magnitude);
                        }

                        Assert.Less(nearest, 0.002f, $"a corner of road {r}'s strip at {strip[k]} is a corner of the junction");
                        ends++;
                    }
                }
                // Nowhere along the road is unpaved: every sample is on the junction or on a strip.
                for (int i = 0; i < runs[r].Count; i++)
                {
                    bool onStrip = false;
                    foreach (var (a, b) in RoadNetwork.Spans(runs[r], taken[r]))
                    {
                        if (i >= a && i <= b)
                        {
                            onStrip = true;
                        }
                    }

                    Assert.IsTrue(onStrip || !float.IsNaN(SurfaceAt(patches[0].Surface, runs[r].P[i])), $"road {r} is paved at sample {i}");
                }
            }
            Assert.AreEqual(6, ends, "three road ends, two corners each");
            Assert.IsTrue(
                float.IsNaN(SurfaceAt(patches[0].Surface, new Vector2(50f, 40f))),
                "the junction does not spill out of the side of the main road"
            );
        }

        [Test]
        public void ARoadThatEndsOnAnotherStaysLevelUntilItIsOffItsTarmac()
        {
            // A side road climbing at 10% from a T on a level 6 m road: across the main road's half width it must not climb at all.
            Run main = Road(6f, i => new Vector2(i * 2f, 50f), i => 10f, 51, 25),
                side = Road(5f, i => new Vector2(50f, 50f + i * 2f), i => 10f + i * 0.2f, 31, 0);
            var runs = new System.Collections.Generic.List<Run> { main, side };
            RoadNetwork.LevelEndsOnTheRoadTheyJoin(runs);
            RoadNetwork.CloseSteps(runs, null);
            Assert.AreEqual(side.H[0], side.H[1], 0.0001f, "level at 2 m, still on the main road's tarmac");
            Assert.AreEqual(side.H[0], main.H[25], 0.006f, "and the main road is at that height where they meet");
            Assert.AreEqual(10f + 30 * 0.2f, side.H[30], 0.001f, "far up the side road nothing has changed");
            for (int i = 1; i <= 30; i++)
            {
                Assert.GreaterOrEqual(side.H[i], side.H[i - 1] - 0.0001f, "it only ever climbs");
                Assert.Less(side.H[i] - side.H[i - 1], 0.26f, "with no step where the level stretch ends");
            }
            // A road that falls away from the junction is held up to the junction's height across the tarmac, never dug below it.
            Run falling = Road(5f, i => new Vector2(50f, 50f - i * 2f), i => 10f - i * 0.2f, 31, 0);
            runs = new System.Collections.Generic.List<Run> { main, falling };
            RoadNetwork.LevelEndsOnTheRoadTheyJoin(runs);
            Assert.AreEqual(falling.H[0], falling.H[1], 0.0001f);
            for (int i = 1; i <= 30; i++)
            {
                Assert.Less(falling.H[i - 1] - falling.H[i], 0.26f, "no step on the way down");
            }
        }

        [Test]
        public void AJunctionIsSmoothAndItsCornersAreRound()
        {
            // The same T with a steep side road (10%), and a third road at a sharp angle: no crease on the sheet is felt, and the corners are filled.
            Run main = Road(8f, i => new Vector2(i * 2f, 80f), i => 10f + i * 0.04f, 81, 40),
                side = Road(4f, i => new Vector2(80f, 80f + i * 2f), i => 11.6f + i * 0.2f, 36, 0),
                slant = Road(4f, i => new Vector2(80f, 80f) + new Vector2(0.8f, -0.6f) * (i * 2f), i => 11.6f - i * 0.2f, 36, 0);
            var runs = new System.Collections.Generic.List<Run> { main, side, slant };
            var junctions = RoadNetwork.JoinAtJunctions(runs);
            RoadNetwork.Grade(runs, new System.Collections.Generic.List<Crossing>(), 14);
            JunctionPatch patch = JunctionBuilder.Build(
                runs,
                junctions,
                new[] { new bool[main.Count], new bool[side.Count], new bool[slant.Count] },
                out _
            )[0];
            Mesh sheet = patch.Surface;
            Assert.IsFalse(float.IsNaN(SurfaceAt(sheet, new Vector2(82.6f, 84.6f))), "the inside of a corner is tarred");
            Assert.IsTrue(float.IsNaN(SurfaceAt(sheet, new Vector2(88f, 90f))), "but not the field behind it");
            // Neighbouring triangles never meet at more than a slight angle.
            Vector3[] v = sheet.vertices;
            int[] t = sheet.triangles;
            var edges = new System.Collections.Generic.Dictionary<(int, int), Vector3>();
            float worst = 0f;
            Vector3 where = default;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 n = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                Assert.Greater(n.y, 0f, "every triangle faces up");
                float longest = Mathf.Max(
                    (v[t[i + 1]] - v[t[i]]).magnitude,
                    (v[t[i + 2]] - v[t[i]]).magnitude,
                    (v[t[i + 2]] - v[t[i + 1]]).magnitude
                );
                if (n.magnitude / longest < 0.08f)
                {
                    continue; // a splinter a few centimetres wide has no angle to speak of
                }

                for (int e = 0; e < 3; e++)
                {
                    int a = t[i + e];
                    int b = t[i + (e + 1) % 3];
                    var key = a < b ? (a, b) : (b, a);
                    if (edges.TryGetValue(key, out Vector3 other))
                    {
                        if (Vector3.Angle(n, other) > worst)
                        {
                            worst = Vector3.Angle(n, other);
                            where = v[a];
                        }
                    }
                    else
                    {
                        edges[key] = n;
                    }
                }
            }
            Debug.Log($"IDUKKI_FOLD {worst:0.00} at {where}");
            Assert.Less(worst, 5.5f, "the sharpest fold on the sheet, in degrees"); // in the crotch between a level road and one falling at 10%
        }

        [Test]
        public void ARoundPatchLiesOnEachOfItsOwnRoads()
        {
            Run level = Road(6f, i => new Vector2(i * 2f, 50f), i => 10f, 51, 25);
            Run climbing = Road(6f, i => new Vector2(50f, 50f + i * 2f), i => 10f + i * 0.4f, 26, 0); // 20% up from the junction
            var runs = new System.Collections.Generic.List<Run> { level, climbing };
            var junction = new Junction
            {
                P = new Vector2(50f, 50f),
                H = 10f,
                Width = 6f,
                Nodes = new System.Collections.Generic.List<(int, int)> { (0, 25), (1, 0) },
            };
            Mesh disc = RoadNetwork.Disc(junction, runs, 0f, 24);
            Vector3[] v = disc.vertices;
            float radius = 6f * 0.60f;
            Assert.AreEqual(10f, v[0].y, 0.001f, "the middle is at the junction's height");
            Assert.AreEqual(10f, v[1].y, 0.001f, "level along the level road"); // rim point 0: towards +X
            Assert.AreEqual(10f + radius * 0.2f, v[1 + 6].y, 0.001f, "and up the hill with the climbing road"); // rim point 6 of 24: towards +Z
        }

        [Test]
        public void PaintLiesOnTheTarmacOnASteepBend()
        {
            // A hairpin of 8 m radius climbing 15%: between samples the strip is two triangles and the fold is not where a blend of the two heights puts it.
            Run bend = Road(
                6f,
                i => new Vector2(40f + 8f * Mathf.Cos(i * 0.25f), 40f + 8f * Mathf.Sin(i * 0.25f)),
                i => 10f + i * 0.3f,
                14
            );
            Mesh tarmac = RoadNetwork.Ribbon(bend, 0, bend.Count - 1, 6f, 0f);
            int checkedPoints = 0;
            foreach (float offset in new[] { 0f, 2.5f, -2.5f })
            {
                Mesh line = RoadNetwork.Stripe(bend, 0, bend.Count - 1, offset, 0.10f, 1f, 0f, 0.02f, null);
                Assert.IsNotNull(line);
                foreach (Vector3 p in line.vertices)
                {
                    float surface = SurfaceAt(tarmac, new Vector2(p.x, p.z));
                    if (float.IsNaN(surface))
                    {
                        continue;
                    }

                    Assert.AreEqual(0.02f, p.y - surface, 0.003f, $"paint {offset} m off the centre at {p} is 2 cm above the tarmac");
                    checkedPoints++;
                }
            }
            Assert.Greater(checkedPoints, 100);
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
