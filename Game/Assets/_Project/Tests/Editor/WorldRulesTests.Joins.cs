using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Idukki.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using StringComparison = System.StringComparison;

namespace Idukki.Tests
{
    public sealed partial class WorldRulesTests
    {
        // Junctions are one surface through the cut-back ends of their roads, so two things must hold: the rim of every junction
        // lies exactly on the ends of the road strips it joins, and wherever two road surfaces do still lie over each other (roads
        // running side by side) there is no step between them.
        [Test]
        public void RoadsThatMeetHaveNoStepBetweenThem()
        {
            // Where two road surfaces overlap on the map and are within a metre of each other in height they are meant to be one
            // surface (a join); further apart they are separate levels (hairpin legs) and are not this test's business.
            Physics.SyncTransforms();
            Transform roads = GameObject.Find("Roads").transform;
            OverlappingRoadsLieLevel(roads);
            // A road strip that ends at a junction built as one surface ends exactly on that junction's rim: the two corners of the
            // strip's end are corners of the junction, to the centimetre, so there is neither a gap nor an overlap along the seam.
            List<MeshFilter> junctions = StripsEndAtTheirJunctions();
            var strips = new List<MeshFilter>();
            foreach (MeshFilter mf in roads.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.name == "Junction")
                {
                    junctions.Add(mf);
                }
                else if (!mf.name.StartsWith("Junction", StringComparison.Ordinal))
                {
                    strips.Add(mf);
                }
            }
            int ends = 0;
            int loose = 0;
            string where = "";
            foreach (MeshFilter strip in strips)
            {
                Vector3[] v = strip.sharedMesh.vertices;
                if (v.Length < 4)
                {
                    continue;
                }

                foreach (int k in new[] { 0, 1, v.Length - 2, v.Length - 1 })
                {
                    bool near = false;
                    bool met = false;
                    foreach (MeshFilter junction in junctions)
                    {
                        Bounds b = junction.sharedMesh.bounds;
                        b.Expand(new Vector3(0.1f, 2f, 0.1f));
                        if (!b.Contains(v[k]))
                        {
                            continue;
                        }

                        near = true;
                        foreach (Vector3 q in junction.sharedMesh.vertices)
                        {
                            if ((q - v[k]).sqrMagnitude < 0.03f * 0.03f)
                            {
                                met = true;
                                break;
                            }
                        }

                        if (met)
                        {
                            break;
                        }
                    }
                    if (!near)
                    {
                        continue;
                    }

                    ends++;
                    if (!met)
                    {
                        loose++;
                        if (where.Length < 200)
                        {
                            where += $" {strip.name} {v[k]}";
                        }
                    }
                }
            }
            Assert.GreaterOrEqual(junctions.Count, Junctions, "junctions built as one surface");
            Assert.GreaterOrEqual(ends, junctions.Count * 3, "road strips that end at those junctions");
            Assert.Less(
                loose,
                Mathf.Max(4, ends / 25),
                $"{loose} of {ends} corners of road strips at a junction are not on the junction's rim:{where}"
            );
        }

        static List<MeshFilter> StripsEndAtTheirJunctions()
        {
            return new List<MeshFilter>();
        }

        void OverlappingRoadsLieLevel(Transform roads)
        {
            int joins = 0;
            int steps = 0;
            string worst = "";
            string places = "";
            float worstGap = 0f;
            foreach (MeshFilter road in roads.GetComponentsInChildren<MeshFilter>())
            {
                LookForSteps(road, roads, ref joins, ref steps, ref worstGap, ref worst, ref places);
            }
            // Known and recorded (docs/BACKLOG.md, 10b): none where the game starts; in the towns, where many roads run close together, some are left. The
            // limits hold the line; lower them as they go.
            int allowed = _place switch
            {
                _ => 1,
            };
            Debug.Log(
                $"IDUKKI_ROAD_STEPS {steps} of {joins} points where road surfaces overlap have a step over 15 cm; worst {worstGap:0.00} "
                    + $"m, {worst}. All of them:{places}"
            );
            Assert.Less(
                steps,
                allowed,
                $"{steps} of {joins} points where road surfaces overlap have a step over 15 cm; worst {worstGap:0.00} m, {worst}"
            );
        }

        static void LookForSteps(
            MeshFilter road,
            Transform roads,
            ref int joins,
            ref int steps,
            ref float worstGap,
            ref string worst,
            ref string places
        )
        {
            Vector3[] v = WorldVertices(road);
            for (int i = 0; i < v.Length; i += 5)
            {
                float lo = float.MaxValue;
                float hi = float.MinValue;
                int surfaces = 0;
                foreach (RaycastHit h in Physics.RaycastAll(v[i] + Vector3.up * 3f, Vector3.down, 6f))
                {
                    if (h.collider.transform.IsChildOf(roads))
                    {
                        surfaces++;
                        lo = Mathf.Min(lo, h.point.y);
                        hi = Mathf.Max(hi, h.point.y);
                    }
                }

                if (surfaces < 2 || hi - lo >= 1f)
                {
                    continue;
                }

                joins++;
                if (hi - lo > 0.15f)
                {
                    steps++;
                    if (hi - lo > worstGap)
                    {
                        worstGap = hi - lo;
                        worst = $"{road.name} at {v[i]}";
                    }
                    if (places.Length < 1200)
                    {
                        places += $" [{hi - lo:0.00} m at east {v[i].x:0}, north {v[i].z:0}:";
                        foreach (RaycastHit h in Physics.RaycastAll(v[i] + Vector3.up * 3f, Vector3.down, 6f))
                        {
                            if (h.collider.transform.IsChildOf(roads))
                            {
                                places += $" {h.collider.name} {h.point.y:0.00}";
                            }
                        }

                        places += "]";
                    }
                }
            }
        }

        // What a driver feels: along the middle of every road, over junctions too, the slope of the tar never changes suddenly.
        [Test]
        public void EveryRoadIsSmoothToDriveAlong()
        {
            Physics.SyncTransforms();
            Transform roads = GameObject.Find("Roads").transform;
            Vector3[] p = roads.GetComponent<RoadSamples>().Points;
            var bends = new System.Collections.Generic.List<(float bend, Vector3 at)>();
            float Top(Vector3 at)
            {
                float best = float.NaN;
                float near = 0.6f;
                foreach (RaycastHit h in Physics.RaycastAll(at + Vector3.up * 3f, Vector3.down, 6f))
                {
                    if (h.collider.transform.IsChildOf(roads) && Mathf.Abs(h.point.y - at.y) < near)
                    {
                        near = Mathf.Abs(h.point.y - at.y);
                        best = h.point.y;
                    }
                }

                return best;
            }
            float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
            var y = new float[p.Length];
            for (int i = 0; i < p.Length; i++)
            {
                y[i] = Top(p[i]);
            }

            for (int i = 1; i + 1 < p.Length; i++)
            {
                float a = Flat(p[i - 1], p[i]);
                float b = Flat(p[i], p[i + 1]);
                if (a > 2.5f || b > 2.5f || a < 1.2f || b < 1.2f || float.IsNaN(y[i - 1]) || float.IsNaN(y[i]) || float.IsNaN(y[i + 1]))
                {
                    continue;
                }
                // Straight ahead, as a wheel feels it: going round a sharp corner on a slope a road's own line turns from uphill to downhill without any crest
                // in the tar.
                float bend = Mathf.Abs((y[i + 1] - y[i]) / b - (y[i] - y[i - 1]) / a);
                if (
                    bend > 0.06f
                    && Vector2.Angle(
                        new Vector2(p[i].x - p[i - 1].x, p[i].z - p[i - 1].z),
                        new Vector2(p[i + 1].x - p[i].x, p[i + 1].z - p[i].z)
                    ) > 12f
                )
                {
                    Vector3 ahead = p[i + 1] - p[i - 1];
                    ahead.y = 0f;
                    ahead = ahead.normalized * 2f;
                    float before = Top(p[i] - ahead);
                    float after = Top(p[i] + ahead);
                    if (!float.IsNaN(before) && !float.IsNaN(after))
                    {
                        bend = Mathf.Abs(after + before - 2f * y[i]) / 2f;
                    }
                }
                bends.Add((bend, p[i]));
            }
            bends.Sort((u, w) => w.bend.CompareTo(u.bend));
            int rough = bends.FindIndex(b => b.bend < 0.06f);
            string worst = "";
            for (int i = 0; i < Mathf.Min(12, bends.Count); i++)
            {
                worst += $" [{bends[i].bend:0.000} at east {bends[i].at.x:0}, north {bends[i].at.z:0} {Names(bends[i].at)}]";
            }

            string Names(Vector3 at)
            {
                string n = "";
                foreach (RaycastHit h in Physics.RaycastAll(at + Vector3.up * 3f, Vector3.down, 6f))
                {
                    n += h.collider.name + " " + (h.point.y - at.y).ToString("0.00", CultureInfo.InvariantCulture) + ",";
                }

                return n;
            }
            Debug.Log(
                $"IDUKKI_RIDE {_place}: {rough} of {bends.Count} points where the slope changes by more than 6% within 2 m; the worst:{worst}"
            );
            Assert.Greater(bends.Count, Enough(2000, 700));
            Assert.Less(rough, bends.Count / 300, "sudden changes of slope" + worst);
            Assert.Less(
                bends[0].bend,
                0.12f,
                "the sharpest: a steep lane may meet a road with a crest or dip of some 17 m radius, no less" + worst
            );
        }

        [Test]
        public void TheMainRoadIsPainted()
        {
            GameObject markings = GameObject.Find("Road Markings");
            Assert.IsNotNull(markings, "road markings");
            Assert.Greater(markings.transform.childCount, Enough(5, 2), "centre and edge lines along the main road");
            Physics.SyncTransforms();
            var beyond = new System.Collections.Generic.List<(string name, Vector3 at)>();
            foreach (MeshFilter line in markings.GetComponentsInChildren<MeshFilter>()) // paint lies on a road or a bridge deck: not in the air, not buried
            {
                Vector3 v = line.transform.TransformPoint(line.sharedMesh.vertices[0]);
                if (!Physics.Raycast(v + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 1.5f))
                {
                    beyond.Add((line.name, v));
                    continue;
                }
                if (hit.distance - 0.5f < -0.02f || hit.distance - 0.5f > 0.15f)
                {
                    beyond.Add((line.name, v));
                }
            }
            if (beyond.Count > 0)
            {
                WithTheNeighbours(beyond.Select(b => b.at), v =>
                {
                    if (
                        Physics.Raycast(v + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 1.5f)
                        && hit.distance - 0.5f >= -0.02f
                        && hit.distance - 0.5f <= 0.15f
                    )
                    {
                        return;
                    }

                    string name = beyond.First(b => b.at == v).name;
                    string all = "";
                    foreach (RaycastHit h in Physics.RaycastAll(v + Vector3.up * 5f, Vector3.down, 12f))
                    {
                        all += $" {h.collider.name}@{h.point.y:0.00}";
                    }

                    Assert.Fail($"{name} at {v}: the paint does not lie on a road. Everything on that vertical:{all}");
                });
            }
        }
    }
}
