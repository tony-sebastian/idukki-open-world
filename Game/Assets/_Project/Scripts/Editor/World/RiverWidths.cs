using System.Collections.Generic;
using Idukki.Rules.Water;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>How wide each river and stream is: water gathers on its way down, a road beside it holds it back, a road that crosses gets a longer
    /// bridge.</summary>
    public static class RiverWidths
    {
        internal const float Most = 24f;
        internal const float Cell = 32f;
        internal const float RoadRoom = 1.5f; // metres left between the bank and a road beside it

        public static void Widen(List<Run> waters, List<Run> roads)
        {
            // Which water flows into which: a run's last point lies on another run.
            Dictionary<(int, int), List<int>> on = WhichWatersMeet(waters);

            var length = new float[waters.Count];
            var into = new List<int>[waters.Count];
            for (int w = 0; w < waters.Count; w++)
            {
                for (int i = 1; i < waters[w].Count; i++)
                {
                    length[w] += Vector2.Distance(waters[w].P[i], waters[w].P[i - 1]);
                }

                into[w] = new List<int>();
            }
            for (int w = 0; w < waters.Count; w++)
            {
                if (waters[w].Count > 0 && on.TryGetValue(Rivers.Key(waters[w].P[^1]), out var l))
                {
                    foreach (int o in l)
                    {
                        if (o != w)
                        {
                            into[w].Add(o);
                        }
                    }
                }
            }

            float[] above = HowMuchFlowsIn(waters, length, into);
            Dictionary<(int, int), List<(int run, int idx)>> near = RiversAndRoads.RoadsBySquare(roads);

            float widest = 0f;
            for (int w = 0; w < waters.Count; w++)
            {
                Run water = waters[w];
                int n = water.Count;
                float least = WorldBuild.BedHalf(water);
                float bank = WorldBuild.BankReach(water);
                var half = new float[n];
                float gone = 0f;
                bool river = water.Way.cls == "river";
                _ = GrowsOnItsWay(above, w, water, n, least, half, gone, river); // and no river is a ruled channel
                // Where a road crosses.
                List<(int at, int road, int sample)> crossed = RiversAndRoads.WhereRoadsCross(roads, near, water, n);
                if (river)
                {
                    RiversAndRoads.MakeRoom(water, roads, near, Cell, crossed, bank);
                }

                HeldBackByRoads(roads, near, water, n, least, bank, half, river, crossed);
                // The narrowest within ten metres, then evened out, so that the banks run smoothly in and out.
                float[] low = TheNarrowestNear(n, half);
                widest = EvenTheBed(widest, water, n, low);
            }
            Debug.Log($"IDUKKI_RIVERS widest bed {widest * 2f:0.0} m");
        }

        static float EvenTheBed(float widest, Run water, int n, float[] low)
        {
            water.Bed = new List<float>(n);
            for (int i = 0; i < n; i++)
            {
                float sum = 0f;
                int c = 0;
                for (int k = Mathf.Max(0, i - 5); k <= Mathf.Min(n - 1, i + 5); k++)
                {
                    sum += low[k];
                    c++;
                }
                water.Bed.Add(sum / c);
                widest = Mathf.Max(widest, sum / c);
            }

            return widest;
        }

        static float[] HowMuchFlowsIn(List<Run> waters, float[] length, List<int>[] into)
        {
            var above = new float[waters.Count];
            var order = new List<int>();
            for (int w = 0; w < waters.Count; w++)
            {
                order.Add(w);
            }

            order.Sort((a, b) => Top(b).CompareTo(Top(a)));
            float Top(int w) => waters[w].Count > 0 ? waters[w].H[^1] : 0f;
            foreach (int w in order)
            {
                foreach (int o in into[w])
                {
                    if (Top(o) <= Top(w) + 0.5f)
                    {
                        above[o] += (above[w] + length[w]) / into[w].Count;
                    }
                }
            }

            return above;
        }

        static Dictionary<(int, int), List<int>> WhichWatersMeet(List<Run> waters)
        {
            var on = new Dictionary<(int, int), List<int>>();
            for (int w = 0; w < waters.Count; w++)
            {
                for (int i = 0; i < waters[w].Count; i++)
                {
                    if (waters[w].IsNode[i] || i == 0)
                    {
                        if (!on.TryGetValue(Rivers.Key(waters[w].P[i]), out var l))
                        {
                            on[Rivers.Key(waters[w].P[i])] = l = new List<int>();
                        }

                        if (l.Count == 0 || l[^1] != w)
                        {
                            l.Add(w);
                        }
                    }
                }
            }

            return on;
        }

        static float[] TheNarrowestNear(int n, float[] half)
        {
            var low = new float[n];
            for (int i = 0; i < n; i++)
            {
                low[i] = half[i];
                for (int k = Mathf.Max(0, i - 5); k <= Mathf.Min(n - 1, i + 5); k++)
                {
                    low[i] = Mathf.Min(low[i], half[k]);
                }
            }

            return low;
        }

        static void HeldBackByRoads(
            List<Run> roads,
            Dictionary<(int, int), List<(int run, int idx)>> near,
            Run water,
            int n,
            float least,
            float bank,
            float[] half,
            bool river,
            List<(int at, int road, int sample)> crossed
        )
        {
            for (int i = 0; i < n; i++)
            {
                if (half[i] <= least)
                {
                    continue;
                }

                var k = (Mathf.FloorToInt(water.P[i].x / Cell), Mathf.FloorToInt(water.P[i].y / Cell));
                float room = half[i];
                room = RoomBesideRoads(roads, near, water, bank, crossed, i, k, room);

                half[i] = Mathf.Max(river ? RiverSize.LeastHalf : least, room);
            }
        }

        static float RoomBesideRoads(
            List<Run> roads,
            Dictionary<(int, int), List<(int run, int idx)>> near,
            Run water,
            float bank,
            List<(int at, int road, int sample)> crossed,
            int i,
            (int, int) k,
            float room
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
                            float d =
                                Vector2.Distance(roads[r].P[s], water.P[i])
                                - roads[r].Way.width * 0.5f
                                - bank
                                - RoadRoom
                                - Mathf.Clamp(roads[r].H[s] - water.H[i] - 2f, 0f, 9f) * 0.8f;
                            if (d >= room)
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

                            if (!over)
                            {
                                room = d;
                            }
                        }
                    }
                }
            }

            return room;
        }

        static float GrowsOnItsWay(float[] above, int w, Run water, int n, float least, float[] half, float gone, bool river)
        {
            for (int i = 0; i < n; i++)
            {
                if (i > 0)
                {
                    gone += Vector2.Distance(water.P[i], water.P[i - 1]);
                }

                float km = (above[w] + gone) * 0.001f;
                half[i] =
                    river ? RiverSize.RiverHalf(km)
                    : water.Way.cls == "stream" ? RiverSize.StreamHalf(km)
                    : least;
                half[i] *= 0.88f + 0.30f * Mathf.PerlinNoise(water.P[i].x * 0.021f + 7f, water.P[i].y * 0.021f + 3f);
            }

            return gone;
        }
    }
}
