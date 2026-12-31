using System.Collections.Generic;
using System.Linq;
using Idukki.Editor.Art;
using Idukki.Rules.Water;
using Idukki.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    /// <summary>
    /// How wide each river and stream is, and its surface. The map gives only a line and a kind. Water gathers on its way down, so a stream grows with the
    /// length of
    /// all the streams above it; a road that runs beside it holds it back, a road that crosses it gets a longer bridge.
    /// </summary>
    public static class Rivers
    {
        const float RoadRoom = 1.5f; // metres left between the bank and a road beside it
        public const int Across = 9; // points across the surface

        public static void Widen(List<Run> waters, List<Run> roads)
        {
            static (int, int) Key(Vector2 p) => (Mathf.RoundToInt(p.x * 2f), Mathf.RoundToInt(p.y * 2f));
            // Which water flows into which: a run's last point lies on another run.
            var on = new Dictionary<(int, int), List<int>>();
            for (int w = 0; w < waters.Count; w++)
            {
                for (int i = 0; i < waters[w].Count; i++)
                {
                    if (waters[w].IsNode[i] || i == 0)
                    {
                        if (!on.TryGetValue(Key(waters[w].P[i]), out var l))
                        {
                            on[Key(waters[w].P[i])] = l = new List<int>();
                        }

                        if (l.Count == 0 || l[^1] != w)
                        {
                            l.Add(w);
                        }
                    }
                }
            }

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
                if (waters[w].Count > 0 && on.TryGetValue(Key(waters[w].P[^1]), out var l))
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

            const float Cell = 32f;
            var near = new Dictionary<(int, int), List<(int run, int idx)>>();
            for (int r = 0; r < roads.Count; r++)
            {
                for (int i = 0; i < roads[r].Count; i++)
                {
                    var k = (Mathf.FloorToInt(roads[r].P[i].x / Cell), Mathf.FloorToInt(roads[r].P[i].y / Cell));
                    if (!near.TryGetValue(k, out var l))
                    {
                        near[k] = l = new List<(int, int)>();
                    }

                    l.Add((r, i));
                }
            }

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
                } // and no river is a ruled channel
                // Where a road crosses.
                var crossed = new List<(int at, int road, int sample)>();
                for (int i = 0; i + 1 < n; i++)
                {
                    var k = (Mathf.FloorToInt(water.P[i].x / Cell), Mathf.FloorToInt(water.P[i].y / Cell));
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
                if (river)
                {
                    MakeRoom(water, roads, near, Cell, crossed, bank);
                }

                for (int i = 0; i < n; i++)
                {
                    if (half[i] <= least)
                    {
                        continue;
                    }

                    var k = (Mathf.FloorToInt(water.P[i].x / Cell), Mathf.FloorToInt(water.P[i].y / Cell));
                    float room = half[i];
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

                    half[i] = Mathf.Max(river ? RiverSize.LeastHalf : least, room);
                }
                // The narrowest within ten metres, then evened out, so that the banks run smoothly in and out.
                var low = new float[n];
                for (int i = 0; i < n; i++)
                {
                    low[i] = half[i];
                    for (int k = Mathf.Max(0, i - 5); k <= Mathf.Min(n - 1, i + 5); k++)
                    {
                        low[i] = Mathf.Min(low[i], half[k]);
                    }
                }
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
            }
            Debug.Log($"IDUKKI_RIVERS widest bed {widest * 2f:0.0} m");
        }

        /// <summary>
        /// A mountain river does not slide down an even ramp: it lies in long, nearly level pools and drops from one to the next over short rapids. The ends of
        /// each river stay at their heights; a pool lies at the height of its lower end, so that the water is cut into the ground and never stands above it.
        /// A stream comes down to the water it flows into.
        /// </summary>
        public static void PoolsAndRapids(List<Run> waters)
        {
            const float Drop = 0.8f;
            const float PoolSlope = 0.001f;
            const float Shortest = 26f;
            const float LongestPool = 110f;
            static (int, int) Key(Vector2 p) => (Mathf.RoundToInt(p.x * 2f), Mathf.RoundToInt(p.y * 2f));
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
                for (int i = 0; i < w.Count; i++)
                {
                    w.H[i] = i > 0 ? Mathf.Min(to[i], w.H[i - 1]) : to[i];
                    surface[Key(w.P[i])] = w.H[i];
                }
            }
            foreach (Run w in waters)
            {
                if (w.Way.cls == "river" || w.Count < 2 || !surface.TryGetValue(Key(w.P[^1]), out float level))
                {
                    continue;
                }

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
            static float Smooth(float t) => t * t * (3f - 2f * t);
        }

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

                        l.Add((w.P[i], w.H[i], w.Bed[i] + WorldBuild.BankReach(w) * 0.55f));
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
                    int cx = Mathf.FloorToInt(w.P[i].x / Cell);
                    int cz = Mathf.FloorToInt(w.P[i].y / Cell);
                    float best = float.MaxValue;
                    float level = 0f;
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

        static bool Meet(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            static float Side(Vector2 p, Vector2 q, Vector2 r) => (q.x - p.x) * (r.y - p.y) - (q.y - p.y) * (r.x - p.x);
            return Side(a, b, c) * Side(a, b, d) <= 0f && Side(c, d, a) * Side(c, d, b) <= 0f;
        }

        // The map draws a river as a line that is good to some ten metres. Where that puts it at the foot of a road's bank, the line moves over, away from the
        // road.
        static void MakeRoom(
            Run water,
            List<Run> roads,
            Dictionary<(int, int), List<(int run, int idx)>> near,
            float cell,
            List<(int at, int road, int sample)> crossed,
            float bank
        )
        {
            const float Most = 24f;
            int n = water.Count;
            var push = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                float worst = 0f;
                Vector2 away = Vector2.zero;
                Vector2 along = (water.P[Mathf.Min(n - 1, i + 2)] - water.P[Mathf.Max(0, i - 2)]).normalized;
                Vector2 side = new Vector2(-along.y, along.x);
                var k = (Mathf.FloorToInt(water.P[i].x / cell), Mathf.FloorToInt(water.P[i].y / cell));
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
                                    + RoadRoom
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

                float ends = Mathf.Clamp01(Mathf.Min(i, n - 1 - i) / 10f);
                foreach (var (at, _, _) in crossed)
                {
                    ends = Mathf.Min(ends, Mathf.Clamp01((Mathf.Abs(at - i) - 3) / 8f));
                }

                push[i] = away * (Mathf.Min(worst, Most) * ends);
            }
            for (int pass = 0; pass < 12; pass++)
            {
                var next = (Vector2[])push.Clone();
                for (int i = 1; i + 1 < n; i++)
                {
                    next[i] = (push[i - 1] + 2f * push[i] + push[i + 1]) * 0.25f;
                }

                push = next;
            }
            for (int i = 0; i < n; i++)
            {
                water.P[i] += push[i];
            }
        }

        /// <summary>How deep the bed is cut under the surface: pools and shallows by turns, deeper where it is wide. By the place in the world, so both sides
        /// of a seam agree.</summary>
        public static float Depth(Run water, int i, Vector2 shift)
        {
            Vector2 p = water.P[i] + shift;
            float pool = Mathf.PerlinNoise(p.x * 0.017f + 40f, p.y * 0.017f + 90f);
            return water.Way.cls == "river" ? RiverSize.RiverDepth(pool) : RiverSize.StreamDepth(WorldBuild.BedHalf(water, i), pool);
        }

        /// <summary>
        /// The surface of a stretch, bank to bank. For the shader each point carries how deep the water is there (red), how white it runs (green), and the
        /// current.
        /// </summary>
        public static Mesh Surface(WorldBuild build, Run water, int start, int end, int spanStart, int spanEnd)
        {
            int across = Across;
            int n = end - start + 1;
            var v = new Vector3[n * across];
            var c = new Color[v.Length];
            var uv = new Vector2[v.Length];
            var flow = new Vector2[v.Length];
            var t = new int[(n - 1) * (across - 1) * 6];
            float gone = water.Gone;
            for (int i = 1; i <= start; i++)
            {
                gone += Vector2.Distance(water.P[i], water.P[i - 1]);
            }
            // A stream that comes from no other water comes out of the ground: a thread at first, not a sheet cut off square.
            bool poured = Waterfall.Feeds(build, water.P[0]),
                spring =
                    water.Way.cls != "river"
                    && !poured
                    && !build.Waters.Any(o => o != water && o.P.Any(q => (q - water.P[0]).sqrMagnitude < 64f));
            float head = 0f;
            for (int i = 1; i <= start && head < 12f; i++)
            {
                head += Vector2.Distance(water.P[i], water.P[i - 1]);
            }

            for (int k = 0; k < n; k++)
            {
                int s = start + k;
                if (k > 0)
                {
                    float step = Vector2.Distance(water.P[s], water.P[s - 1]);
                    gone += step;
                    head += step;
                }
                float grown = spring ? Mathf.SmoothStep(0f, 1f, head / 8f) : 1f;
                float calm = poured ? Mathf.SmoothStep(0f, 1f, head / 18f) : 1f;
                int a = Mathf.Max(spanStart, s - 2);
                int b = Mathf.Min(spanEnd, s + 2);
                Vector2 along = water.P[b] - water.P[a];
                float run = Mathf.Max(0.1f, along.magnitude);
                float slope = Mathf.Max(0f, water.H[a] - water.H[b]) / run;
                along /= run;
                int up = Mathf.Max(0, s - 6);
                int low = Mathf.Min(water.Count - 1, s + 6);
                // how white it runs does not change from one step to the next
                float wide = Mathf.Max(0f, water.H[up] - water.H[low]) / Mathf.Max(0.1f, (water.P[up] - water.P[low]).magnitude);
                float bed = WorldBuild.BedHalf(water, s);
                float half = (bed + WorldBuild.BankReach(water)) * Mathf.Lerp(0.03f, 1f, grown);
                float speed = Idukki.Rules.Water.WaterCourse.Speed(slope, bed);
                float white = Mathf.Clamp01(Mathf.InverseLerp(0.045f, 0.30f, wide)) * 0.95f + Mathf.Clamp01((speed - 2f) * 0.22f);
                white *= grown * calm;
                float level = water.H[s];
                for (int j = 0; j < across; j++)
                {
                    float side = (j / (across - 1f) * 2f - 1f);
                    float off = side * half;
                    Vector2 p = water.P[s] + new Vector2(-along.y, along.x) * -off;
                    int o = k * across + j;
                    v[o] = new Vector3(p.x, level, p.y);
                    float deep = Mathf.Max(0f, level - build.Ground.Sample(p));
                    float slow = 1f - 0.75f * Mathf.Abs(side);
                    c[o] = new Color(Mathf.Clamp01(deep / 4f), white * Mathf.Lerp(0.55f, 1f, slow), 0f, 1f);
                    uv[o] = new Vector2(off, gone);
                    flow[o] = along * speed * slow;
                    if (k + 1 < n && j + 1 < across)
                    {
                        int q = (k * (across - 1) + j) * 6;
                        t[q] = o;
                        t[q + 1] = o + 1;
                        t[q + 2] = o + across;
                        t[q + 3] = o + 1;
                        t[q + 4] = o + across + 1;
                        t[q + 5] = o + across;
                    }
                }
            }
            var m = new Mesh
            {
                indexFormat = v.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16,
                vertices = v,
                colors = c,
                uv = uv,
                uv2 = flow,
                triangles = t,
            };
            m.RecalculateNormals();
            if (m.normals.Length > 0 && m.normals[m.normals.Length / 2].y < 0f)
            {
                System.Array.Reverse(t);
                m.triangles = t;
                m.RecalculateNormals();
            }
            m.RecalculateBounds();
            return m;
        }

        /// <summary>The layer of every water surface: the mirror (Rendering/WaterMirror) does not draw water in water.</summary>
        public const int WaterLayer = 4;

        public static Material Material(string name, float metresPerTile, float strength, bool still)
        {
            var m = new Material(Shader.Find("Idukki/Water"));
            m.SetTexture("_Ripples", MaterialLibrary.Load<Texture2D>("Assets/_Project/Art/Environment/T_Water_Ripples_Normal.png"));
            m.SetFloat("_RippleScale", metresPerTile);
            m.SetFloat("_RippleStrength", strength);
            m.SetFloat("_Still", still ? 1f : 0f);
            return MaterialLibrary.Save(m, name);
        }

        /// <summary>What the camera needs to see under water, and the spray and foam.</summary>
        public static void SetUp(GameObject camera)
        {
            camera
                .AddComponent<Rendering.UnderwaterView>()
                .Configure(
                    MaterialLibrary.Save(new Material(Shader.Find("Idukki/Underwater")), "M_Underwater"),
                    MaterialLibrary.Load<Texture2D>("Assets/_Project/Art/Environment/T_Water_Patterns.png")
                );
            camera.AddComponent<Rendering.WaterMirror>();
            var root = new GameObject("Water Effects");
            Material drop = Sprite("M_FX_Spray", "T_FX_Spray");
            Material foam = Sprite("M_FX_Foam", "T_FX_Foam");
            Material bubble = Sprite("M_FX_Bubble", "T_FX_Bubble");
            ParticleSystem Part(string name, Material look, int most, float falls, bool lies)
            {
                var go = new GameObject(name);
                go.transform.SetParent(root.transform, false);
                var p = go.AddComponent<ParticleSystem>();
                p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ParticleSystem.MainModule m = p.main;
                m.playOnAwake = true;
                m.loop = true;
                m.maxParticles = most;
                m.simulationSpace = ParticleSystemSimulationSpace.World;
                m.gravityModifier = falls;
                m.startSpeed = 0f;
                m.startRotation3D = lies;
                ParticleSystem.EmissionModule e = p.emission;
                e.rateOverTime = 0f;
                ParticleSystem.ShapeModule s = p.shape;
                s.enabled = false;
                var r = go.GetComponent<ParticleSystemRenderer>();
                r.sharedMaterial = look;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                if (lies)
                {
                    r.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
                }
                ParticleSystem.ColorOverLifetimeModule c = p.colorOverLifetime;
                c.enabled = true;
                var g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[]
                    {
                        new GradientAlphaKey(lies ? 0f : 0.9f, 0f),
                        new GradientAlphaKey(lies ? 0.75f : 0.8f, 0.15f),
                        new GradientAlphaKey(0f, 1f),
                    }
                );
                c.color = g;
                if (lies)
                {
                    ParticleSystem.SizeOverLifetimeModule z = p.sizeOverLifetime;
                    z.enabled = true;
                    z.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.5f, 1f, 1.9f));
                }
                return p;
            }
            root.AddComponent<WaterEffects>()
                .Configure(
                    Part("Spray", drop, 600, 1f, false),
                    Part("Foam", foam, 260, 0f, true),
                    Part("Bubbles", bubble, 200, -0.02f, false)
                );
        }

        internal static Material Sprite(string name, string texture)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Simple Lit"));
            m.SetTexture("_BaseMap", MaterialLibrary.Load<Texture2D>("Assets/_Project/Art/Effects/" + texture + ".png"));
            m.SetFloat("_Surface", 1f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetFloat("_Smoothness", 0.4f);
            m.renderQueue = (int)RenderQueue.Transparent + 20;
            return MaterialLibrary.Save(m, name);
        }
    }
}
