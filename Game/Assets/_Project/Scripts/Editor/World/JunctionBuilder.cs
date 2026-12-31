using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Lays every junction as a road gang does: one sheet of tar over all the roads that meet, its corners rounded, its height flowing from each road
    /// into the next without a crease. Each road is cut back to where it runs clear of the others; inside, the outline is the union of the roads with every
    /// inner corner filled to a radius (a morphological closing), and the height at a point is a blend of the roads near it, the bigger road counting most.
    /// The sheet meets each road's own strip exactly on the strip's end edge: same corners, same height, same slope.
    /// </summary>
    public static class JunctionBuilder
    {
        const float Cell = 0.8f; // metres between two points of the sheet
        const int Rolls = 260; // passes of the roller over the finished heights
        const float Blend = 7f; // how far beyond its edge a road still pulls the height towards its own
        const float EndZone = 6f; // over this stretch before a cut the sheet becomes exactly the road that leaves there
        const int Longest = 30; // samples (60 m): roads that still overlap there run side by side, which ConformOverlaps looks after
        const float Close = 16f; // metres: junctions nearer than this along a road are one junction
        const float Island = 40f; // square metres: less earth than this between lanes is tarred over
        const float Bare = 0.8f; // tar spills this far onto an earth track

        /// <summary>Set IDUKKI_TRACE to a road's number on the map to have the roads of its junctions written to the log.</summary>
        static readonly string Trace = System.Environment.GetEnvironmentVariable("IDUKKI_TRACE");

        sealed class Arm
        {
            public int Junction { get; set; }
            public int Run { get; set; }
            public int Node { get; set; }
            public int Step { get; set; }
            public int Most { get; set; }
            public int Cut { get; set; }
            public int FarJunction { get; set; } = -1;
            public bool Shared { get; set; }
            public bool Inner { get; set; }
            public float Half { get; set; }
            public float Metres { get; set; }
        }

        // One road as the sheet sees it: its course from the node outwards, a little past the cut.
        sealed class Leg
        {
            public Vector2[] P { get; set; }
            public float[] H { get; set; }
            public bool[] Wet { get; set; }
            public float Half { get; set; }
            public float Weight { get; set; }
            public bool Out { get; set; }
            public bool Paved { get; set; }
            public int Run { get; set; }
            public int CutAt { get; set; }
            public Vector2 Cut { get; set; }
            public Vector2 Along { get; set; }
            public float CutH { get; set; }
            public Vector3 Normal { get; set; }
            public Vector2 Min { get; set; }
            public Vector2 Max { get; set; }

            public void Nearest(Vector2 p, out float dist, out float h, out int seg, out float t)
            {
                float best = float.MaxValue;
                seg = 0;
                t = 0f;
                for (int i = 0; i + 1 < P.Length; i++)
                {
                    Vector2 ab = P[i + 1] - P[i];
                    float l = ab.sqrMagnitude;
                    float u = l < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - P[i], ab) / l);
                    float d = (P[i] + ab * u - p).sqrMagnitude;
                    if (d < best)
                    {
                        best = d;
                        seg = i;
                        t = u;
                    }
                }
                dist = Mathf.Sqrt(best);
                h = Mathf.Lerp(H[seg], H[seg + 1], t);
            }

            /// <summary>Past the cut, measured along the road; far negative away from the cut's own end of the road.</summary>
            public float Past(Vector2 p) => Out ? Vector2.Dot(p - Cut, Along) : float.MinValue;
        }

        static float DistanceToPath(Vector2 p, Run r, int from, int step, int count)
        {
            float best = (r.P[from] - p).sqrMagnitude;
            for (int k = 0; k < count; k++)
            {
                Vector2 a = r.P[from + step * k];
                Vector2 ab = r.P[from + step * (k + 1)] - a;
                float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, (a + ab * t - p).sqrMagnitude);
            }
            return Mathf.Sqrt(best);
        }

        static float Radius(float narrow, float wide) => Mathf.Clamp(0.22f * (narrow + wide) + 1f, 2f, 4.5f);

        /// <summary>
        /// Builds all junctions of a window. Junctions a few metres apart on one road are built as one. <paramref name="taken"/> marks the samples of each road
        /// that now lie inside a junction and get no strip of their own (<see cref="RoadNetwork.Spans"/>). A junction with fewer than two roads leaving it here
        /// (at the window's edge) gets none.
        /// </summary>
        public static List<JunctionPatch> Build(List<Run> runs, List<Junction> junctions, bool[][] overWater, out bool[][] taken)
        {
            taken = new bool[runs.Count][];
            for (int r = 0; r < runs.Count; r++)
            {
                taken[r] = new bool[runs[r].Count];
            }

            var owner = new Dictionary<(int, int), int>();
            for (int j = 0; j < junctions.Count; j++)
            {
                if (junctions[j].Nodes != null)
                {
                    foreach (var node in junctions[j].Nodes)
                    {
                        owner[node] = j;
                    }
                }
            }

            var arms = new List<Arm>();
            for (int j = 0; j < junctions.Count; j++)
            {
                if (junctions[j].Nodes == null)
                {
                    continue;
                }

                foreach (var (run, idx) in junctions[j].Nodes)
                {
                    foreach (int step in new[] { 1, -1 })
                    {
                        Run r = runs[run];
                        var arm = new Arm
                        {
                            Junction = j,
                            Run = run,
                            Node = idx,
                            Step = step,
                            Half = r.Way.width * 0.5f,
                        };
                        while (arm.Most < Longest)
                        {
                            int n = idx + step * (arm.Most + 1);
                            if (n < 0 || n >= r.Count || !r.Inside[n])
                            {
                                break;
                            }

                            arm.Most++;
                            arm.Metres += Vector2.Distance(r.P[n], r.P[n - step]);
                            if (r.IsNode[n] && owner.TryGetValue((run, n), out int far))
                            {
                                arm.FarJunction = far;
                                break;
                            }
                        }
                        if (arm.Most > 0)
                        {
                            arms.Add(arm);
                        }
                    }
                }
            }
            // Junctions close together along a road become one.
            var group = new int[junctions.Count];
            for (int j = 0; j < group.Length; j++)
            {
                group[j] = j;
            }

            int Find(int x)
            {
                while (group[x] != x)
                {
                    x = group[x] = group[group[x]];
                }

                return x;
            }
            foreach (Arm a in arms)
            {
                if (a.FarJunction >= 0 && a.FarJunction != a.Junction && a.Metres <= Close)
                {
                    group[Find(a.Junction)] = Find(a.FarJunction);
                }
            }

            foreach (Arm a in arms)
            {
                a.Inner = a.FarJunction >= 0 && a.Metres <= Close && Find(a.FarJunction) == Find(a.Junction);
            }

            var members = new Dictionary<int, List<Arm>>();
            foreach (Arm a in arms)
            {
                int g = Find(a.Junction);
                if (!members.TryGetValue(g, out var list))
                {
                    members[g] = list = new List<Arm>();
                }

                list.Add(a);
            }

            // Cut each outward arm at the first sample where the rounding of its corners is over too.
            foreach (Arm a in arms)
            {
                a.Cut = a.Most;
                if (a.Inner)
                {
                    continue;
                }

                Run r = runs[a.Run];
                List<Arm> mine = members[Find(a.Junction)];
                for (int k = 2; k <= a.Most; k++)
                {
                    Vector2 p = r.P[a.Node + a.Step * k];
                    bool clear = true;
                    foreach (Arm b in mine)
                    {
                        if (b == a)
                        {
                            continue;
                        }

                        bool on = Continues(runs, a, b);
                        if (on)
                        {
                            continue; // the road carrying on through is not a neighbour
                        }

                        if (
                            DistanceToPath(p, runs[b.Run], b.Node, b.Step, b.Most)
                            < a.Half + b.Half + 2f * Radius(2f * Mathf.Min(a.Half, b.Half), 2f * Mathf.Max(a.Half, b.Half))
                        )
                        {
                            clear = false;
                            break;
                        }
                    }
                    if (clear)
                    {
                        a.Cut = k;
                        break;
                    }
                }
            }
            // Two separate junctions on one road whose cuts would cross meet halfway and share that end.
            var at = new Dictionary<(int, int, int), Arm>();
            foreach (Arm a in arms)
            {
                at[(a.Run, a.Node, a.Step)] = a;
            }

            foreach (Arm a in arms)
            {
                if (a.Step != 1 || a.Inner || a.FarJunction < 0)
                {
                    continue;
                }

                int far = a.Node + a.Most;
                if (!at.TryGetValue((a.Run, far, -1), out Arm b) || b.Inner)
                {
                    continue;
                }

                if (a.Node + a.Cut >= far - b.Cut)
                {
                    int middle = (a.Node + far) / 2;
                    if (middle == a.Node)
                    {
                        middle++;
                    }

                    a.Cut = middle - a.Node;
                    b.Cut = far - middle;
                    if (b.Cut == 0)
                    {
                        b.Cut = 1;
                    }

                    a.Shared = b.Shared = true;
                }
            }

            var patches = new List<JunctionPatch>();
            int left = 0;
            var work = new List<System.Func<System.Action>>();
            foreach (var entry in members)
            {
                List<Arm> mine = entry.Value;
                int outward = 0;
                foreach (Arm a in mine)
                {
                    if (!a.Inner)
                    {
                        outward++;
                    }
                }

                if (outward < 2)
                {
                    left++;
                    continue;
                }
                var patch = new JunctionPatch { Junction = entry.Key };
                float narrow = float.MaxValue;
                float wide = 0f;
                for (int j = 0; j < junctions.Count; j++)
                {
                    if (Find(j) == entry.Key)
                    {
                        patch.Members.Add(j);
                    }
                }

                foreach (Arm a in mine)
                {
                    if (!patch.Roads.Contains(a.Run))
                    {
                        patch.Roads.Add(a.Run);
                    }

                    narrow = Mathf.Min(narrow, 2f * a.Half);
                    wide = Mathf.Max(wide, 2f * a.Half);
                }
                var legs = new List<Leg>();
                foreach (Arm a in mine)
                {
                    if (a.Inner && a.Step == -1 && mine.Exists(x => x.Inner && x.Run == a.Run && x.Step == 1 && x.Node + x.Most == a.Node))
                    {
                        continue; // a link between two nodes, already there from its other end
                    }

                    legs.Add(MakeLeg(runs, a, overWater));
                }
                if (!string.IsNullOrEmpty(Trace) && legs.Exists(l => runs[l.Run].Way.id.ToString(CultureInfo.InvariantCulture) == Trace))
                {
                    foreach (Leg l in legs)
                    {
                        Debug.Log(
                            $"IDUKKI_LEG run {l.Run} way {runs[l.Run].Way.id} out {l.Out} cut {l.CutAt} of {l.P.Length} half {l.Half} from {l.P[0]} h "
                                + $"{l.H[0]:0.00} to {l.P[l.P.Length - 1]} h {l.H[l.H.Length - 1]:0.00} at {l.Cut}"
                        );
                    }
                }

                float round = Radius(narrow, wide);
                work.Add(() => Sheet(patch, legs, round));
                patches.Add(patch);
                foreach (Arm a in mine)
                {
                    for (int k = 1; k < (a.Inner ? a.Most : a.Cut); k++)
                    {
                        taken[a.Run][a.Node + a.Step * k] = true;
                    }
                }

                foreach (int j in patch.Members)
                {
                    foreach (var (run, idx) in junctions[j].Nodes)
                    {
                        bool every = true;
                        foreach (int step in new[] { 1, -1 })
                        {
                            int n = idx + step;
                            if (n >= 0 && n < runs[run].Count && runs[run].Inside[n] && !at.ContainsKey((run, idx, step)))
                            {
                                every = false;
                            }
                        }
                        if (every)
                        {
                            taken[run][idx] = true;
                        }
                    }
                }
            }
            // The arithmetic of all sheets on all cores; the meshes, which are Unity's, one after another.
            var finish = new System.Action[work.Count];
            Strips.Rows(work.Count, k => finish[k] = work[k]());
            foreach (System.Action done in finish)
            {
                done();
            }

            Debug.Log($"IDUKKI_JUNCTION_BUILD {patches.Count} sheets for {junctions.Count} junctions; {left} at the edge have none");
            return patches;
        }

        // The same road, or another that goes on from it in a straight line and in the same width: no corner between them to round.
        static bool Continues(List<Run> runs, Arm a, Arm b)
        {
            if (a.Run == b.Run && a.Node == b.Node)
            {
                return true;
            }

            if (a.Junction != b.Junction)
            {
                return a.Run == b.Run && !b.Inner;
            }

            Vector2 Way(Arm x)
            {
                Run r = runs[x.Run];
                return (r.P[x.Node + x.Step * Mathf.Min(3, x.Most)] - r.P[x.Node]).normalized;
            }
            return Vector2.Dot(Way(a), Way(b)) < -0.94f;
        }

        static Leg MakeLeg(List<Run> runs, Arm a, bool[][] overWater)
        {
            Run r = runs[a.Run];
            int count = a.Inner ? a.Most : a.Cut;
            while (!a.Inner && count < a.Cut + 2 && a.Node + a.Step * (count + 1) >= 0 && a.Node + a.Step * (count + 1) < r.Count)
            {
                count++;
            }

            var leg = new Leg
            {
                P = new Vector2[count + 1],
                H = new float[count + 1],
                Wet = new bool[count + 1],
                Half = a.Half,
                Out = !a.Inner,
                Run = a.Run,
                CutAt = a.Cut,
                Paved = WorldBuild.Paved(r),
                Min = Vector2.one * float.MaxValue,
                Max = Vector2.one * float.MinValue,
            };
            bool wet = false;
            for (int k = 0; k <= count; k++)
            {
                int s = a.Node + a.Step * k;
                leg.P[k] = r.P[s];
                leg.H[k] = r.H[s];
                leg.Wet[k] = overWater[a.Run][s];
                wet |= leg.Wet[k];
                if (k <= a.Cut)
                {
                    leg.Min = Vector2.Min(leg.Min, r.P[s]);
                    leg.Max = Vector2.Max(leg.Max, r.P[s]);
                }
            }
            bool through = a.Node > 0 && a.Node < r.Count - 1;
            leg.Weight =
                a.Half
                * a.Half
                * (
                    r.Way.cls switch
                    {
                        "primary" or "secondary" or "trunk" => 4f,
                        "tertiary" => 2.5f,
                        "track" => 0.5f,
                        _ => 1f,
                    }
                )
                * (through ? 2f : 1f)
                * (wet ? 8f : 1f);
            if (!leg.Out)
            {
                return leg;
            }
            // The end edge exactly as the strip that begins there has it (RoadNetwork.Ribbon): square to its first piece, or, where two junctions share it, to
            // both.
            int c = a.Node + a.Step * a.Cut,
                before = Mathf.Clamp(
                    a.Shared ? c - 1
                        : a.Step == 1 ? c
                        : c - 1,
                    0,
                    r.Count - 1
                ),
                after = Mathf.Clamp(
                    a.Shared ? c + 1
                        : a.Step == 1 ? c + 1
                        : c,
                    0,
                    r.Count - 1
                );
            if (before == after)
            {
                if (a.Step == 1)
                {
                    before = c - 1;
                }
                else
                {
                    after = c + 1;
                }
            }
            Vector2 d = r.P[after] - r.P[before];
            float run = Mathf.Max(0.01f, d.magnitude);
            float slope = (r.H[after] - r.H[before]) / run;
            d /= run;
            leg.Normal = new Vector3(-d.x * slope, 1f, -d.y * slope).normalized;
            leg.Cut = r.P[c];
            leg.CutH = r.H[c];
            leg.Along = d * a.Step;
            return leg;
        }

        static float Smooth01(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        static System.Action Sheet(JunctionPatch patch, List<Leg> legs, float radius)
        {
            Vector2 min = Vector2.one * float.MaxValue;
            Vector2 max = Vector2.one * float.MinValue;
            float widest = 0f;
            foreach (Leg l in legs)
            {
                min = Vector2.Min(min, l.Min);
                max = Vector2.Max(max, l.Max);
                widest = Mathf.Max(widest, l.Half);
            }
            float rim = widest + 2.5f;
            min -= Vector2.one * rim;
            max += Vector2.one * rim;
            int nx = Mathf.CeilToInt((max.x - min.x) / Cell) + 1;
            int nz = Mathf.CeilToInt((max.y - min.y) / Cell) + 1;
            Vector2 At(int i) => min + new Vector2(i % nx, i / nx) * Cell;

            // Distance to the edge of the nearest road, negative on a road; a road stops square at its cut.
            float Roads(Vector2 p)
            {
                float best = float.MaxValue;
                foreach (Leg l in legs)
                {
                    l.Nearest(p, out float d, out _, out int seg, out _);
                    d -= l.Half;
                    if (l.Out && seg >= l.CutAt - 2)
                    {
                        d = Mathf.Max(d, l.Past(p));
                    }

                    best = Mathf.Min(best, d);
                }
                return best;
            }
            // Closing: a corner is filled wherever a wheel of this radius, rolled along the roads' edges outside, cannot reach. Its path is the line a radius
            // away from every road.
            float wide = radius + Cell;
            int border = Mathf.CeilToInt(wide / Cell) + 1;
            int bx = nx + 2 * border;
            int bz = nz + 2 * border;
            Vector2 bmin = min - Vector2.one * (border * Cell);
            var far = new float[bx * bz];
            for (int i = 0; i < far.Length; i++)
            {
                far[i] = Roads(bmin + new Vector2(i % bx, i / bx) * Cell);
            }

            var path = new Dictionary<(int, int), List<(Vector2 a, Vector2 b)>>();
            const float Bin = 3f;
            var hit = new List<Vector2>(4);
            for (int z = 0; z + 1 < bz; z++)
            {
                for (int x = 0; x + 1 < bx; x++)
                {
                    int i = z * bx + x;
                    hit.Clear();
                    Edge(i, i + 1);
                    Edge(i + 1, i + 1 + bx);
                    Edge(i + 1 + bx, i + bx);
                    Edge(i + bx, i);
                    void Edge(int u, int v)
                    {
                        float a = far[u] - radius;
                        float b = far[v] - radius;
                        if (a < 0f == b < 0f)
                        {
                            return;
                        }

                        Vector2 pu = bmin + new Vector2(u % bx, u / bx) * Cell;
                        Vector2 pv = bmin + new Vector2(v % bx, v / bx) * Cell;
                        hit.Add(Vector2.Lerp(pu, pv, a / (a - b)));
                    }
                    for (int k = 0; k + 1 < hit.Count; k += 2)
                    {
                        Vector2 mid = (hit[k] + hit[k + 1]) * 0.5f;
                        var key = (Mathf.FloorToInt(mid.x / Bin), Mathf.FloorToInt(mid.y / Bin));
                        if (!path.TryGetValue(key, out var list))
                        {
                            path[key] = list = new List<(Vector2, Vector2)>();
                        }

                        list.Add((hit[k], hit[k + 1]));
                    }
                }
            }

            float ToPath(Vector2 p)
            {
                int cx = Mathf.FloorToInt(p.x / Bin);
                int cz = Mathf.FloorToInt(p.y / Bin);
                int reach = Mathf.CeilToInt((radius + 1f) / Bin);
                float best = (radius + 1f) * (radius + 1f);
                for (int dx = -reach; dx <= reach; dx++)
                {
                    for (int dz = -reach; dz <= reach; dz++)
                    {
                        if (path.TryGetValue((cx + dx, cz + dz), out var list))
                        {
                            foreach (var (a, b) in list)
                            {
                                Vector2 ab = b - a;
                                float l = ab.sqrMagnitude;
                                float t = l < 1e-8f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / l);
                                best = Mathf.Min(best, (a + ab * t - p).sqrMagnitude);
                            }
                        }
                    }
                }

                return Mathf.Sqrt(best);
            }
            // How near a cut a point is, 1 on it: there no corner is filled and no other road pulls.
            float AtEnd(Vector2 p, int except)
            {
                float most = 0f;
                foreach (Leg l in legs)
                {
                    if (!l.Out || l.Run == except)
                    {
                        continue;
                    }

                    float past = Mathf.Abs(l.Past(p));
                    if (past > EndZone)
                    {
                        continue;
                    }

                    float side = Mathf.Abs(Vector2.Dot(p - l.Cut, new Vector2(-l.Along.y, l.Along.x)));
                    most = Mathf.Max(
                        most,
                        (1f - Smooth01((past - 0.8f) / (EndZone - 0.8f))) * (1f - Smooth01((side - l.Half - 0.5f) / 2f))
                    );
                }
                return most;
            }
            // How far apart in height the two roads on either side of a corner are: tar is not laid down a bank.
            float Apart(Vector2 p)
            {
                float lo = float.MaxValue;
                float hi = float.MinValue;
                foreach (Leg l in legs)
                {
                    l.Nearest(p, out float d, out float height, out _, out _);
                    if (d - l.Half > radius)
                    {
                        continue;
                    }

                    lo = Mathf.Min(lo, height);
                    hi = Mathf.Max(hi, height);
                }
                return hi > lo ? hi - lo : 0f;
            }
            float Shape(Vector2 p)
            {
                float d = Roads(p);
                if (d <= 0f || d >= radius)
                {
                    return d;
                }

                return Mathf.Min(d, radius - ToPath(p) + AtEnd(p, -1) * radius + Mathf.Max(0f, Apart(p) - 0.35f) * 2f);
            }

            var f = new float[nx * nz];
            var h = new float[nx * nz];
            var hold = new float[nx * nz];
            var wet = new bool[nx * nz];
            bool anyPaved = legs.Exists(l => l.Paved);
            bool anyBare = legs.Exists(l => !l.Paved);
            for (int i = 0; i < f.Length; i++)
            {
                Vector2 p = At(i);
                f[i] = Shape(p);
                if (f[i] > 2.4f)
                {
                    h[i] = float.NaN;
                    continue;
                }
                float sum = 0f;
                float weight = 0f;
                float nearest = float.MaxValue;
                float nearestH = 0f;
                foreach (Leg l in legs)
                {
                    l.Nearest(p, out float d, out float height, out _, out _);
                    if (d - l.Half < nearest)
                    {
                        nearest = d - l.Half;
                        nearestH = height;
                    }
                }
                float own = nearestH;
                nearest = float.MaxValue;
                foreach (Leg l in legs)
                {
                    l.Nearest(p, out float d, out float height, out int seg, out float t);
                    float off = Mathf.Max(0f, d - l.Half);
                    bool behind = seg == 0 && t <= 0f;
                    if (behind && l.Out)
                    {
                        off = d * 2f; // behind its first point a road has nothing to say
                    }

                    if (d - l.Half < nearest)
                    {
                        nearest = d - l.Half;
                        nearestH = height;
                        wet[i] = l.Wet[seg] && l.Wet[Mathf.Min(seg + 1, l.Wet.Length - 1)];
                    }
                    if (off >= Blend)
                    {
                        continue;
                    }

                    float u = off / Blend;
                    float w =
                        l.Weight
                        * (1f - u)
                        * (1f - u)
                        * (1f + 2f * u)
                        * (1f - AtEnd(p, l.Run))
                        * (1f - Smooth01((Mathf.Abs(height - own) - 0.25f) / 1.1f));
                    sum += w * height;
                    weight += w;
                }
                h[i] = weight > 1e-4f ? sum / weight : nearestH;
                hold[i] = AtEnd(p, -1);
            }
            // The outline is drawn with a soft hand: no notches where a corner's filling ends or two roads of unlike width run into each other.
            for (int pass = 0; pass < 6; pass++)
            {
                var next = (float[])f.Clone();
                for (int z = 1; z + 1 < nz; z++)
                {
                    for (int x = 1; x + 1 < nx; x++)
                    {
                        int i = z * nx + x;
                        if (float.IsNaN(h[i]) || Mathf.Abs(f[i]) > 1.9f)
                        {
                            continue;
                        }

                        next[i] = Mathf.Lerp(f[i], (f[i - 1] + f[i + 1] + f[i - nx] + f[i + nx]) * 0.25f, 0.6f * (1f - hold[i]));
                    }
                }

                f = next;
            }
            // A patch of earth left between lanes that part and meet again within a few metres is tarred over: nobody builds a kerb round three square metres.
            var seen = new bool[f.Length];
            var island = new List<int>();
            int filled = 0;
            for (int i0 = 0; i0 < f.Length; i0++)
            {
                if (seen[i0] || f[i0] < 0f)
                {
                    continue;
                }

                island.Clear();
                island.Add(i0);
                seen[i0] = true;
                bool open = false;
                for (int q = 0; q < island.Count; q++)
                {
                    int i = island[q];
                    int x = i % nx;
                    int z = i / nx;
                    if (x == 0 || z == 0 || x == nx - 1 || z == nz - 1)
                    {
                        open = true;
                        continue;
                    }
                    foreach (int k in new[] { i - 1, i + 1, i - nx, i + nx })
                    {
                        if (!seen[k] && f[k] >= 0f)
                        {
                            seen[k] = true;
                            island.Add(k);
                        }
                    }
                }
                if (open || island.Count * Cell * Cell > Island)
                {
                    continue;
                }

                float lo = float.MaxValue;
                float hi = float.MinValue;
                foreach (int i in island)
                {
                    if (float.IsNaN(h[i]))
                    {
                        continue;
                    }

                    lo = Mathf.Min(lo, h[i]);
                    hi = Mathf.Max(hi, h[i]);
                }
                if (hi - lo > 1f)
                {
                    continue;
                }

                foreach (int i in island)
                {
                    f[i] = -0.5f;
                    hold[i] = 0f;
                    if (float.IsNaN(h[i]))
                    {
                        h[i] = (lo + hi) * 0.5f;
                    }
                }
                filled++;
            }
            if (filled > 0)
            {
                Debug.Log($"IDUKKI_ISLAND {filled} filled near {(min + max) * 0.5f}");
            }
            // Rolled: a few passes take out what creases the blend has left; the ends stay as their roads are.
            for (int pass = 0; pass < Rolls; pass++)
            {
                var next = (float[])h.Clone();
                for (int z = 1; z + 1 < nz; z++)
                {
                    for (int x = 1; x + 1 < nx; x++)
                    {
                        int i = z * nx + x;
                        if (float.IsNaN(h[i]) || hold[i] > 0.98f)
                        {
                            continue;
                        }

                        if (f[i] > Cell * 1.3f)
                        {
                            continue;
                        }

                        float s = 0f;
                        s += From(i - 1);
                        s += From(i + 1);
                        s += From(i - nx);
                        s += From(i + nx);
                        float From(int k) => float.IsNaN(h[k]) || f[k] > Cell * 1.3f ? h[i] : h[k];
                        next[i] = Mathf.Lerp(h[i], s * 0.25f, 0.5f * (1f - hold[i]));
                    } // only the sheet itself: what lies beyond its edge may be a bank metres higher
                }

                h = next;
            }

            // Each corner of a road's end becomes a point of the grid: the nearest one is moved onto it.
            patch.Field = new SheetField(min, Cell, nx, nz, (float[])f.Clone(), (float[])h.Clone(), wet);
            var moved = new Dictionary<int, Vector2>();
            foreach (Leg l in legs)
            {
                if (l.Out)
                {
                    foreach (float side in new[] { l.Half, -l.Half })
                    {
                        Vector2 p = l.Cut + new Vector2(-l.Along.y, l.Along.x) * side;
                        int i =
                            Mathf.Clamp(Mathf.RoundToInt((p.y - min.y) / Cell), 0, nz - 1) * nx
                            + Mathf.Clamp(Mathf.RoundToInt((p.x - min.x) / Cell), 0, nx - 1);
                        moved[i] = p;
                        f[i] = -1e-5f;
                        h[i] = l.CutH;
                    }
                }
            }

            Vector2 Where(int i) => moved.TryGetValue(i, out Vector2 p) ? p : At(i);

            // The sheet: the squares inside, and where the outline crosses a square, the part of it that is inside.
            var v = new List<Vector3>();
            var normals = new List<Vector3?>();
            var tar = new List<int>();
            var earth = new List<int>();
            var nodeAt = new Dictionary<int, int>();
            var crossAt = new Dictionary<(int, int), int>();
            var outline = new List<(int a, int b, bool wet)>();
            var polygon = new List<int>(8);
            var kind = new List<int>(8);
            Leg OnCut(Vector2 p)
            {
                foreach (Leg l in legs)
                {
                    if (
                        l.Out
                        && Mathf.Abs(l.Past(p)) < 0.03f
                        && Mathf.Abs(Vector2.Dot(p - l.Cut, new Vector2(-l.Along.y, l.Along.x))) < l.Half + 0.03f
                    )
                    {
                        return l;
                    }
                }

                return null;
            }
            int Put(Vector2 p, float height)
            {
                Leg cut = OnCut(p);
                if (cut != null)
                {
                    p -= cut.Along * cut.Past(p);
                }

                v.Add(new Vector3(p.x, cut?.CutH ?? height, p.y));
                normals.Add(cut?.Normal);
                return v.Count - 1;
            }
            int Node(int i)
            {
                if (!nodeAt.TryGetValue(i, out int k))
                {
                    nodeAt[i] = k = Put(Where(i), h[i]);
                }

                return k;
            }
            int Cross(int a, int b)
            {
                var key = a < b ? (a, b) : (b, a);
                if (crossAt.TryGetValue(key, out int k))
                {
                    return k;
                }

                int inside = f[a] < 0f ? a : b;
                int outside = inside == a ? b : a;
                Vector2 pi = Where(inside);
                Vector2 po = Where(outside);
                float lo = 0f;
                float hi = 1f;
                float straight = Mathf.Clamp(f[inside] / (f[inside] - f[outside]), 0.02f, 0.98f);
                float at = straight;
                float end = Mathf.Max(hold[inside], hold[outside]);
                if (end > 0.02f || moved.ContainsKey(inside) || moved.ContainsKey(outside))
                {
                    for (int n = 0; n < 12; n++)
                    {
                        float m = (lo + hi) * 0.5f;
                        if (Shape(Vector2.Lerp(pi, po, m)) < 0f)
                        {
                            lo = m;
                        }
                        else
                        {
                            hi = m;
                        }
                    }
                    at =
                        moved.ContainsKey(inside) || moved.ContainsKey(outside)
                            ? (lo + hi) * 0.5f
                            : Mathf.Lerp(straight, (lo + hi) * 0.5f, end);
                } // at a cut exactly as the road's strip has it
                return crossAt[key] = Put(
                    Vector2.Lerp(pi, po, at),
                    float.IsNaN(h[outside]) ? h[inside] : Mathf.Lerp(h[inside], h[outside], at)
                );
            }
            // Where tar gives way to earth: negative on tar. The line is cut through the triangles, not along the squares of the grid.
            bool mixed = anyPaved && anyBare;
            var earthy = new List<float>();
            var cutAt = new Dictionary<(int, int), int>();
            var piece = new List<int>(8);
            float Earthy(int k)
            {
                while (earthy.Count < v.Count)
                {
                    var p = new Vector2(v[earthy.Count].x, v[earthy.Count].z);
                    float paved = float.MaxValue;
                    foreach (Leg l in legs)
                    {
                        if (l.Paved)
                        {
                            l.Nearest(p, out float d, out _, out _, out _);
                            paved = Mathf.Min(paved, d - l.Half);
                        }
                    }

                    float e = paved - Bare - 0.35f * Mathf.PerlinNoise(p.x * 0.6f + 31f, p.y * 0.6f + 17f);
                    earthy.Add(Mathf.Abs(e) < 0.02f ? 0.02f : e);
                }
                return earthy[k];
            }
            void Triangle(List<int> into, int a, int b, int c)
            {
                Vector3 ab = v[b] - v[a];
                Vector3 ac = v[c] - v[a];
                if (Mathf.Abs(ab.x * ac.z - ab.z * ac.x) < 1e-5f)
                {
                    return;
                }

                into.Add(a);
                into.Add(b);
                into.Add(c);
            }
            void Lay(int a, int b, int c)
            {
                if (!mixed)
                {
                    Triangle(tar, a, b, c);
                    return;
                }
                int[] t = { a, b, c };
                float ea = Earthy(a);
                float eb = Earthy(b);
                float ec = Earthy(c);
                float[] e = { ea, eb, ec };
                if (ea < 0f == eb < 0f && eb < 0f == ec < 0f)
                {
                    Triangle(ea < 0f ? tar : earth, a, b, c);
                    return;
                }
                foreach (bool wantTar in new[] { true, false })
                {
                    piece.Clear();
                    for (int k = 0; k < 3; k++)
                    {
                        int m = (k + 1) % 3;
                        if (e[k] < 0f == wantTar)
                        {
                            piece.Add(t[k]);
                        }

                        if (e[k] < 0f != e[m] < 0f)
                        {
                            piece.Add(Between(t[k], t[m], e[k], e[m]));
                        }
                    }
                    for (int k = 1; k + 1 < piece.Count; k++)
                    {
                        Triangle(wantTar ? tar : earth, piece[0], piece[k], piece[k + 1]);
                    }
                }
            }
            int Between(int a, int b, float ea, float eb)
            {
                var key = a < b ? (a, b) : (b, a);
                if (cutAt.TryGetValue(key, out int k))
                {
                    return k;
                }

                Vector3 p = Vector3.Lerp(v[a], v[b], ea / (ea - eb));
                v.Add(p);
                normals.Add(null);
                return cutAt[key] = v.Count - 1;
            }
            for (int z = 0; z + 1 < nz; z++)
            {
                for (int x = 0; x + 1 < nx; x++)
                {
                    int i = z * nx + x;
                    int[] q = { i, i + nx, i + nx + 1, i + 1 };
                    int count = 0;
                    foreach (int k in q)
                    {
                        if (f[k] < 0f)
                        {
                            count++;
                        }
                    }

                    polygon.Clear();
                    kind.Clear();
                    if (count == 0)
                    {
                        continue;
                    }

                    for (int e = 0; e < 4; e++)
                    {
                        int a = q[e];
                        int b = q[(e + 1) % 4];
                        if (f[a] < 0f)
                        {
                            polygon.Add(Node(a));
                            kind.Add(0);
                        }
                        if (f[a] < 0f != f[b] < 0f)
                        {
                            polygon.Add(Cross(a, b));
                            kind.Add(1);
                        }
                    }
                    if (count < 4)
                    {
                        for (int k = 0; k < polygon.Count; k++)
                        {
                            int m = (k + 1) % polygon.Count;
                            if (kind[k] != 1 || kind[m] != 1)
                            {
                                continue;
                            }

                            Vector3 a = v[polygon[k]];
                            Vector3 b = v[polygon[m]];
                            Leg one = OnCut(new Vector2(a.x, a.z));
                            Leg two = OnCut(new Vector2(b.x, b.z));
                            if (one != null && one == two)
                            {
                                continue;
                            }

                            outline.Add((polygon[k], polygon[m], wet[i]));
                        }
                    }
                    int start = 0;
                    if (count < 4)
                    {
                        for (int k = 0; k < polygon.Count; k++)
                        {
                            if (kind[k] == 0)
                            {
                                start = k;
                                break;
                            } // from a point inside, so that an inserted corner stays a corner
                        }
                    }

                    for (int k = 1; k + 1 < polygon.Count; k++)
                    {
                        Lay(polygon[start], polygon[(start + k) % polygon.Count], polygon[(start + k + 1) % polygon.Count]);
                    }
                }
            }

            return () =>
            {
                var uv = new Vector2[v.Count];
                Vector2 centre = Vector2.zero;
                for (int i = 0; i < v.Count; i++)
                {
                    uv[i] = new Vector2(v[i].x, v[i].z);
                    centre += uv[i];
                }
                centre /= Mathf.Max(1, v.Count);
                var mesh = new Mesh { indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(v);
                mesh.SetUVs(0, uv);
                patch.Earth = !anyPaved || anyBare && earth.Count > 0;
                patch.Tar = anyPaved;
                mesh.subMeshCount = patch.Tar && earth.Count > 0 ? 2 : 1;
                mesh.SetTriangles(tar, 0);
                if (mesh.subMeshCount == 2)
                {
                    mesh.SetTriangles(earth, 1);
                }

                mesh.RecalculateNormals();
                Vector3[] n3 = mesh.normals;
                for (int i = 0; i < n3.Length; i++)
                {
                    if (normals[i].HasValue)
                    {
                        n3[i] = normals[i].Value;
                    }
                }

                mesh.normals = n3;
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                patch.Surface = mesh;
                patch.Centre = centre;
                foreach (Vector3 p in v)
                {
                    patch.Reach = Mathf.Max(patch.Reach, (new Vector2(p.x, p.z) - centre).magnitude);
                }

                // Beaten earth sloping down from the outline to the ground beside it, so that a wheel rolls on and off, and under its foot a curtain, so that
                // no daylight shows where the ground falls away.
                var sv = new List<Vector3>();
                var st = new List<int>();
                var suv = new List<Vector2>();
                var away = new Dictionary<int, Vector3>();
                float[] reach = { -0.05f, 0.30f, 0.80f, 1.35f, 1.35f };
                float[] down = { 0.015f, 0.03f, 0.08f, 0.15f, 2.5f };
                foreach (var (ia, ib, over) in outline)
                {
                    if (over)
                    {
                        continue;
                    }

                    Vector3 d = v[ib] - v[ia];
                    Vector3 left = new Vector3(-d.z, 0f, d.x).normalized;
                    foreach (int k in new[] { ia, ib })
                    {
                        away[k] = away.TryGetValue(k, out Vector3 was) ? was + left : left;
                    }
                }
                foreach (var (ia, ib, over) in outline)
                {
                    if (over)
                    {
                        continue;
                    }

                    int s = sv.Count;
                    int rows = reach.Length;
                    foreach (int k in new[] { ia, ib })
                    {
                        for (int row = 0; row < rows; row++)
                        {
                            Vector3 at = v[k] + away[k].normalized * reach[row] + Vector3.down * down[row];
                            sv.Add(at);
                            suv.Add(new Vector2(at.x, row == rows - 1 ? at.z + down[row] : at.z));
                        }
                    }

                    for (int row = 0; row + 1 < rows; row++)
                    {
                        int a = s + row;
                        int b = a + 1;
                        int c = a + rows;
                        int e = c + 1;
                        st.AddRange(new[] { a, b, c, c, b, e });
                        if (row == rows - 2)
                        {
                            st.AddRange(new[] { a, c, b, c, e, b });
                        }
                    } // the curtain is seen from either side
                }
                if (sv.Count > 0)
                {
                    patch.Skirt = new Mesh { indexFormat = sv.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                    patch.Skirt.SetVertices(sv);
                    patch.Skirt.SetUVs(0, suv);
                    patch.Skirt.SetTriangles(st, 0);
                    patch.Skirt.RecalculateNormals();
                    patch.Skirt.RecalculateBounds();
                }
                for (int z = 0; z < nz; z += 2)
                {
                    for (int x = 0; x < nx; x += 2)
                    {
                        int i = z * nx + x;
                        if (f[i] < 0f && !wet[i])
                        {
                            patch.Ground.Add((At(i), h[i]));
                        }
                    }
                }

                foreach (int i in crossAt.Values)
                {
                    if (i % 2 == 0 && !(patch.Field.Wet(new Vector2(v[i].x, v[i].z))))
                    {
                        patch.Ground.Add((new Vector2(v[i].x, v[i].z), v[i].y));
                    }
                }
            };
        }
    }

    /// <summary>The height of a junction's sheet, and how far a point is from its edge (negative inside), on a grid a little larger than the sheet.</summary>
    public sealed class SheetField
    {
        readonly Vector2 _min;
        readonly float _cell;
        readonly int _nx;
        readonly int _nz;
        readonly float[] _f;
        readonly float[] _h;
        readonly bool[] _wet;

        public SheetField(Vector2 min, float cell, int nx, int nz, float[] f, float[] h, bool[] wet)
        {
            _min = min;
            _cell = cell;
            _nx = nx;
            _nz = nz;
            _f = f;
            _h = h;
            _wet = wet;
        }

        /// <summary>Over water, or right beside such a point: the outermost ring of the grid has no say of its own.</summary>
        public bool Wet(Vector2 p)
        {
            int x = Mathf.RoundToInt((p.x - _min.x) / _cell);
            int z = Mathf.RoundToInt((p.y - _min.y) / _cell);
            for (int dz = -1; dz <= 1; dz++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    int u = x + dx;
                    int w = z + dz;
                    if (u >= 0 && w >= 0 && u < _nx && w < _nz && _wet[w * _nx + u])
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>The height at a point on the sheet, or up to <paramref name="beyond"/> metres past its edge; further out there is no answer.</summary>
        public bool Height(Vector2 p, float beyond, out float height)
        {
            height = 0f;
            float gx = (p.x - _min.x) / _cell;
            float gz = (p.y - _min.y) / _cell;
            int x = Mathf.FloorToInt(gx);
            int z = Mathf.FloorToInt(gz);
            if (x < 0 || z < 0 || x + 1 >= _nx || z + 1 >= _nz)
            {
                return false;
            }

            float tx = gx - x;
            float tz = gz - z;
            float sum = 0f;
            float weight = 0f;
            float edge = 0f;
            for (int dz = 0; dz < 2; dz++)
            {
                for (int dx = 0; dx < 2; dx++)
                {
                    int i = (z + dz) * _nx + x + dx;
                    float w = (dx == 0 ? 1f - tx : tx) * (dz == 0 ? 1f - tz : tz);
                    edge += w * _f[i];
                    if (float.IsNaN(_h[i]))
                    {
                        continue;
                    }

                    sum += w * _h[i];
                    weight += w;
                }
            }

            if (edge > beyond || weight < 0.01f)
            {
                return false;
            }

            height = sum / weight;
            return true;
        }
    }
}
