using System.Collections.Generic;
using Idukki.Rules.Water;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>Where roads cross a river, and how a river moves over for a road that runs beside it.</summary>
    public static class RiversAndRoads
    {
        internal static Dictionary<(int, int), List<(int run, int idx)>> RoadsBySquare(List<Run> roads)
        {
            var near = new Dictionary<(int, int), List<(int run, int idx)>>();
            for (int r = 0; r < roads.Count; r++)
            {
                for (int i = 0; i < roads[r].Count; i++)
                {
                    var k = (Mathf.FloorToInt(roads[r].P[i].x / RiverWidths.Cell), Mathf.FloorToInt(roads[r].P[i].y / RiverWidths.Cell));
                    if (!near.TryGetValue(k, out var l))
                    {
                        near[k] = l = new List<(int, int)>();
                    }

                    l.Add((r, i));
                }
            }

            return near;
        }

        internal static List<(int at, int road, int sample)> WhereRoadsCross(
            List<Run> roads,
            Dictionary<(int, int), List<(int run, int idx)>> near,
            Run water,
            int n
        )
        {
            var crossed = new List<(int at, int road, int sample)>();
            for (int i = 0; i + 1 < n; i++)
            {
                var k = (Mathf.FloorToInt(water.P[i].x / RiverWidths.Cell), Mathf.FloorToInt(water.P[i].y / RiverWidths.Cell));
                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dz = -1; dz <= 1; dz++)
                    {
                        if (near.TryGetValue((k.Item1 + dx, k.Item2 + dz), out var l))
                        {
                            foreach (var (r, s) in l)
                            {
                                if (
                                    s + 1 < roads[r].Count
                                    && (roads[r].P[s] - water.P[i]).sqrMagnitude < 16f
                                    && Meet(water.P[i], water.P[i + 1], roads[r].P[s], roads[r].P[s + 1])
                                )
                                {
                                    crossed.Add((i, r, s));
                                }
                            }
                        }
                    }
                }
            }

            return crossed;
        }

        static bool Meet(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            static float Side(Vector2 p, Vector2 q, Vector2 r) => (q.x - p.x) * (r.y - p.y) - (q.y - p.y) * (r.x - p.x);
            return Side(a, b, c) * Side(a, b, d) <= 0f && Side(c, d, a) * Side(c, d, b) <= 0f;
        }

        // The map draws a river as a line that is good to some ten metres. Where that puts it at the foot of a road's bank, the line moves over, away from the
        // road.
        internal static void MakeRoom(
            Run water,
            List<Run> roads,
            Dictionary<(int, int), List<(int run, int idx)>> near,
            float cell,
            List<(int at, int road, int sample)> crossed,
            float bank
        )
        {
            int n = water.Count;
            var push = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                float worst = 0f;
                Vector2 away = Vector2.zero;
                Vector2 along = (water.P[Mathf.Min(n - 1, i + 2)] - water.P[Mathf.Max(0, i - 2)]).normalized;
                Vector2 side = new Vector2(-along.y, along.x);
                var k = (Mathf.FloorToInt(water.P[i].x / cell), Mathf.FloorToInt(water.P[i].y / cell));
                NearestRoadPushes(water, roads, near, crossed, bank, i, ref worst, ref away, side, k);

                float ends = Mathf.Clamp01(Mathf.Min(i, n - 1 - i) / 10f);
                foreach (var (at, _, _) in crossed)
                {
                    ends = Mathf.Min(ends, Mathf.Clamp01((Mathf.Abs(at - i) - 3) / 8f));
                }

                push[i] = away * (Mathf.Min(worst, RiverWidths.Most) * ends);
            }
            push = SmoothPush(n, push);
            for (int i = 0; i < n; i++)
            {
                water.P[i] += push[i];
            }
        }

        static Vector2[] SmoothPush(int n, Vector2[] push)
        {
            for (int pass = 0; pass < 12; pass++)
            {
                var next = (Vector2[])push.Clone();
                for (int i = 1; i + 1 < n; i++)
                {
                    next[i] = (push[i - 1] + 2f * push[i] + push[i + 1]) * 0.25f;
                }

                push = next;
            }

            return push;
        }

        static void NearestRoadPushes(
            Run water,
            List<Run> roads,
            Dictionary<(int, int), List<(int run, int idx)>> near,
            List<(int at, int road, int sample)> crossed,
            float bank,
            int i,
            ref float worst,
            ref Vector2 away,
            Vector2 side,
            (int, int) k
        )
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dz = -1; dz <= 1; dz++)
                {
                    if (near.TryGetValue((k.Item1 + dx, k.Item2 + dz), out var l))
                    {
                        foreach (var (r, s) in l)
                        {
                            Vector2 off = water.P[i] - roads[r].P[s];
                            float need =
                                roads[r].Way.width * 0.5f
                                + bank
                                + RiverWidths.RoadRoom
                                + RiverSize.LeastHalf
                                + 3f
                                + Mathf.Clamp(roads[r].H[s] - water.H[i] - 2f, 0f, 9f) * 0.9f
                                - off.magnitude;
                            if (need <= worst)
                            {
                                continue;
                            }

                            bool over = false;
                            foreach (var (at, road, sample) in crossed)
                            {
                                if (road == r && Mathf.Abs(at - i) < 24 && Mathf.Abs(sample - s) < 13)
                                {
                                    over = true;
                                    break;
                                }
                            }

                            if (over)
                            {
                                continue;
                            }

                            worst = need;
                            away = side * Mathf.Sign(Vector2.Dot(off, side));
                        }
                    }
                }
            }
        }
    }
}
