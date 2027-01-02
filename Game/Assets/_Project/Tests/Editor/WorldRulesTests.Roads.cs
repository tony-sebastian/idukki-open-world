using System.Linq;
using NUnit.Framework;
using UnityEngine;
using StringComparison = System.StringComparison;

namespace Idukki.Tests
{
    public sealed partial class WorldRulesTests
    {
        [Test]
        public void RoadsSitOnTheGround()
        {
            int points = 0;
            int floating = 0;
            float deepest = 0f;
            string where = "";
            string high = "";
            foreach (MeshFilter mf in GameObject.Find("Roads").GetComponentsInChildren<MeshFilter>())
            {
                if (mf.name.StartsWith("Junction", StringComparison.Ordinal))
                {
                    continue;
                }

                Vector3[] v = WorldVertices(mf);
                for (int i = 0; i + 1 < v.Length; i += 2)
                {
                    Vector3 centre = (v[i] + v[i + 1]) * 0.5f;
                    float gap = centre.y - GroundAt(centre);
                    points++;
                    if (gap > 0.6f)
                    {
                        floating++;
                        if (floating % 400 == 1)
                        {
                            high += $" {mf.name} {centre} is {gap:0.00} m up;";
                        }
                    } // bridges are allowed to be above the ground, so this is counted, not forbidden
                    if (gap < deepest)
                    {
                        deepest = gap;
                        where = $"{mf.name} at {centre}";
                    }
                }
            }
            Assert.Greater(points, Enough(2000, 700), "Too few road points: the road network is missing.");
            Assert.Less(
                floating / (float)points,
                0.03f,
                $"More than 3% of road points are above the ground ({floating} of {points}), for instance:{high}"
            );
            Assert.Greater(deepest, -0.35f, "A road is buried under the terrain: " + where);
        }

        // The ground lies under a junction's tarmac everywhere, not only under its middle: on a hill the surface falls away from
        // the centre and earth cut to the centre's height shows through the lower side.
        [Test]
        public void NoGroundShowsThroughAJunction()
        {
            int points = 0;
            int through = 0;
            float worst = 0f;
            string where = "";
            foreach (MeshFilter mf in GameObject.Find("Roads").GetComponentsInChildren<MeshFilter>())
            {
                if (!mf.name.StartsWith("Junction", StringComparison.Ordinal))
                {
                    continue;
                }

                Vector3[] v = WorldVertices(mf);
                int[] tri = mf.sharedMesh.triangles;
                for (int i = 0; i < tri.Length; i += 3)
                {
                    Vector3 p = (v[tri[i]] + v[tri[i + 1]] + v[tri[i + 2]]) / 3f;
                    if (AtTheSeam(p))
                    {
                        continue;
                    }

                    float above = GroundAt(p) - p.y;
                    points++;
                    if (above > 0.01f)
                    {
                        through++;
                        if (above > worst)
                        {
                            worst = above;
                            where = $"{mf.name} at {p}";
                        }
                    }
                }
            }
            Assert.Greater(points, Junctions * 1200 - 1, "junction surfaces");
            Assert.AreEqual(
                0,
                through,
                $"{through} of {points} points on junctions have ground above the tarmac; worst {worst:0.00} m, {where}"
            );
        }

        // No earth on the tarmac: across the whole width of every road strip, at every sample and along the fold between one
        // sample and the next (a strip is two triangles between samples), the ground is under the surface.
        [Test]
        public void NoGroundShowsThroughARoad()
        {
            int points = 0;
            int through = 0;
            float worst = 0f;
            string where = "";
            string places = "";
            Vector3 last = Vector3.one * -99f;
            foreach (MeshFilter mf in GameObject.Find("Roads").GetComponentsInChildren<MeshFilter>())
            {
                if (mf.name.StartsWith("Junction", StringComparison.Ordinal))
                {
                    continue;
                }

                Vector3[] v = WorldVertices(mf); // a ribbon: left and right edge at each sample
                for (int i = 0; i + 3 < v.Length; i += 2)
                {
                    foreach (float across in new[] { 0.04f, 0.25f, 0.5f, 0.75f, 0.96f })
                    {
                        foreach (Vector3 p in new[] { Vector3.Lerp(v[i], v[i + 1], across), Vector3.Lerp(v[i + 1], v[i + 2], across) })
                        {
                            if (AtTheSeam(p))
                            {
                                continue;
                            }

                            float above = GroundAt(p) - p.y;
                            points++;
                            if (above > 0.01f)
                            {
                                through++;
                                if (above > worst)
                                {
                                    worst = above;
                                    where = $"{mf.name} at {p}";
                                }
                                if ((p - last).magnitude > 12f && places.Length < 900)
                                {
                                    places += $" ({p.x:0}, {p.z:0}) {above:0.00} m at {across:0.00} across;";
                                    last = p;
                                }
                            }
                        }
                    }
                }
            }
            Assert.Greater(points, Enough(20000, 6000), "road surface points");
            Assert.AreEqual(
                0,
                through,
                $"{through} of {points} points on roads have ground above the tarmac; worst {worst:0.00} m, {where}. Places:{places}"
            );
        }

        [Test]
        public void RoadsHaveALevelCrossSection()
        {
            foreach (MeshFilter mf in GameObject.Find("Roads").GetComponentsInChildren<MeshFilter>())
            {
                if (mf.name.StartsWith("Junction", StringComparison.Ordinal))
                {
                    continue;
                }

                Vector3[] v = WorldVertices(mf);
                for (int i = 0; i + 1 < v.Length; i += 2)
                {
                    Assert.AreEqual(v[i].y, v[i + 1].y, 0.002f, $"{mf.name} is banked at vertex {i}");
                }
            }
        }

        [Test]
        public void RoadsCrossWaterOnBridges()
        {
            Transform bridges = GameObject.Find("Bridges").transform;
            if (_place == "Elathottam")
            {
                Assert.Ignore("no road crosses water in this square");
            }

            Assert.GreaterOrEqual(bridges.childCount, 1, "Most water crossings have no bridge.");
            foreach (Transform b in bridges)
            {
                Bounds bounds = b.GetComponent<MeshRenderer>().bounds;
                float lowest = float.MaxValue; // somewhere under the deck there must be a channel
                for (int ix = 0; ix <= 8; ix++)
                {
                    for (int iz = 0; iz <= 8; iz++)
                    {
                        lowest = Mathf.Min(
                            lowest,
                            GroundAt(
                                new Vector3(
                                    Mathf.Lerp(bounds.min.x, bounds.max.x, ix / 8f),
                                    0f,
                                    Mathf.Lerp(bounds.min.z, bounds.max.z, iz / 8f)
                                )
                            )
                        );
                    }
                }

                Assert.Less(lowest, bounds.max.y - 1.5f, $"{b.name}: the channel under the deck is filled in");
            }
        }

        [Test]
        public void BridgeDecksStandClearOfTheWater()
        {
            MeshFilter[] water = GameObject.Find("Water").GetComponentsInChildren<MeshFilter>();
            foreach (Transform b in GameObject.Find("Bridges").transform)
            {
                Bounds bounds = b.GetComponent<MeshRenderer>().bounds;
                float nearest = float.MaxValue;
                float level = 0f;
                foreach (MeshFilter mf in water)
                {
                    foreach (Vector3 p in WorldVertices(mf))
                    {
                        float d = (new Vector2(p.x, p.z) - new Vector2(bounds.center.x, bounds.center.z)).sqrMagnitude;
                        if (d < nearest)
                        {
                            nearest = d;
                            level = p.y;
                        }
                    }
                }

                Assert.Greater(bounds.max.y - level, 1.2f, $"{b.name}: the deck is in the water");
            }
        }

        [Test]
        public void EveryRoadIsPavedAlongItsWholeLength()
        {
            // A point on the centre line of every road every two metres. Under each there must be tarmac, at about the height the road is
            // meant to have. A junction built wrongly leaves holes; this is the test that finds them.
            Physics.SyncTransforms();
            Transform roads = GameObject.Find("Roads").transform;
            var samples = roads.GetComponent<OpenWorld.World.RoadSamples>();
            Assert.IsNotNull(samples, "road samples");
            Assert.Greater(samples.Points.Length, Enough(2000, 700), "the roads' centre lines");
            int holes = 0;
            int off = 0;
            string first = "";
            var missing = new System.Collections.Generic.List<Vector3>();
            foreach (Vector3 p in samples.Points)
            {
                if (AtTheSeam(p))
                {
                    continue;
                }

                float best = float.MaxValue;
                foreach (RaycastHit h in Physics.RaycastAll(p + Vector3.up * 4f, Vector3.down, 8f))
                {
                    if (h.collider.transform.IsChildOf(roads))
                    {
                        best = Mathf.Min(best, Mathf.Abs(h.point.y - p.y));
                    }
                }

                if (best == float.MaxValue)
                {
                    missing.Add(p);
                }
                else if (best > 0.45f)
                {
                    off++;
                    if (first.Length == 0)
                    {
                        first = $"surface {best:0.00} m from the road's height at {p}";
                    }
                }
            }
            int all = samples.Points.Length;
            if (missing.Count > 0)
            {
                WithTheNeighbours(missing, p =>
                {
                    if (!Physics.RaycastAll(p + Vector3.up * 4f, Vector3.down, 8f).Any(h => OfARoad(h.collider)))
                    {
                        holes++;
                        first = $" hole at {p};" + (first.Length < 400 ? first : "");
                    }
                });
            }

            Assert.Less(holes, 3, $"{holes} of {all} centre-line points have no tarmac under them; {first}");
            Assert.Less(off, all / 100, $"{off} points have the surface far from the road's own height; {first}");
        }
    }
}
