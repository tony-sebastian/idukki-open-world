using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Planning
{
    /// <summary>How a river comes down: in level pools with short rapids between them; a stream comes down to the water it flows into.</summary>
    public static class RiverLevels
    {
        const float LongestPool = 110f;
        const float Shortest = 26f;
        const float PoolSlope = 0.001f;
        const float Drop = 0.8f;

        /// <summary>
        /// A mountain river does not slide down an even ramp: it lies in long, nearly level pools and drops from one to the next over short rapids. The ends of
        /// each river stay at their heights; a pool lies at the height of its lower end, so that the water is cut into the ground and never stands above it.
        /// A stream comes down to the water it flows into.
        /// </summary>
        public static void PoolsAndRapids(List<Run> waters)
        {
            var surface = new Dictionary<(int, int), float>();
            foreach (Run w in waters)
            {
                if (w.Way.cls != "river" || w.Count < 8)
                {
                    continue;
                }

                float[] h = w.H.ToArray();
                float[] to = (float[])h.Clone();
                int from = 0;
                _ = StepDown(w, h, to, from);
                for (int i = 0; i < w.Count; i++)
                {
                    w.H[i] = i > 0 ? Mathf.Min(to[i], w.H[i - 1]) : to[i];
                    surface[RiverBeds.Key(w.P[i])] = w.H[i];
                }
            }
            foreach (Run w in waters)
            {
                if (w.Way.cls == "river" || w.Count < 2 || !surface.TryGetValue(RiverBeds.Key(w.P[^1]), out float level))
                {
                    continue;
                }

                ComeDownTo(w, level);
            }
        }

        static void ComeDownTo(Run w, float level)
        {
            float off = level - w.H[^1];
            int n = Mathf.Min(10, w.Count - 1);
            for (int k = 0; k <= n; k++)
            {
                int i = w.Count - 1 - k;
                w.H[i] += off * (1f - (float)k / (n + 1));
            }
            w.H[^1] = level;
            for (int i = w.Count - 2; i >= 0 && w.H[i] < w.H[i + 1]; i--)
            {
                w.H[i] = w.H[i + 1];
            }

            for (int i = 1; i < w.Count; i++)
            {
                w.H[i] = Mathf.Min(w.H[i], w.H[i - 1]);
            }
        }

        static int StepDown(Run w, float[] h, float[] to, int from)
        {
            while (from < w.Count - 1)
            {
                float gone = 0f;
                int end = from;
                while (end < w.Count - 1 && gone < LongestPool && (gone < Shortest || h[from] - h[end] < Drop))
                {
                    end++;
                    gone += Vector2.Distance(w.P[end], w.P[end - 1]);
                }
                if (w.Count - 1 - end < 6)
                {
                    end = w.Count - 1;
                }
                float whole = 0f;
                for (int i = from + 1; i <= end; i++)
                {
                    whole += Vector2.Distance(w.P[i], w.P[i - 1]);
                }

                float fall = h[from] - h[end];
                float rapid = Mathf.Min(whole, Mathf.Max(8f, fall * 7f));
                float calm = Mathf.Min(fall, (whole - rapid) * PoolSlope);
                float along = 0f;
                for (int i = from + 1; i <= end; i++)
                {
                    along += Vector2.Distance(w.P[i], w.P[i - 1]);
                    to[i] =
                        along < rapid
                            ? Mathf.Lerp(h[from], h[end] + calm, Smooth(along / rapid))
                            : h[end] + calm * (1f - (along - rapid) / Mathf.Max(0.01f, whole - rapid));
                }
                from = end;
            }

            return from;
        }

        static float Smooth(float t) => t * t * (3f - 2f * t);

        /// <summary>
        /// Where a stream reaches a river it is the river that is wet from bank to bank: the last points of the stream lie hidden just under the river's
        /// surface
        /// with no bed of their own, and the stream comes down to that level before the bank.
        /// </summary>
        public static void Mouths(List<Run> waters)
        {
            const float Cell = 24f;
            var near = new Dictionary<(int, int), List<(Vector2 p, float h, float half)>>();
            foreach (Run w in waters)
            {
                if (w.Way.cls == "river")
                {
                    for (int i = 0; i < w.Count; i++)
                    {
                        var k = (Mathf.FloorToInt(w.P[i].x / Cell), Mathf.FloorToInt(w.P[i].y / Cell));
                        if (!near.TryGetValue(k, out var l))
                        {
                            near[k] = l = new List<(Vector2, float, float)>();
                        }

                        l.Add((w.P[i], w.H[i], w.Bed[i] + WorldWindow.BankReach(w) * 0.55f));
                    }
                }
            }

            foreach (Run w in waters)
            {
                if (w.Way.cls == "river")
                {
                    continue;
                }

                for (int i = w.Count - 1; i >= 0; i--)
                {
                    float best,
                        level;
                    RiverOver(Cell, near, w, i, out best, out level);

                    if (best < float.MaxValue)
                    {
                        w.Bed[i] = 0f;
                        w.H[i] = level - 0.06f;
                    }
                    else if (i + 1 < w.Count && w.H[i] - w.H[i + 1] > 0.7f && w.Bed[Mathf.Min(w.Count - 1, i + 9)] == 0f)
                    {
                        w.H[i] = w.H[i + 1] + 0.7f;
                    }
                }
                for (int i = 1; i < w.Count; i++)
                {
                    w.H[i] = Mathf.Min(w.H[i], w.H[i - 1]);
                }
            }
        }

        static void RiverOver(
            float Cell,
            Dictionary<(int, int), List<(Vector2 p, float h, float half)>> near,
            Run w,
            int i,
            out float best,
            out float level
        )
        {
            int cx = Mathf.FloorToInt(w.P[i].x / Cell);
            int cz = Mathf.FloorToInt(w.P[i].y / Cell);
            best = float.MaxValue;
            level = 0f;
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dz = -1; dz <= 1; dz++)
                {
                    if (near.TryGetValue((cx + dx, cz + dz), out var l))
                    {
                        foreach (var (p, h, half) in l)
                        {
                            float d = (p - w.P[i]).sqrMagnitude;
                            if (d < half * half && d < best)
                            {
                                best = d;
                                level = h;
                            }
                        }
                    }
                }
            }
        }

        /// <summary>A river that a dam stops ends in the lake behind it and begins again at the foot of the wall.</summary>
        public static IEnumerable<Run> CutAtDams(Run r, WorldRegion world)
        {
            if (world.dams == null || world.dams.Length == 0)
            {
                yield return r;
                yield break;
            }
            Run part = null;
            for (int i = 0; i < r.Count; i++)
            {
                bool inWall = false;
                foreach (Dam dam in world.dams)
                {
                    if (Mathf.Abs(dam.P(0).x - r.P[i].x) > 900f || Mathf.Abs(dam.P(0).y - r.P[i].y) > 900f)
                    {
                        continue;
                    }

                    dam.Place(r.P[i], out float s, out float d);
                    if (d > -45f && d < dam.toe * 0.72f && s > -10f && s < dam.Length + 10f)
                    {
                        inWall = true;
                        break;
                    }
                }
                if (inWall)
                {
                    if (part != null && part.Count > 1)
                    {
                        yield return part;
                    }

                    part = null;
                    continue;
                }
                part ??= new Run { Way = r.Way, Gone = r.Gone };
                part.P.Add(r.P[i]);
                part.H.Add(r.H[i]);
                part.Inside.Add(r.Inside[i]);
                part.IsNode.Add(r.IsNode[i]);
            }
            if (part != null && part.Count > 1)
            {
                yield return part;
            }
        }
    }
}
