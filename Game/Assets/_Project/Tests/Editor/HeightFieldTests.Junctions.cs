using Idukki.Editor.World;
using NUnit.Framework;
using UnityEngine;

namespace Idukki.Tests
{
    public sealed partial class HeightFieldTests
    {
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
            var junctions = RoadLevels.JoinAtJunctions(runs);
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
                    Vector3[] strip = RoadMeshes.Ribbon(runs[r], a, b, runs[r].Way.width, 0f).vertices;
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
            RoadSteps.LevelEndsOnTheRoadTheyJoin(runs);
            RoadSteps.CloseSteps(runs, null);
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
            RoadSteps.LevelEndsOnTheRoadTheyJoin(runs);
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
            var junctions = RoadLevels.JoinAtJunctions(runs);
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
                LookAtAngles(v, t, i, edges, ref worst, ref where);
            }
            Debug.Log($"IDUKKI_FOLD {worst:0.00} at {where}");
            Assert.Less(worst, 5.5f, "the sharpest fold on the sheet, in degrees"); // in the crotch between a level road and one falling at 10%
        }

        static void LookAtAngles(
            Vector3[] v,
            int[] t,
            int i,
            System.Collections.Generic.Dictionary<(int, int), Vector3> edges,
            ref float worst,
            ref Vector3 where
        )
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
                return; // a splinter a few centimetres wide has no angle to speak of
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
            Mesh disc = RoadMeshes.Disc(junction, runs, 0f, 24);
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
            Mesh tarmac = RoadMeshes.Ribbon(bend, 0, bend.Count - 1, 6f, 0f);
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
    }
}
