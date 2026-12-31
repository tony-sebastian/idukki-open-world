using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>Roads that meet, join or lie over one another come to the same height there.</summary>
    public static class RoadLevels
    {
        // further apart than this in height, two roads are not one surface (the legs of a hairpin)
        const float SeparateLevels = 1f;

        // samples (80 m) over which an end correction dies away
        const int Fade = 40;

        /// <summary>
        /// Roads that share an OpenStreetMap node must meet at one height. Each shared node gets the average height of the
        /// roads through it, and every road is bent smoothly to pass through its junction heights.
        /// </summary>
        public static List<Junction> JoinAtJunctions(List<Run> runs)
        {
            var nodes = new Dictionary<long, List<(int run, int idx)>>();
            for (int r = 0; r < runs.Count; r++)
            {
                for (int i = 0; i < runs[r].Count; i++)
                {
                    if (runs[r].IsNode[i])
                    {
                        long key = ((long)Mathf.RoundToInt(runs[r].P[i].x * 4f) << 32) ^ (uint)Mathf.RoundToInt(runs[r].P[i].y * 4f);
                        if (!nodes.TryGetValue(key, out var list))
                        {
                            nodes[key] = list = new List<(int, int)>();
                        }

                        list.Add((r, i));
                    }
                }
            }

            var pinned = new Dictionary<int, SortedDictionary<int, float>>();
            var junctions = new List<Junction>();
            foreach (var list in nodes.Values)
            {
                var distinct = new HashSet<int>();
                foreach (var e in list)
                {
                    distinct.Add(e.run);
                }

                if (distinct.Count < 2)
                {
                    continue;
                }

                PinAt(runs, pinned, junctions, list);
            }
            foreach (var kv in pinned)
            {
                EaseBetweenPins(runs, kv);
            }
            return junctions;
        }

        static void EaseBetweenPins(List<Run> runs, KeyValuePair<int, SortedDictionary<int, float>> kv)
        {
            Run r = runs[kv.Key];
            var idxs = new List<int>(kv.Value.Keys);
            var delta = new float[r.Count];
            for (int i = 0; i < r.Count; i++)
            {
                int hi = idxs.BinarySearch(i);
                if (hi < 0)
                {
                    hi = ~hi;
                }

                if (hi == 0)
                {
                    delta[i] = kv.Value[idxs[0]] * Mathf.SmoothStep(0, 1, 1f - Mathf.Min(1f, (idxs[0] - i) / (float)Fade));
                }
                else if (hi >= idxs.Count)
                {
                    delta[i] = kv.Value[idxs[^1]] * Mathf.SmoothStep(0, 1, 1f - Mathf.Min(1f, (i - idxs[^1]) / (float)Fade));
                }
                else
                {
                    int a = idxs[hi - 1];
                    int b = idxs[hi];
                    delta[i] =
                        a == b ? kv.Value[a] : Mathf.Lerp(kv.Value[a], kv.Value[b], Mathf.SmoothStep(0, 1, (i - a) / (float)(b - a)));
                }
            }
            for (int i = 0; i < r.Count; i++)
            {
                r.H[i] += delta[i];
            }
        }

        static void PinAt(
            List<Run> runs,
            Dictionary<int, SortedDictionary<int, float>> pinned,
            List<Junction> junctions,
            List<(int run, int idx)> list
        )
        {
            float avg = 0;
            float width = 0;
            foreach (var (run, idx) in list)
            {
                avg += runs[run].H[idx];
                width = Mathf.Max(width, runs[run].Way.width);
            }
            avg /= list.Count;
            foreach (var (run, idx) in list)
            {
                if (!pinned.TryGetValue(run, out var map))
                {
                    pinned[run] = map = new SortedDictionary<int, float>();
                }

                map[idx] = avg - runs[run].H[idx];
            }
            var first = list[0];
            if (runs[first.run].Inside[first.idx])
            {
                junctions.Add(
                    new Junction
                    {
                        P = runs[first.run].P[first.idx],
                        H = avg,
                        Width = width,
                        Nodes = list,
                    }
                );
            }
        }

        /// <summary>
        /// Two road surfaces that overlap on the map must be one surface. Where a road runs into another (a side road meeting the main
        /// road, two roads parting at a shallow angle) their tarmac overlaps for several metres around the point where they officially
        /// join. Over that overlap the lesser road takes the height of the greater one, and is eased back to its own height over
        /// <paramref name="ease"/> points. The greater road never moves, so the result does not depend on repetition: a road with a
        /// bridge outranks any without, then the wider road, then the one listed first. Roads more than a metre apart in height are
        /// left alone: those are separate levels (the two legs of a hairpin), not one surface.
        /// </summary>
        public static void ConformOverlaps(List<Run> runs, List<Crossing> crossings, int ease = 10)
        {
            const float Cell = 8f;
            int n = runs.Count;
            List<int> order = GreaterRoadsFirst(runs, crossings, n);

            var grid = new Dictionary<(int, int), List<(int run, int idx)>>();
            foreach (int r in order) // greater roads first: each conforms only to roads already final
            {
                Run run = runs[r];
                float half = run.Way.width * 0.5f;
                var delta = new float[run.Count];
                var over = new bool[run.Count];
                bool any = false;
                for (int i = 0; i < run.Count; i++)
                {
                    any = NearestFinalRoad(runs, Cell, grid, run, half, delta, over, any, i);
                }
                EaseAlong(ease, run, delta, over, any);

                for (int i = 0; i < run.Count; i++)
                {
                    var key = (Mathf.FloorToInt(run.P[i].x / Cell), Mathf.FloorToInt(run.P[i].y / Cell));
                    if (!grid.TryGetValue(key, out var list))
                    {
                        grid[key] = list = new List<(int, int)>();
                    }

                    list.Add((r, i));
                }
            }
        }

        static void EaseAlong(int ease, Run run, float[] delta, bool[] over, bool any)
        {
            if (any)
            {
                for (int i = 0; i < run.Count; i++)
                {
                    if (over[i])
                    {
                        run.H[i] += delta[i];
                        continue;
                    }
                    for (int k = 1; k <= ease; k++) // not overlapping: follow the nearest overlapping point, less the further away
                    {
                        int j =
                            i - k >= 0 && over[i - k] ? i - k
                            : i + k < run.Count && over[i + k] ? i + k
                            : -1;
                        if (j >= 0)
                        {
                            run.H[i] += delta[j] * Mathf.SmoothStep(1f, 0f, k / (float)(ease + 1));
                            break;
                        }
                    }
                }
            }
        }

        static bool NearestFinalRoad(
            List<Run> runs,
            float Cell,
            Dictionary<(int, int), List<(int run, int idx)>> grid,
            Run run,
            float half,
            float[] delta,
            bool[] over,
            bool any,
            int i
        )
        {
            int cx = Mathf.FloorToInt(run.P[i].x / Cell);
            int cy = Mathf.FloorToInt(run.P[i].y / Cell);
            float best = float.MaxValue;
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (grid.TryGetValue((cx + dx, cy + dy), out var list))
                    {
                        foreach ((int other, int idx) in list)
                        {
                            float reach = (half + runs[other].Way.width * 0.5f) * 0.9f;
                            float d = (runs[other].P[idx] - run.P[i]).sqrMagnitude;
                            if (d < reach * reach && d < best && Mathf.Abs(runs[other].H[idx] - run.H[i]) < SeparateLevels)
                            {
                                best = d;
                                delta[i] = runs[other].H[idx] - run.H[i];
                                over[i] = true;
                                any = true;
                            }
                        }
                    }
                }
            }

            return any;
        }

        static List<int> GreaterRoadsFirst(List<Run> runs, List<Crossing> crossings, int n)
        {
            var rank = new float[n];
            for (int r = 0; r < n; r++)
            {
                rank[r] = runs[r].Way.width * 10f - r * 0.001f;
            }

            if (crossings != null)
            {
                foreach (Crossing c in crossings)
                {
                    rank[c.Run] += 1000f;
                }
            }

            var order = new List<int>();
            for (int r = 0; r < n; r++)
            {
                order.Add(r);
            }

            order.Sort((x, y) => rank[y].CompareTo(rank[x]));
            return order;
        }

        /// <summary>The height of the nearest of a junction's own roads at a point: along each road through one of its nodes, <paramref name="along"/> samples
        /// either way.</summary>
        public static float HeightOnRoads(List<Run> runs, List<(int run, int idx)> nodes, Vector2 p, float otherwise, int along = 8)
        {
            float best = float.MaxValue;
            float h = otherwise;
            if (nodes == null)
            {
                return h;
            }

            foreach (var (run, idx) in nodes)
            {
                Run r = runs[run];
                for (int s = Mathf.Max(0, idx - along); s < Mathf.Min(r.Count - 1, idx + along); s++)
                {
                    Vector2 a = r.P[s];
                    Vector2 ab = r.P[s + 1] - a;
                    float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                    float d = (a + ab * t - p).sqrMagnitude;
                    if (d < best)
                    {
                        best = d;
                        h = Mathf.Lerp(r.H[s], r.H[s + 1], t);
                    }
                }
            }
            return h;
        }
    }
}
