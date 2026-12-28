using System.Collections.Generic;
using Idukki.Editor.Art;
using Idukki.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    /// <summary>
    /// The off-road track near his house: invented (there is no such track on the map), but laid on the real hillside. It leaves a road, climbs as steeply as a jeep can to a high point,
    /// and comes back to a road by another way, through a stream if there is one. The ground is a mesh of its own, a point every quarter of a metre, because the terrain's two metres
    /// cannot hold a rut: washed wheel ruts, mud with standing water, broken rock, ledges, roots, holes that lift a wheel, slopes across, loose climbs. Each stretch has its own grip.
    /// </summary>
    public sealed class OffRoadTrail
    {
        public enum Kind { Earth, Ruts, Mud, Rocks, Ledges, Roots, Holes, Across, Loose, Ford }
        public sealed class Stretch { public Kind What; public float From, To; }

        const float Along = 0.25f, Half = 2.0f, Edge = 3.7f, Under = 0.62f, Steepest = 0.46f, Chunk = 40f; const float Node = 8f;
        public readonly List<Vector2> P = new List<Vector2>(); public readonly List<float> H = new List<float>(), S = new List<float>(); public readonly List<Stretch> Stretches = new List<Stretch>(); public float Length => S.Count > 0 ? S[S.Count - 1] : 0f; readonly List<(float s, float u, float r)> _pools = new List<(float, float, float)>(); int _seed = 20261228;

        /// <summary>The track that was laid, for the map: its line in metres from the world's corner.</summary>
        public static Vector2[] Laid { get; private set; } = new Vector2[0];
        public static void Forget() => Laid = new Vector2[0];

        /// <summary>Finds the way and shapes the ground for it, in the square where the game starts; null anywhere else or if no way was found.</summary>
        public static OffRoadTrail Lay(WorldBuild build)
        {
            WorldRegion world = build.Plan.Region; Vector2 start = build.Plan.Origin + new Vector2(250f, 315f); if (Mathf.FloorToInt(start.x / world.tile) != build.TileX || Mathf.FloorToInt(start.y / world.tile) != build.TileZ) return null;
            var t = new OffRoadTrail(); if (!t.FindWay(build, build.Local(start))) { Debug.LogWarning("IDUKKI_WARN no way found for the off-road track"); return null; }
            t.Heights(build); t.Divide(build); t.Shape(build); Laid = t.P.ConvertAll(p => p + build.Shift).ToArray(); float low = float.MaxValue, high = float.MinValue, steep = 0f; for (int i = 0; i < t.P.Count; i++) { low = Mathf.Min(low, t.H[i]); high = Mathf.Max(high, t.H[i]); if (i >= 20) steep = Mathf.Max(steep, Mathf.Abs(t.H[i] - t.H[i - 20]) / 10f); }
            string what = ""; foreach (Stretch s in t.Stretches) what += $" {s.What}:{s.To - s.From:0}"; Vector3 at = build.Plan.ToScene(t.P[0] + build.Shift); Debug.Log($"IDUKKI_TRAIL {t.Length:0} m from ({at.x:0}, {at.z:0}), climbs {high - low:0} m, steepest {steep * 100f:0}%;{what}"); return t;
        }

        // ---- The way. Cells of eight metres; a step costs its length, more where it is too steep or too easy.

        bool FindWay(WorldBuild build, Vector2 start)
        {
            HeightField g = build.Ground; int n = Mathf.FloorToInt(g.SizeX / Node); float At(int c) => _h[c]; Vector2 Pos(int c) => new Vector2((c % n + 0.5f) * Node, (c / n + 0.5f) * Node); _h = new float[n * n]; var shut = new bool[n * n]; var wet = new bool[n * n]; var road = new float[n * n];
            for (int c = 0; c < n * n; c++)
            {
                Vector2 p = Pos(c); _h[c] = g.Sample(p); int x = Mathf.RoundToInt(p.x / g.Cx), z = Mathf.RoundToInt(p.y / g.Cz); Rect core = build.Core; road[c] = build.RoadNear.Distance(p); shut[c] = p.x < core.xMin + 40f || p.y < core.yMin + 40f || p.x > core.xMax - 40f || p.y > core.yMax - 40f || g.SlopeDegrees(p) > 36f;
                if (build.Water.Reaches(z, x) && build.Water.Distance[z, x] < build.Water.Flat[z, x] + 3f) { wet[c] = true; if (build.Water.Flat[z, x] > 4f) shut[c] = true; }
            }
            foreach (Run w in build.Waters) if (w.Way.cls == "river") for (int i = 0; i < w.Count; i += 2) Shut(w.P[i], WorldBuild.BedHalf(w, i) + 14f); foreach (var house in build.Sites) Shut(house.P, 24f);
            void Shut(Vector2 p, float r) { for (int c0 = Mathf.Max(0, (int)((p.y - r) / Node)); c0 <= Mathf.Min(n - 1, (int)((p.y + r) / Node)); c0++) for (int c1 = Mathf.Max(0, (int)((p.x - r) / Node)); c1 <= Mathf.Min(n - 1, (int)((p.x + r) / Node)); c1++) if ((Pos(c0 * n + c1) - p).sqrMagnitude < r * r) shut[c0 * n + c1] = true; }

            (float[] cost, int[] from) Spread(int a, HashSet<int> used, Vector2 free)
            {
                var cost = new float[n * n]; var from = new int[n * n]; System.Array.Fill(cost, float.MaxValue); System.Array.Fill(from, -1); var open = new SortedSet<(float, int)>(); cost[a] = 0f; open.Add((0f, a));
                while (open.Count > 0)
                {
                    (float c, int i) = open.Min; open.Remove(open.Min); int x = i % n, z = i / n;
                    for (int dz = -2; dz <= 2; dz++) for (int dx = -2; dx <= 2; dx++)
                    {
                        if (dx == 0 && dz == 0 || Mathf.Abs(dx) == 2 && Mathf.Abs(dz) != 1 || Mathf.Abs(dz) == 2 && Mathf.Abs(dx) != 1) continue; int u = x + dx, v = z + dz; if (u < 0 || v < 0 || u >= n || v >= n) continue; int k = v * n + u; Vector2 p = Pos(k); if (shut[k] || road[k] < 13f && (p - free).magnitude > 30f) continue; if (used != null && used.Contains(k) && (p - Pos(a)).magnitude > 30f) continue;          // the way down never meets the way up: two levels cannot cross
                        float l = Node * Mathf.Sqrt(dx * dx + dz * dz), grade = Mathf.Abs(At(k) - At(i)) / l; if (grade > 0.44f) continue; float e = l * (1f + (grade > 0.30f ? (grade - 0.30f) * 14f : 0f) + (grade < 0.06f ? 0.35f : 0f) + (wet[k] ? 1.5f : 0f) + (road[k] < 11f ? 6f : 0f));          // it turns away from the road at once, not along its edge
                        if (c + e >= cost[k]) continue; open.Remove((cost[k], k)); cost[k] = c + e; from[k] = i; open.Add((cost[k], k));
                    }
                }
                return (cost, from);
            }
            List<int> Path(int[] from, int to) { var p = new List<int>(); for (int c = to; c >= 0; c = from[c]) p.Add(c); p.Reverse(); return p; }

            // Places on lanes where it may leave: not too near the house or a junction, nearest first.
            var leave = new List<(float d, Vector2 p)>(); for (int r = 0; r < build.Roads.Count; r++) { Run road_ = build.Roads[r]; if (road_.Way.width > 6.6f) continue; for (int i = 12; i + 12 < road_.Count; i += 14) { bool clear = true; for (int k = i - 10; k <= i + 10; k++) clear &= build.OnOwnGround(r, k); float d = (road_.P[i] - start).magnitude; if (clear && d > 120f && d < 1100f && build.Owns(road_.P[i])) leave.Add((d, road_.P[i])); } } leave.Sort((a, b) => a.d.CompareTo(b.d));
            float best = 0f; List<int> way = null; Vector2 first = default, last = default; int tried = 0;
            foreach (var (_, a) in leave)
            {
                if (tried >= 60) break; int from0 = Cell(a); if (shut[from0]) continue; tried++; var (up, back) = Spread(from0, null, a); int top = -1; float gain = 0f; for (int c = 0; c < n * n; c++) if (up[c] > 420f && up[c] < 1000f && road[c] > 40f && (Pos(c) - a).magnitude > 220f) { float q = At(c) - At(from0); if (q > gain) { gain = q; top = c; } }
                if (top < 0 || gain < 25f) continue; List<int> climb = Path(back, top); var used = new HashSet<int>(); foreach (int c in climb) for (int dz = -2; dz <= 2; dz++) for (int dx = -2; dx <= 2; dx++) used.Add(c + dz * n + dx);
                foreach (var (_, b) in leave)
                {
                    if ((b - a).magnitude < 150f || (b - Pos(top)).magnitude < 200f || (b - Pos(top)).magnitude > 900f) continue; int to = Cell(b); if (shut[to]) continue; if (!_from.TryGetValue(top, out var down)) _from[top] = down = Spread(top, used, new Vector2(-1e6f, 0f)); int near = -1; float least = float.MaxValue; for (int c = 0; c < n * n; c++) { float q = (Pos(c) - b).magnitude; if (down.cost[c] < 1600f && q < 34f && q < least) { least = q; near = c; } } if (near < 0) continue;
                    List<int> descent = Path(down.from, near); int fords = 0; for (int k = 1; k < descent.Count; k++) if (wet[descent[k]] && !wet[descent[k - 1]]) fords++; float score = gain * 6f + Mathf.Min(2, fords) * 700f + Mathf.Min(1300f, climb.Count * 10f + descent.Count * 10f) * 0.4f; if (score <= best) continue; best = score; way = new List<int>(climb); way.AddRange(descent.GetRange(1, descent.Count - 1)); first = a; last = b;
                }
                _from.Clear();
            }
            if (way == null) return false; int Cell(Vector2 p) => Mathf.Clamp((int)(p.y / Node), 0, n - 1) * n + Mathf.Clamp((int)(p.x / Node), 0, n - 1);

            // From cells to a line a wheel can follow: smoothed until no bend is tighter than seven metres, then a point every quarter of a metre.
            var line = new List<Vector2> { first }; foreach (int c in way) if ((Pos(c) - first).magnitude > 9f && (Pos(c) - last).magnitude > 9f) line.Add(Pos(c)); line.Add(last); line = Even(line, 2f); for (int pass = 0; pass < 260; pass++) { var next = new List<Vector2>(line); for (int i = 1; i + 1 < line.Count; i++) { float bend = Vector2.Angle(line[i] - line[i - 1], line[i + 1] - line[i]); next[i] = Vector2.Lerp(line[i], (line[i - 1] + line[i + 1]) * 0.5f, pass < 24 || bend > 13f ? 0.5f : 0.02f); } line = next; }
            P.AddRange(Even(line, Along)); float s = 0f; for (int i = 0; i < P.Count; i++) { if (i > 0) s += Vector2.Distance(P[i], P[i - 1]); S.Add(s); } return Length > 500f;
        }
        float[] _h; readonly Dictionary<int, (float[] cost, int[] from)> _from = new Dictionary<int, (float[], int[])>();

        static List<Vector2> Even(List<Vector2> line, float step) { var o = new List<Vector2> { line[0] }; float left = step; for (int i = 1; i < line.Count; i++) { Vector2 a = line[i - 1], b = line[i]; float l = Vector2.Distance(a, b), at = 0f; while (l - at >= left) { at += left; o.Add(Vector2.Lerp(a, b, at / l)); left = step; } left -= l - at; } o.Add(line[^1]); return o; }

        void Heights(WorldBuild build)
        {
            int n = P.Count; foreach (Vector2 p in P) H.Add(build.Ground.Sample(p)); void Soft(int reach) { var q = new float[n]; double sum = 0; var pre = new double[n + 1]; for (int i = 0; i < n; i++) pre[i + 1] = sum += H[i]; for (int i = 0; i < n; i++) { int r = Mathf.Min(reach, Mathf.Min(i, n - 1 - i)); q[i] = (float)((pre[i + r + 1] - pre[i - r]) / (2 * r + 1)); } for (int i = 0; i < n; i++) H[i] = q[i]; }
            Soft(16); Soft(12); for (int pass = 0; pass < 3; pass++) { for (int i = 1; i < n; i++) H[i] = Mathf.Clamp(H[i], H[i - 1] - Steepest * Along, H[i - 1] + Steepest * Along); for (int i = n - 2; i >= 0; i--) H[i] = Mathf.Clamp(H[i], H[i + 1] - Steepest * Along, H[i + 1] + Steepest * Along); }
            // Through a stream it goes over the bed: a wheel deep.
            foreach (Run w in build.Waters) for (int k = 0; k < w.Count; k++) { float half = WorldBuild.BedHalf(w, k); if (half <= 0f || half > 6f) continue; for (int i = 0; i < n; i++) if ((P[i] - w.P[k]).sqrMagnitude < (half + 0.5f) * (half + 0.5f)) { H[i] = Mathf.Min(H[i], w.H[k] - 0.30f); H[i] = Mathf.Max(H[i], w.H[k] - 0.42f); _ford.Add(i); } }
            if (_ford.Count > 0) { for (int i = 1; i < n; i++) if (!_ford.Contains(i)) H[i] = Mathf.Clamp(H[i], H[i - 1] - Steepest * Along, H[i - 1] + Steepest * Along); for (int i = n - 2; i >= 0; i--) if (!_ford.Contains(i)) H[i] = Mathf.Clamp(H[i], H[i + 1] - Steepest * Along, H[i + 1] + Steepest * Along); }
            // It leaves the road and comes back to it level with the tar.
            foreach (bool end in new[] { false, true }) { int c = end ? n - 1 : 0; float road = Tar(build, P[c]); for (int k = 0; k < Mathf.Min(n, 72); k++) { int i = end ? n - 1 - k : k; H[i] = Mathf.Lerp(road + 0.02f, H[i], Mathf.SmoothStep(0f, 1f, (k * Along - 3f) / 14f)); } }
        }
        readonly HashSet<int> _ford = new HashSet<int>();
        static float Tar(WorldBuild build, Vector2 p) { float best = float.MaxValue, h = build.Ground.Sample(p); foreach (Run r in build.Roads) for (int i = 0; i < r.Count; i++) { float d = (r.P[i] - p).sqrMagnitude; if (d < best) { best = d; h = r.H[i]; } } return h; }

        // Stretches of thirty to seventy metres, by what the slope asks for; no two alike in a row.
        void Divide(WorldBuild build)
        {
            var rnd = new System.Random(_seed); float at = 12f; Stretches.Add(new Stretch { What = Kind.Earth, From = 0f, To = at }); Kind before = Kind.Earth; int turn = 0;
            Kind[] steep = { Kind.Ledges, Kind.Loose, Kind.Ruts, Kind.Rocks }, gentle = { Kind.Mud, Kind.Holes, Kind.Roots, Kind.Ruts }, middling = { Kind.Ruts, Kind.Rocks, Kind.Roots, Kind.Across, Kind.Holes };
            while (at < Length - 14f)
            {
                float to = Mathf.Min(Length - 12f, at + 30f + 34f * (float)rnd.NextDouble()); int a = Index(at), b = Index(to), wet = -1; for (int i = a; i < b && wet < 0; i++) if (_ford.Contains(i)) wet = i;
                if (wet >= 0 && S[wet] - 6f > at + 8f) { to = S[wet] - 6f; b = Index(to); wet = -1; } if (wet >= 0) { int e = wet; while (e + 1 < P.Count && (_ford.Contains(e + 1) || _ford.Contains(Mathf.Min(P.Count - 1, e + 12)))) e++; to = Mathf.Min(Length - 12f, S[e] + 6f); Stretches.Add(new Stretch { What = Kind.Ford, From = at, To = to }); before = Kind.Ford; at = to; continue; }
                float grade = Mathf.Abs(H[b] - H[a]) / Mathf.Max(1f, to - at); Kind[] from = grade > 0.20f ? steep : grade < 0.09f ? gentle : middling; Kind what = before; for (int k = 0; k < 6 && what == before; k++) what = from[turn++ % from.Length]; Stretches.Add(new Stretch { What = what, From = at, To = to }); if (what == Kind.Mud) for (float s = at + 6f; s < to - 5f; s += 6f + 5f * (float)rnd.NextDouble()) _pools.Add((s, ((float)rnd.NextDouble() - 0.5f) * 1.6f, 1.2f + 0.9f * (float)rnd.NextDouble())); before = what; at = to;
            }
            Stretches.Add(new Stretch { What = Kind.Earth, From = at, To = Length });
        }
        int Index(float s) => Mathf.Clamp(Mathf.RoundToInt(s / Along), 0, P.Count - 1);

        // ---- The ground.

        // What the surface does at a place: how far above or below the track's own line, and what it is made of.
        struct Bit { public float H, Mud, Rock, Gravel, Wet; }
        static float N(float x, float y) => Mathf.PerlinNoise(x + 131.7f, y + 57.3f); static float Bell(float x) => Mathf.Exp(-x * x);

        Bit One(Kind what, float s, float u)
        {
            float wander = (N(s * 0.05f, 3f) - 0.5f) * 0.7f, a = Mathf.Abs(u - wander) - 0.73f, ruts = Bell(a / 0.24f), fine = (N(s * 2.3f, u * 2.3f) - 0.5f) * 0.045f + (N(s * 0.7f, u * 0.7f) - 0.5f) * 0.09f; var b = new Bit { H = fine - 0.05f * ruts, Gravel = Mathf.Clamp01(N(s * 0.31f, u * 0.6f) * 2.2f - 0.85f) * 0.8f, Mud = Mathf.Clamp01(N(s * 0.12f + 60f, u * 0.4f) * 2.6f - 1.55f) * 0.7f }; b.Wet = b.Mud * 0.45f;
            switch (what)
            {
                case Kind.Ruts: { float deep = 0.13f + 0.22f * N(s * 0.13f, u > wander ? 9f : 2f); b.H += -deep * ruts + 0.07f * Bell((Mathf.Abs(a) - 0.40f) / 0.16f); b.Mud = 0.55f * ruts * N(s * 0.2f, 7f); b.Wet = b.Mud * 0.6f; break; }
                case Kind.Mud:
                {
                    // Deep and slippery, but with long, soft edges along the way: a lip that a wheel cannot climb in mud would hold a jeep for good (the test drives every stretch from several lines).
                    float r = Bell(a / 0.34f), pool = 0f; b.H += -(0.16f + 0.14f * N(s * 0.17f, 4f)) * r + 0.09f * Bell((Mathf.Abs(a) - 0.52f) / 0.18f) + (N(s * 0.8f, u * 1.4f + 9f) - 0.5f) * 0.09f;
                    foreach (var (ps, pu, pr) in _pools) { float along = (s - ps) / (pr * 1.6f), over = (u - pu) / pr, d2 = along * along + over * over; if (d2 >= 5f) continue; pool = Mathf.Max(pool, Mathf.Exp(-d2 * 0.9f)); b.Wet += Mathf.Exp(-d2 * 0.5f); }
                    b.H -= 0.24f * pool; b.Mud = Mathf.Clamp01(1.15f - Mathf.Max(0f, Mathf.Abs(u) - 1.6f)); b.Gravel = 0f; b.Wet = Mathf.Clamp01(b.Wet + 0.55f * b.Mud); break;
                }
                case Kind.Rocks: case Kind.Ford:
                {
                    float cell = what == Kind.Ford ? 0.62f : 0.95f, high = 0f; int cs = Mathf.FloorToInt(s / cell), cu = Mathf.FloorToInt(u / cell); for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) { var r = new System.Random(unchecked((cs + i) * 7919 ^ (cu + j) * 104729 ^ _seed)); float ox = (cs + i + 0.2f + 0.6f * (float)r.NextDouble()) * cell, oy = (cu + j + 0.2f + 0.6f * (float)r.NextDouble()) * cell, size = cell * (0.28f + 0.30f * (float)r.NextDouble()), top = size * (0.28f + 0.40f * (float)r.NextDouble()), q = ((s - ox) * (s - ox) + (u - oy) * (u - oy)) / (size * size); if (q < 1f) high = Mathf.Max(high, top * Mathf.Pow(1f - q, 0.42f)); }
                    b.H += high * (what == Kind.Ford ? 0.6f : 1f) - 0.05f; b.Rock = Mathf.Clamp01(high * 16f); b.Gravel = 1f - b.Rock; if (what == Kind.Ford) b.Wet = 0.9f; break;
                }
                case Kind.Ledges: { const float Tread = 5.2f; float slant = s + u * 0.45f + (N(u * 0.8f, s * 0.07f) - 0.5f) * 1.5f, k = slant / Tread, f = k - Mathf.Floor(k); float up = Climbs(s) ? 1f : -1f; float saw = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.86f, 0.97f, up > 0f ? f : 1f - f)) - (up > 0f ? f : 1f - f); b.H += 0.27f * saw * 1f + 0.03f * N(s * 3f, u * 3f); b.Rock = Mathf.Clamp01(0.35f + 1.2f * Bell((f - 0.93f) / 0.12f) + (N(s * 0.5f, u * 0.5f) - 0.5f)); b.Gravel = Mathf.Clamp01(0.8f - b.Rock); break; }
                case Kind.Roots: { float h = 0f; int c = Mathf.FloorToInt(s / 1.15f); for (int i = -2; i <= 2; i++) { var r = new System.Random(unchecked((c + i) * 6151 ^ _seed)); float at = (c + i + (float)r.NextDouble()) * 1.15f, tilt = ((float)r.NextDouble() - 0.5f) * 1.3f, tall = 0.05f + 0.10f * (float)r.NextDouble(), x = s - at - u * tilt - 0.12f * Mathf.Sin(u * 2.4f + i); h = Mathf.Max(h, tall * Bell(x / 0.17f)); } b.H += h - 0.05f * ruts; b.Mud = 0.35f; b.Rock = 0f; break; }
                case Kind.Holes: { float side = (float)System.Math.Tanh(u / 0.45f), wave = Mathf.Sin(s * 2f * Mathf.PI / 5.4f); b.H += 0.19f * wave * side * Mathf.Clamp01((2.4f - Mathf.Abs(u)) * 1.2f) - 0.04f; b.Mud = Mathf.Clamp01(-wave * side) * 0.6f; b.Wet = b.Mud * 0.5f; break; }
                case Kind.Across: b.H += u * 0.215f - 0.05f * ruts; break;
                case Kind.Loose: b.H += (N(s * 3.1f, u * 3.1f) - 0.5f) * 0.10f - 0.10f * ruts + (N(s * 0.45f, u * 0.9f) - 0.5f) * 0.16f; b.Gravel = 1f; break;
            }
            return b;
        }
        // The edge of what wheels have worn: never a ruled line.
        static float Ragged(float s, float u) => Half - 0.75f + 1.25f * N(s * 0.19f, u > 0f ? 21f : 33f) + 0.35f * (N(s * 1.1f, u > 0f ? 5f : 13f) - 0.5f);
        // Where grass and fallen leaves have the ground: the sides, and here and there the strip between the wheels.
        static float Green(Kind what, float s, float u) { float edge = Mathf.InverseLerp(-0.45f, 0.55f, Mathf.Abs(u) - Ragged(s, u) + (N(s * 1.7f, u * 1.7f) - 0.5f) * 1.1f), middle = what is Kind.Mud or Kind.Ford or Kind.Ledges ? 0f : Mathf.Clamp01(1f - Mathf.Abs(u - (N(s * 0.05f, 3f) - 0.5f) * 0.7f) / 0.36f) * Mathf.Clamp01(N(s * 0.09f, 71f) * 3.2f - 1.2f) * Mathf.Clamp01(N(s * 1.9f, u * 1.9f + 40f) * 2.4f - 0.5f); return Mathf.Clamp01(Mathf.Max(edge, middle)); }
        bool Climbs(float s) => H[Index(s + 6f)] >= H[Index(s - 6f)];

        Bit Look(float s, float u)
        {
            const float Blend = 7f; var o = new Bit(); float sum = 0f; foreach (Stretch t in Stretches) { float w = Mathf.Clamp01(Mathf.Min((s - t.From) / Blend, (t.To - s) / Blend) * 0.5f + 0.5f); if (w <= 0f) continue; if (t.From <= 0f && s < t.From + 1f || t.To >= Length && s > t.To - 1f) w = 1f; Bit b = One(t.What, s, u); o.H += b.H * w; o.Mud += b.Mud * w; o.Rock += b.Rock * w; o.Gravel += b.Gravel * w; o.Wet += b.Wet * w; sum += w; }
            if (sum > 0f) { o.H /= sum; o.Mud /= sum; o.Rock /= sum; o.Gravel /= sum; o.Wet /= sum; } float end = Mathf.Clamp01((Mathf.Min(s, Length - s) - 3.2f) / 5f); o.H *= end; return o;
        }

        // The terrain goes down under the track, and rises again to what it was a few steps to either side.
        void Shape(WorldBuild build)
        {
            for (int i = 0; i < P.Count; i += 16) { build.SignNear.Stamp(P[i], 14f); build.HouseNear.Stamp(P[i], 12f, -4f); }          // no trees on it, and none so near that it cannot be seen
            for (int i = 0; i < Index(16f); i += 4) build.SignNear.Stamp(P[i], 20f, 7f);          // the board can be read from the road
            build.Ground.BeginCarve(); for (int i = 0; i < P.Count; i += 4) if (S[i] > 5f && S[i] < Length - 5f) build.Ground.Stamp(P[i], H[i] - Under, Half + 0.5f, 3.4f); build.Ground.EndCarve(false);
            // Where it runs beside the road it leaves, the earth stays under the tar.
            build.Ground.BeginCarve(); for (int r = 0; r < build.Roads.Count; r++) { Run road = build.Roads[r]; float half = road.Way.width * 0.5f, reach = half + Half + 6f; for (int i = 0; i < road.Count; i++) { bool near = false; foreach (bool end in new[] { false, true }) for (int k = 0; k < Mathf.Min(P.Count, 240) && !near; k += 4) near = (P[end ? P.Count - 1 - k : k] - road.P[i]).sqrMagnitude < reach * reach; if (near && build.OnOwnGround(r, i)) build.Ground.Stamp(road.P[i], road.H[i] - GroundShaper.RoadBed, half + 1.2f, 1.5f, r + 1); } } build.Ground.EndCarve(true);
        }

        Vector2 Side(int i) { Vector2 d = P[Mathf.Min(P.Count - 1, i + 6)] - P[Mathf.Max(0, i - 6)]; d.Normalize(); return new Vector2(-d.y, d.x); }

        // ---- The scene.

        public void Create(WorldBuild build)
        {
            Transform root = new GameObject("Off-road Track").transform; var skin = new Material(Shader.Find("Idukki/Trail")); void Set(string slot, string set) { string b = MaterialLibrary.PolyHaven + set + "/T_" + set; skin.SetTexture(slot, MaterialLibrary.Load<Texture2D>(b + "_Albedo.jpg")); skin.SetTexture(slot + "N", MaterialLibrary.Load<Texture2D>(b + "_Normal.jpg")); } Set("_Earth", "Laterite"); Set("_Mud", "MudSeedlings"); Set("_Rock", "RockFace"); Set("_Gravel", "DirtRoad"); Set("_Grass", "LeafLitter"); skin = MaterialLibrary.Save(skin, "M_Trail");
            Material water = Rivers.Material("M_Water_Puddle", 2.5f, 0.12f, true); int per = Mathf.RoundToInt(Chunk / Along), number = 0;
            for (int from = 0; from < P.Count - 1; from += per)
            {
                int to = Mathf.Min(P.Count - 1, from + per); if (P.Count - 1 - to < per / 3) to = P.Count - 1; Vector2 mid = P[(from + to) / 2]; var origin = new Vector3(mid.x, H[(from + to) / 2], mid.y); var go = new GameObject($"Track {++number}") { isStatic = true }; go.transform.SetParent(root, false); go.transform.position = origin; var lods = new List<LOD>();
                foreach ((int step, int across, float until) in new[] { (1, 30, 0.10f), (4, 10, 0.012f) })
                {
                    Mesh mesh = Piece(build, from, to, step, across, origin); build.Meshes.Add(mesh, "Track"); var part = new GameObject("LOD" + lods.Count) { isStatic = true }; part.transform.SetParent(go.transform, false); part.AddComponent<MeshFilter>().sharedMesh = mesh; var draw = part.AddComponent<MeshRenderer>(); draw.sharedMaterial = skin; draw.shadowCastingMode = ShadowCastingMode.Off; lods.Add(new LOD(until, new Renderer[] { draw })); if (lods.Count == 1) go.AddComponent<MeshCollider>().sharedMesh = mesh;
                }
                var group = go.AddComponent<LODGroup>(); group.SetLODs(lods.ToArray()); group.RecalculateBounds(); var line = new List<Vector3>(); var grip = new List<float>(); var soft = new List<float>(); var wet = new List<float>();
                for (int i = from; i <= to; i += 2) { (float g, float q, float m) = Holds(S[i]); line.Add(new Vector3(P[i].x, H[i], P[i].y) - origin); grip.Add(g); soft.Add(q); wet.Add(m); } go.AddComponent<TrailSurface>().Configure(line.ToArray(), grip.ToArray(), soft.ToArray(), wet.ToArray()); if (to == P.Count - 1) break;
            }
            // Water stands in the holes of the mud.
            foreach (var (s, u, r) in _pools) { int i = Index(s); Vector2 side = Side(i), c = P[i] + side * u; float slope = Mathf.Abs(H[Index(s + 2f)] - H[Index(s - 2f)]) / 4f; if (slope > 0.07f) continue; float level = H[i] - 0.17f; var v = new List<Vector3> { new Vector3(c.x, level, c.y) }; var t = new List<int>(); const int Seg = 18; for (int k = 0; k < Seg; k++) { float a = k * 2f * Mathf.PI / Seg; v.Add(new Vector3(c.x + Mathf.Cos(a) * r * 1.25f, level, c.y + Mathf.Sin(a) * r * 1.25f)); t.AddRange(new[] { 0, 1 + (k + 1) % Seg, 1 + k }); } var m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); build.Meshes.Add(m, "Puddle"); var go = new GameObject("Puddle") { isStatic = true }; go.transform.SetParent(root, false); go.AddComponent<MeshFilter>().sharedMesh = m; var draw = go.AddComponent<MeshRenderer>(); draw.sharedMaterial = water; draw.shadowCastingMode = ShadowCastingMode.Off; }
            var stones = new List<Boulders.Boulder>(); var rnd = new System.Random(_seed); for (float s = 14f; s < Length - 14f; s += 1.6f) { int i = Index(s); Stretch t = Stretches.Find(q => s >= q.From && s < q.To); bool rocky = t != null && t.What is Kind.Rocks or Kind.Ledges or Kind.Loose or Kind.Ford; for (int k = 0; k < (rocky ? 4 : 2); k++) stones.Add(Boulders.On(build, P[i] + Side(i) * ((float)rnd.NextDouble() * 2f - 1f) * (Half + 1.4f), 0.07f + 0.13f * (float)rnd.NextDouble(), rnd)); if (rnd.NextDouble() > (rocky ? 0.75 : 0.22)) continue; float size = 0.25f + 1.3f * Mathf.Pow((float)rnd.NextDouble(), 2.4f); float off = (Half + 0.25f + size * 0.5f + 1.6f * (float)rnd.NextDouble()) * (rnd.NextDouble() < 0.5 ? -1f : 1f); stones.Add(Boulders.On(build, P[i] + Side(i) * off, size, rnd)); } Boulders.Create(build, stones, "Track Boulders");
            Board(build, root); var place = new GameObject("Off-road Track Start"); place.transform.SetParent(root, false); place.transform.position = new Vector3(P[0].x, H[0], P[0].y); var name = place.AddComponent<WorldPlace>(); name.DisplayName = "Off-road Track"; name.Kind = "attraction";
        }

        // Grip as a share of dry tarmac, how the ground holds a wheel back, and how wet it is.
        (float grip, float soft, float wet) Holds(float s)
        {
            float g = 0f, q = 0f, m = 0f, sum = 0f; foreach (Stretch t in Stretches) { float w = Mathf.Clamp01(Mathf.Min(s - t.From, t.To - s) * 0.5f + 0.5f); if (w <= 0f) continue; (float a, float b, float c) = t.What switch { Kind.Mud => (0.52f, 0.115f, 0.95f), Kind.Ruts => (0.70f, 0.05f, 0.45f), Kind.Rocks => (0.80f, 0.03f, 0.1f), Kind.Ledges => (0.84f, 0.02f, 0.05f), Kind.Roots => (0.68f, 0.04f, 0.35f), Kind.Holes => (0.70f, 0.045f, 0.4f), Kind.Loose => (0.64f, 0.05f, 0.05f), Kind.Ford => (0.62f, 0.06f, 1f), _ => (0.76f, 0.035f, 0.15f) }; g += a * w; q += b * w; m += c * w; sum += w; } return sum > 0f ? (g / sum, q / sum, m / sum) : (0.76f, 0.035f, 0.15f);
        }

        Mesh Piece(WorldBuild build, int from, int to, int step, int across, Vector3 origin)
        {
            var rows = new List<int>(); for (int i = from; i < to; i += step) rows.Add(i); rows.Add(to); int w = across + 1; var v = new Vector3[rows.Count * w]; var uv = new Vector2[v.Length]; var c = new Color[v.Length]; var green = new Vector2[v.Length]; var t = new List<int>();
            for (int r = 0; r < rows.Count; r++)
            {
                int i = rows[r]; Vector2 side = Side(i); for (int k = 0; k < w; k++)
                {
                    float q = k * 2f / across - 1f, u = q * Edge; Vector2 p = P[i] + side * u; Bit b = Look(S[i], u); float out_ = Mathf.SmoothStep(0f, 1f, (Mathf.Abs(u) - Ragged(S[i], u)) / (Edge - Half)), end = Mathf.Clamp01((Mathf.Min(S[i], Length - S[i]) - 3f) / 5f), ground = build.Ground.Sample(p) - 0.07f; if (end < 1f) ground = Mathf.Lerp(H[i] - 0.10f, ground, end);
                    float h = Mathf.Lerp(H[i] + b.H, ground, out_); if (S[i] < 3f || Length - S[i] < 3f) h = H[i] - 0.05f; if (Mathf.Min(S[i], Length - S[i]) < 14f) h = Mathf.Min(h, UnderTheTar(build, p)); int o = r * w + k; v[o] = new Vector3(p.x, h, p.y) - origin; uv[o] = p; { Stretch here = Stretches.Find(z => S[i] >= z.From && S[i] < z.To); green[o] = new Vector2(Green(here?.What ?? Kind.Earth, S[i], u) * end, 0f); } c[o] = new Color(b.Mud * (1f - out_), b.Rock * (1f - out_ * 0.6f), Mathf.Lerp(b.Gravel, 0.15f, out_), b.Wet * (1f - out_)); if (r + 1 < rows.Count && k + 1 < w) t.AddRange(new[] { o, o + 1, o + w, o + 1, o + w + 1, o + w });
                }
            }
            var m = new Mesh { indexFormat = v.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16, vertices = v, uv = uv, uv2 = green, colors = c }; m.SetTriangles(t, 0); m.RecalculateNormals(); if (m.normals[m.normals.Length / 2].y < 0f) { t.Reverse(); m.SetTriangles(t, 0); m.RecalculateNormals(); } m.RecalculateBounds(); return m;
        }

        // Where the track leaves a road the tar lies on top of it: under the tar it dives away, and beside it the earth comes up to the edge and no higher.
        static float UnderTheTar(WorldBuild build, Vector2 p)
        {
            float most = float.MaxValue; foreach (Run r in build.Roads) for (int i = 0; i + 1 < r.Count; i++)
            {
                if ((r.P[i] - p).sqrMagnitude > 64f) continue; Vector2 ab = r.P[i + 1] - r.P[i]; float t = Mathf.Clamp01(Vector2.Dot(p - r.P[i], ab) / Mathf.Max(1e-4f, ab.sqrMagnitude)), off = (r.P[i] + ab * t - p).magnitude - r.Way.width * 0.5f, top = Mathf.Lerp(r.H[i], r.H[i + 1], t);
                if (off < 1.5f) most = Mathf.Min(most, off < 0.1f ? top - 0.12f : top - 0.03f + (off - 0.1f) * 0.2f);
            }
            return most;
        }

        // The board where it begins, facing the road, on two posts.
        void Board(WorldBuild build, Transform root)
        {
            int i = Index(9f); Vector2 side = Side(i), at = P[i] + side * (Edge + 0.9f), way = new Vector2(side.y, -side.x); var foot = new Vector3(at.x, build.Ground.Sample(at), at.y); var face = -new Vector3(way.x, 0f, way.y); if (Vector2.Dot(P[0] - P[i], new Vector2(face.x, face.z)) < 0f) face = -face;
            var go = new GameObject("Off-road Track Board") { isStatic = true }; go.transform.SetParent(root, false); go.transform.SetPositionAndRotation(foot, Quaternion.LookRotation(-face)); var wood = new Material(Shader.Find("Universal Render Pipeline/Lit")); wood.SetTexture("_BaseMap", MaterialLibrary.Load<Texture2D>("Assets/_Project/Art/Signs/T_Trail_Sign.png")); wood.SetFloat("_Smoothness", 0.2f); wood = MaterialLibrary.Save(wood, "M_Trail_Sign");
            var m = new Mesh { vertices = new[] { new Vector3(-0.8f, 1.1f, 0f), new Vector3(-0.8f, 2.1f, 0f), new Vector3(0.8f, 2.1f, 0f), new Vector3(0.8f, 1.1f, 0f) }, uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) }, triangles = new[] { 0, 1, 2, 0, 2, 3 } }; m.RecalculateNormals(); m.RecalculateTangents(); build.Meshes.Add(m, "Board"); go.AddComponent<MeshFilter>().sharedMesh = m; go.AddComponent<MeshRenderer>().sharedMaterial = wood;
            Material bark = MaterialLibrary.Plain("M_Trail_Post", new Color(0.23f, 0.15f, 0.09f), 0.15f); void Post(Vector3 p, Vector3 s) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.isStatic = true; g.name = "Post"; g.transform.SetParent(go.transform, false); g.transform.localPosition = p; g.transform.localScale = s; g.GetComponent<MeshRenderer>().sharedMaterial = bark; } Post(new Vector3(-0.7f, 0.9f, 0.07f), new Vector3(0.11f, 2.6f, 0.11f)); Post(new Vector3(0.7f, 0.9f, 0.07f), new Vector3(0.11f, 2.6f, 0.11f)); Post(new Vector3(0f, 1.6f, 0.025f), new Vector3(1.62f, 1.02f, 0.03f));
        }
    }
}
