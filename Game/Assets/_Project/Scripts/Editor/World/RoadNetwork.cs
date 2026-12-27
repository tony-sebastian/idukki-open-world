using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    /// <summary>A road or waterway resampled at a fixed step, with a height per sample.</summary>
    public sealed class Run
    {
        /// <summary>Metres of the road before this stretch begins, so that its texture runs on from tile to tile.</summary>
        public float Gone;
        public Way Way; public List<Vector2> P = new(); public List<float> H = new(); public List<bool> Inside = new(), IsNode = new();
        public int Count => P.Count;
    }

    public struct Junction { public Vector2 P; public float H, Width; public List<(int run, int idx)> Nodes; }

    /// <summary>The tarmac of one junction as a single surface, with the ground it needs under it.</summary>
    public sealed class JunctionPatch
    {
        public int Junction; public Mesh Surface, Skirt; public Vector2 Centre; public float Reach;     // Reach: how far from the centre the surface extends
        public readonly List<int> Members = new List<int>();                                // the junctions it covers (several, when they are a few metres apart)
        public readonly List<int> Roads = new List<int>();                                  // the roads that meet here (indices into the list of runs)
        public readonly List<(Vector2 p, float h)> Ground = new List<(Vector2, float)>();    // points of the surface, close enough together to shape the terrain under it
    }

    /// <summary>A stretch of road that passes over a river or stream: samples Start..End of road Run, bank to bank.</summary>
    public sealed class Crossing { public int Run, Start, End; public float WaterLevel; public bool River; }

    public static class RoadNetwork
    {
        public const float Step = 2f;

        public static Run Resample(Way way, HeightField hf, float margin = 3f) => Resample(way, hf.Sample, p => p.x > margin && p.y > margin && p.x < hf.SizeX - margin && p.y < hf.SizeZ - margin);

        /// <summary>A road or river as a point every two metres, at the height of the ground.</summary>
        public static Run Resample(Way way, System.Func<Vector2, float> height, System.Func<Vector2, bool> inside)
        {
            var r = new Run { Way = way }; float[] pts = way.pts;
            void Add(Vector2 p, bool node)
            {
                r.P.Add(p); r.H.Add(height(p)); r.IsNode.Add(node);
                r.Inside.Add(inside(p));
            }
            for (int i = 0; i + 3 < pts.Length; i += 2)
            {
                var a = new Vector2(pts[i], pts[i + 1]); var b = new Vector2(pts[i + 2], pts[i + 3]);
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / Step));
                for (int k = 0; k < n; k++) Add(Vector2.Lerp(a, b, k / (float)n), k == 0);
                if (i + 4 >= pts.Length) Add(b, true);
            }
            return r;
        }

        public static void Smooth(Run r, int window, int passes)
        {
            for (int pass = 0; pass < passes; pass++)
            {
                var src = r.H.ToArray();
                for (int i = 0; i < r.Count; i++)
                {
                    float sum = 0; int n = 0;
                    for (int k = Mathf.Max(0, i - window); k <= Mathf.Min(r.Count - 1, i + window); k++) { sum += src[k]; n++; }
                    r.H[i] = sum / n;
                }
            }
        }

        /// <summary>
        /// Roads that share an OpenStreetMap node must meet at one height. Each shared node gets the average height of the
        /// roads through it, and every road is bent smoothly to pass through its junction heights.
        /// </summary>
        public static List<Junction> JoinAtJunctions(List<Run> runs)
        {
            var nodes = new Dictionary<long, List<(int run, int idx)>>();
            for (int r = 0; r < runs.Count; r++)
                for (int i = 0; i < runs[r].Count; i++)
                    if (runs[r].IsNode[i])
                    {
                        long key = ((long)Mathf.RoundToInt(runs[r].P[i].x * 4f) << 32) ^ (uint)Mathf.RoundToInt(runs[r].P[i].y * 4f);
                        if (!nodes.TryGetValue(key, out var list)) nodes[key] = list = new List<(int, int)>();
                        list.Add((r, i));
                    }
            var pinned = new Dictionary<int, SortedDictionary<int, float>>(); var junctions = new List<Junction>();
            foreach (var list in nodes.Values)
            {
                var distinct = new HashSet<int>(); foreach (var e in list) distinct.Add(e.run);
                if (distinct.Count < 2) continue;
                float avg = 0, width = 0; foreach (var (run, idx) in list) { avg += runs[run].H[idx]; width = Mathf.Max(width, runs[run].Way.width); }
                avg /= list.Count;
                foreach (var (run, idx) in list)
                {
                    if (!pinned.TryGetValue(run, out var map)) pinned[run] = map = new SortedDictionary<int, float>();
                    map[idx] = avg - runs[run].H[idx];
                }
                var first = list[0]; if (runs[first.run].Inside[first.idx]) junctions.Add(new Junction { P = runs[first.run].P[first.idx], H = avg, Width = width, Nodes = list });
            }
            const int Fade = 40;   // samples (80 m) over which an end correction dies away
            foreach (var kv in pinned)
            {
                Run r = runs[kv.Key]; var idxs = new List<int>(kv.Value.Keys); var delta = new float[r.Count];
                for (int i = 0; i < r.Count; i++)
                {
                    int hi = idxs.BinarySearch(i); if (hi < 0) hi = ~hi;
                    if (hi == 0) delta[i] = kv.Value[idxs[0]] * Mathf.SmoothStep(0, 1, 1f - Mathf.Min(1f, (idxs[0] - i) / (float)Fade));
                    else if (hi >= idxs.Count) delta[i] = kv.Value[idxs[^1]] * Mathf.SmoothStep(0, 1, 1f - Mathf.Min(1f, (i - idxs[^1]) / (float)Fade));
                    else { int a = idxs[hi - 1], b = idxs[hi]; delta[i] = a == b ? kv.Value[a] : Mathf.Lerp(kv.Value[a], kv.Value[b], Mathf.SmoothStep(0, 1, (i - a) / (float)(b - a))); }
                }
                for (int i = 0; i < r.Count; i++) r.H[i] += delta[i];
            }
            return junctions;
        }

        /// <summary>The steepest a road is built, as rise over run: a main road, the concrete side roads of these hills, a jeep track.</summary>
        public static float SteepestGrade(Way way) => way.cls switch { "primary" or "secondary" or "tertiary" or "trunk" => 0.20f, "track" or "path" => 0.35f, _ => 0.30f };

        /// <summary>
        /// Holds every road to a slope a road can have. Heights from satellites are 30 m apart and catch tree tops and gullies, so a road
        /// laid on them has pitches of 50 or 60 per cent that no engineer would build and no vehicle can climb. The whole network is one
        /// problem: at each point the lowest height the rest of the network allows, and the highest, are found by walking out along the
        /// roads in every direction, and the road takes the middle of the two. That is never steeper than allowed anywhere, meets at
        /// every junction, and changes nothing where the ground was gentle. The land is then cut or filled to it (GroundShaper).
        /// </summary>
        /// <returns>The largest change of height made, in metres.</returns>
        public static float LimitGrades(List<Run> runs)
        {
            static (int, int) Key(Vector2 p) => (Mathf.RoundToInt(p.x * 4f), Mathf.RoundToInt(p.y * 4f));
            var shared = new Dictionary<(int, int), List<(int run, int idx)>>();
            for (int r = 0; r < runs.Count; r++) for (int i = 0; i < runs[r].Count; i++) if (runs[r].IsNode[i] || i == 0 || i == runs[r].Count - 1) { if (!shared.TryGetValue(Key(runs[r].P[i]), out var l)) shared[Key(runs[r].P[i])] = l = new List<(int, int)>(); l.Add((r, i)); }
            var meets = new List<List<(int run, int idx)>>(); foreach (var l in shared.Values) if (l.Count > 1) meets.Add(l);

            // sign +1: the lowest heights that still reach every neighbour; -1: the highest (the same walk upside down).
            float[][] Envelope(float sign)
            {
                var h = new float[runs.Count][]; for (int r = 0; r < runs.Count; r++) { h[r] = runs[r].H.ToArray(); if (sign < 0f) for (int i = 0; i < h[r].Length; i++) h[r][i] = -h[r][i]; }
                for (int pass = 0; pass < 400; pass++)
                {
                    bool moved = false;
                    for (int r = 0; r < runs.Count; r++)
                    {
                        float grade = SteepestGrade(runs[r].Way); float[] a = h[r];
                        for (int i = 1; i < a.Length; i++) { float most = a[i - 1] + grade * Vector2.Distance(runs[r].P[i], runs[r].P[i - 1]); if (a[i] > most + 1e-4f) { a[i] = most; moved = true; } }
                        for (int i = a.Length - 2; i >= 0; i--) { float most = a[i + 1] + grade * Vector2.Distance(runs[r].P[i], runs[r].P[i + 1]); if (a[i] > most + 1e-4f) { a[i] = most; moved = true; } }
                    }
                    foreach (var meet in meets) { float low = float.MaxValue; foreach (var (r, i) in meet) low = Mathf.Min(low, h[r][i]); foreach (var (r, i) in meet) if (h[r][i] > low + 1e-4f) { h[r][i] = low; moved = true; } }
                    if (!moved) break;
                }
                return h;
            }
            float[][] below = Envelope(1f), above = Envelope(-1f); float largest = 0f; int points = 0, far = 0;
            for (int r = 0; r < runs.Count; r++) for (int i = 0; i < runs[r].Count; i++) { float h = 0.5f * (below[r][i] - above[r][i]); points++; if (Mathf.Abs(h - runs[r].H[i]) > 3f) far++; largest = Mathf.Max(largest, Mathf.Abs(h - runs[r].H[i])); runs[r].H[i] = h; }
            Debug.Log($"IDUKKI_GRADES {far} of {points} road points moved more than 3 m, the most {largest:0.0} m"); return largest;
        }

        /// <summary>
        /// Finds where roads pass over water. A road sample is over water when it lies within the channel (bed plus banks) of the nearest
        /// waterway; neighbouring samples form one crossing. Long stretches are a road running beside a stream, not a crossing, and are left out.
        /// </summary>
        public static List<Crossing> FindCrossings(List<Run> roads, List<Run> waters, System.Func<Run, float> channelHalfWidth)
        {
            const int MaxStreamSamples = 16, MaxRiverSamples = 34, Gap = 3; const float Cell = 32f; var found = new List<Crossing>();
            // The water in squares of 32 metres (no channel is wider), so that a road asks only the water beside it.
            var near = new Dictionary<(int, int), List<(Vector2 p, float h, float half2, bool river)>>();
            foreach (Run w in waters) { float half = channelHalfWidth(w); for (int k = 0; k < w.Count; k++) { var key = (Mathf.FloorToInt(w.P[k].x / Cell), Mathf.FloorToInt(w.P[k].y / Cell)); if (!near.TryGetValue(key, out var l)) near[key] = l = new List<(Vector2, float, float, bool)>(); l.Add((w.P[k], w.H[k], half * half, w.Way.cls == "river")); } }
            for (int ri = 0; ri < roads.Count; ri++)
            {
                Run r = roads[ri]; int start = -1, last = -1; float level = float.MinValue; bool river = false;
                void Close()
                {
                    if (start >= 0)
                    {
                        int a = Mathf.Max(0, start - 1), b = Mathf.Min(r.Count - 1, last + 1);
                        if (b - a >= 2 && b - a <= (river ? MaxRiverSamples : MaxStreamSamples)) found.Add(new Crossing { Run = ri, Start = a, End = b, WaterLevel = level, River = river });
                    }
                    start = -1; level = float.MinValue; river = false;
                }
                for (int i = 0; i < r.Count; i++)
                {
                    if (!r.Inside[i]) continue;
                    float best = float.MaxValue, bestLevel = 0f; bool bestRiver = false;
                    int cx = Mathf.FloorToInt(r.P[i].x / Cell), cz = Mathf.FloorToInt(r.P[i].y / Cell);
                    for (int dx = -1; dx <= 1; dx++) for (int dz = -1; dz <= 1; dz++)
                        if (near.TryGetValue((cx + dx, cz + dz), out var beside))
                            foreach (var w in beside) { float d2 = (w.p - r.P[i]).sqrMagnitude; if (d2 < w.half2 && d2 < best) { best = d2; bestLevel = w.h; bestRiver = w.river; } }
                    if (best == float.MaxValue) continue;
                    if (start >= 0 && i - last > Gap) Close();
                    if (start < 0) start = i;
                    last = i; level = Mathf.Max(level, bestLevel); river |= bestRiver;
                }
                Close();
            }
            return found;
        }

        /// <summary>Clearance from the water surface to the top of the deck: slab thickness plus room for the stream in flood.</summary>
        public static float DeckHeightAboveWater(Crossing c) => c.River ? 2.6f : 1.15f;

        /// <summary>Lifts each crossing clear of the water as a straight deck, with approaches that rise gently over 44 m on either side.</summary>
        public static void RaiseDecks(List<Run> roads, List<Crossing> crossings)
        {
            const int Approach = 22;
            foreach (Crossing c in crossings)
            {
                Run r = roads[c.Run]; float deckMin = c.WaterLevel + DeckHeightAboveWater(c), lift = 0f;
                for (int i = c.Start; i <= c.End; i++) lift = Mathf.Max(lift, deckMin - r.H[i]);
                if (lift > 0.001f)
                    for (int i = Mathf.Max(0, c.Start - Approach); i <= Mathf.Min(r.Count - 1, c.End + Approach); i++)
                    {
                        int d = i < c.Start ? c.Start - i : i > c.End ? i - c.End : 0;
                        r.H[i] += lift * Mathf.SmoothStep(1f, 0f, d / (float)Approach);
                    }
                float ha = r.H[c.Start], hb = r.H[c.End];
                for (int i = c.Start; i <= c.End; i++) r.H[i] = Mathf.Max(deckMin, Mathf.Lerp(ha, hb, (i - c.Start) / (float)(c.End - c.Start)));
            }
        }

        /// <summary>
        /// Roads that meet must meet at one height. Raising a bridge deck can leave the road that ends on its approach standing above
        /// the road it continues into: a step in the tarmac. Wherever points of different roads coincide, the lower ones are brought
        /// up to the highest (a deck never comes down) and each road is eased to its new height over <paramref name="blend"/> points.
        /// Junctions at those places take the same height.
        /// </summary>
        public static void CloseSteps(List<Run> runs, List<Junction> junctions, int blend = 14)
        {
            static (int, int) Key(Vector2 p) => (Mathf.RoundToInt(p.x * 4f), Mathf.RoundToInt(p.y * 4f));       // quarter-metre grid
            for (int pass = 0; pass < 4; pass++)                                                                   // easing one joint can nudge its neighbour
            {
                var meeting = new Dictionary<(int, int), List<(int run, int idx)>>();
                for (int r = 0; r < runs.Count; r++)
                    for (int i = 0; i < runs[r].Count; i++)
                        if (runs[r].IsNode[i] || i == 0 || i == runs[r].Count - 1)
                        {
                            if (!meeting.TryGetValue(Key(runs[r].P[i]), out var list)) meeting[Key(runs[r].P[i])] = list = new List<(int, int)>(); list.Add((r, i));
                        }
                bool moved = false;
                foreach (List<(int run, int idx)> group in meeting.Values)
                {
                    if (group.Count < 2) continue;
                    float top = float.MinValue; foreach ((int run, int idx) in group) top = Mathf.Max(top, runs[run].H[idx]);
                    foreach ((int run, int idx) in group)
                    {
                        Run r = runs[run]; float lift = top - r.H[idx]; if (lift < 0.005f) continue;
                        moved = true;
                        for (int k = -blend; k <= blend; k++) { int i = idx + k; if (i >= 0 && i < r.Count) r.H[i] += lift * Mathf.SmoothStep(1f, 0f, Mathf.Abs(k) / (float)blend); }
                    }
                }
                if (!moved) break;
            }
            if (junctions == null) return;
            var highest = new Dictionary<(int, int), float>();
            foreach (Run r in runs) for (int i = 0; i < r.Count; i++) if (r.IsNode[i] || i == 0 || i == r.Count - 1) { var key = Key(r.P[i]); if (!highest.TryGetValue(key, out float had) || r.H[i] > had) highest[key] = r.H[i]; }
            for (int j = 0; j < junctions.Count; j++)
            {
                Junction junction = junctions[j]; float top = junction.H; (int kx, int kz) = Key(junction.P);
                for (int dx = -1; dx <= 1; dx++) for (int dz = -1; dz <= 1; dz++) if (highest.TryGetValue((kx + dx, kz + dz), out float h)) top = Mathf.Max(top, h);
                junction.H = top; junctions[j] = junction;
            }
        }

        /// <summary>
        /// A road that ends on another road leaves it from its edge, not from its middle. The tarmac of the road it joins is level
        /// across, so for as far as the ending road is still on that tarmac it stays at one height: the highest it has there
        /// (a bridge deck close to the junction never comes down). Beyond the edge it is eased back to its own line over
        /// <paramref name="blend"/> points. <see cref="CloseSteps"/>, run after this, brings the joined road up to the same height
        /// at the junction. Without this a side road that climbs from the junction has risen a third of a metre by the time it
        /// crosses the main road's edge, and stands on it as a step.
        /// </summary>
        public static void LevelEndsOnTheRoadTheyJoin(List<Run> runs, int blend = 10)
        {
            static (int, int) Key(Vector2 p) => (Mathf.RoundToInt(p.x * 4f), Mathf.RoundToInt(p.y * 4f));       // quarter-metre grid
            // The widest road through each point where roads meet, and which road that is.
            var joined = new Dictionary<(int, int), (int run, float half)>();
            for (int r = 0; r < runs.Count; r++)
                for (int i = 1; i < runs[r].Count - 1; i++)             // passing through, not ending
                {
                    if (!runs[r].IsNode[i]) continue;
                    float half = runs[r].Way.width * 0.5f;
                    if (!joined.TryGetValue(Key(runs[r].P[i]), out var widest) || half > widest.half) joined[Key(runs[r].P[i])] = (r, half);
                }
            for (int r = 0; r < runs.Count; r++)
            {
                Run road = runs[r];
                if (road.Count < 3) continue;
                foreach (int end in new[] { 0, road.Count - 1 })
                {
                    if (!joined.TryGetValue(Key(road.P[end]), out var through) || through.run == r) continue;
                    int step = end == 0 ? 1 : -1;
                    // How many points of this road are still on the other road's tarmac, and the highest of them.
                    float onTarmac = through.half + 0.5f;
                    int last = end;
                    float top = road.H[end];
                    for (int i = end + step; i > 0 && i < road.Count - 1 && Vector2.Distance(road.P[i], road.P[end]) <= onTarmac; i += step)
                    {
                        last = i;
                        top = Mathf.Max(top, road.H[i]);
                    }
                    if (last == end) continue;
                    float rise = top - road.H[last];                     // what the first point beyond the level stretch must make up
                    for (int i = end; i != last + step; i += step) road.H[i] = top;
                    for (int k = 1; k <= blend; k++)
                    {
                        int i = last + step * k;
                        if (i < 0 || i >= road.Count) break;
                        road.H[i] += rise * Mathf.SmoothStep(1f, 0f, k / (float)(blend + 1));
                    }
                }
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
            const float Cell = 8f, SeparateLevels = 1f;      // further apart than this in height, two roads are not one surface (the legs of a hairpin)
            int n = runs.Count; var rank = new float[n];
            for (int r = 0; r < n; r++) rank[r] = runs[r].Way.width * 10f - r * 0.001f;
            if (crossings != null) foreach (Crossing c in crossings) rank[c.Run] += 1000f;
            var order = new List<int>(); for (int r = 0; r < n; r++) order.Add(r); order.Sort((x, y) => rank[y].CompareTo(rank[x]));

            var grid = new Dictionary<(int, int), List<(int run, int idx)>>();
            foreach (int r in order)                                   // greater roads first: each conforms only to roads already final
            {
                Run run = runs[r]; float half = run.Way.width * 0.5f; var delta = new float[run.Count]; var over = new bool[run.Count]; bool any = false;
                for (int i = 0; i < run.Count; i++)
                {
                    int cx = Mathf.FloorToInt(run.P[i].x / Cell), cy = Mathf.FloorToInt(run.P[i].y / Cell); float best = float.MaxValue;
                    for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++)
                        if (grid.TryGetValue((cx + dx, cy + dy), out var list))
                            foreach ((int other, int idx) in list)
                            {
                                float reach = (half + runs[other].Way.width * 0.5f) * 0.9f, d = (runs[other].P[idx] - run.P[i]).sqrMagnitude;
                                if (d < reach * reach && d < best && Mathf.Abs(runs[other].H[idx] - run.H[i]) < SeparateLevels) { best = d; delta[i] = runs[other].H[idx] - run.H[i]; over[i] = true; any = true; }
                            }
                }
                if (any)
                    for (int i = 0; i < run.Count; i++)
                    {
                        if (over[i]) { run.H[i] += delta[i]; continue; }
                        for (int k = 1; k <= ease; k++)                 // not overlapping: follow the nearest overlapping point, less the further away
                        {
                            int j = i - k >= 0 && over[i - k] ? i - k : i + k < run.Count && over[i + k] ? i + k : -1;
                            if (j >= 0) { run.H[i] += delta[j] * Mathf.SmoothStep(1f, 0f, k / (float)(ease + 1)); break; }
                        }
                    }
                for (int i = 0; i < run.Count; i++)
                {
                    var key = (Mathf.FloorToInt(run.P[i].x / Cell), Mathf.FloorToInt(run.P[i].y / Cell));
                    if (!grid.TryGetValue(key, out var list)) grid[key] = list = new List<(int, int)>(); list.Add((r, i));
                }
            }
        }

        /// <summary>For each road, which samples are on a crossing (no ground is built under those).</summary>
        public static bool[][] OverWater(List<Run> roads, List<Crossing> crossings)
        {
            var over = new bool[roads.Count][]; for (int i = 0; i < roads.Count; i++) over[i] = new bool[roads[i].Count];
            foreach (Crossing c in crossings) for (int i = c.Start; i <= c.End; i++) over[c.Run][i] = true;
            return over;
        }

        /// <summary>
        /// The structure of a crossing, under and beside the road surface: a concrete deck slab, a parapet wall on each side, an abutment
        /// at each end set into the bank, and on river spans piers standing on the bed. A stream crossing gets the same with lower parapets
        /// (a culvert bridge). Faces have their own vertices so edges stay sharp.
        /// </summary>
        public static Mesh Bridge(Run r, Crossing c, HeightField hf)
        {
            const float SlabThickness = 0.5f, DeckOverhang = 0.45f, ParapetThickness = 0.24f, PierSpacing = 9f, PierThickness = 0.9f, AbutmentLength = 1.4f, AbutmentDepth = 2.8f;
            float parapet = c.River ? 1.0f : 0.9f, halfRoad = r.Way.width * 0.5f;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 cc, Vector3 d, Vector3 outward)
            {
                int n = v.Count; v.Add(a); v.Add(b); v.Add(cc); v.Add(d);
                bool flat = Mathf.Abs(outward.y) > 0.7f; foreach (Vector3 p in new[] { a, b, cc, d }) uv.Add(flat ? new Vector2(p.x, p.z) : new Vector2(p.x + p.z, p.y));
                if (Vector3.Dot(Vector3.Cross(b - a, cc - a), outward) >= 0f) { tri.Add(n); tri.Add(n + 1); tri.Add(n + 2); tri.Add(n); tri.Add(n + 2); tri.Add(n + 3); }
                else { tri.Add(n); tri.Add(n + 2); tri.Add(n + 1); tri.Add(n); tri.Add(n + 3); tri.Add(n + 2); }
            }
            // A bar that follows a path: rectangular in section, offset sideways from the centre line, between two heights.
            void Bar(List<Vector3> centre, List<Vector3> side, float lateral, float half, System.Func<int, float> top, System.Func<int, float> bottom)
            {
                Vector3 Corner(int i, float sideSign, bool up) { Vector3 p = centre[i] + side[i] * (lateral + sideSign * half); p.y = up ? top(i) : bottom(i); return p; }
                for (int i = 0; i + 1 < centre.Count; i++)
                {
                    int j = i + 1;
                    Quad(Corner(i, 1, true), Corner(j, 1, true), Corner(j, -1, true), Corner(i, -1, true), Vector3.up);
                    Quad(Corner(i, 1, false), Corner(j, 1, false), Corner(j, -1, false), Corner(i, -1, false), Vector3.down);
                    Quad(Corner(i, 1, true), Corner(j, 1, true), Corner(j, 1, false), Corner(i, 1, false), side[i]);
                    Quad(Corner(i, -1, true), Corner(j, -1, true), Corner(j, -1, false), Corner(i, -1, false), -side[i]);
                }
                int e = centre.Count - 1; Vector3 along = (centre[e] - centre[0]).normalized;
                Quad(Corner(0, 1, true), Corner(0, -1, true), Corner(0, -1, false), Corner(0, 1, false), -along);
                Quad(Corner(e, 1, true), Corner(e, -1, true), Corner(e, -1, false), Corner(e, 1, false), along);
            }
            Vector3 At(int i) => new Vector3(r.P[i].x, r.H[i], r.P[i].y);
            Vector3 Side(int i) { Vector2 d = (r.P[Mathf.Min(r.Count - 1, i + 1)] - r.P[Mathf.Max(0, i - 1)]).normalized; return new Vector3(-d.y, 0f, d.x); }
            Vector3 Along(int i) { Vector2 d = (r.P[Mathf.Min(r.Count - 1, i + 1)] - r.P[Mathf.Max(0, i - 1)]).normalized; return new Vector3(d.x, 0f, d.y); }

            var path = new List<Vector3>(); var sides = new List<Vector3>();
            for (int i = c.Start; i <= c.End; i++) { path.Add(At(i)); sides.Add(Side(i)); }
            Bar(path, sides, 0f, halfRoad + DeckOverhang, i => path[i].y - 0.02f, i => path[i].y - SlabThickness);
            foreach (float sign in new[] { 1f, -1f })
                Bar(path, sides, sign * (halfRoad + DeckOverhang - ParapetThickness * 0.5f), ParapetThickness * 0.5f, i => path[i].y + parapet, i => path[i].y - SlabThickness);

            foreach (int end in new[] { c.Start, c.End })        // abutments: blocks under each end of the deck, set back into the bank
            {
                Vector3 p = At(end), outwards = Along(end) * (end == c.Start ? -1f : 1f);
                var two = new List<Vector3> { p, p + outwards * AbutmentLength }; var twoSides = new List<Vector3> { Side(end), Side(end) };
                Bar(two, twoSides, 0f, halfRoad + DeckOverhang + 0.15f, _ => p.y - SlabThickness, _ => p.y - AbutmentDepth);
            }
            if (c.River)                                       // piers: one every PierSpacing metres, from the slab down into the river bed
            {
                float since = 0f;
                for (int i = c.Start + 1; i < c.End; i++)
                {
                    since += Vector2.Distance(r.P[i], r.P[i - 1]); if (since < PierSpacing || i >= c.End - 2) continue; since = 0f;
                    Vector3 p = At(i), along = Along(i); float bed = hf.Sample(r.P[i]) - 0.6f;
                    var two = new List<Vector3> { p - along * (PierThickness * 0.5f), p + along * (PierThickness * 0.5f) }; var twoSides = new List<Vector3> { Side(i), Side(i) };
                    Bar(two, twoSides, 0f, halfRoad * 0.8f, _ => p.y - SlabThickness, _ => bed);
                }
            }
            var m = new Mesh { indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
            m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds(); return m;
        }

        /// <summary>Orders samples from the high end to the low end and clamps the level so water never rises downstream.</summary>
        public static void MakeFlowDownhill(Run r)
        {
            if (r.Count < 2) return;
            int k = Mathf.Max(1, r.Count / 10); float head = 0, tail = 0;
            for (int i = 0; i < k; i++) { head += r.H[i]; tail += r.H[r.Count - 1 - i]; }
            if (tail > head) { r.P.Reverse(); r.H.Reverse(); r.Inside.Reverse(); r.IsNode.Reverse(); }
            Smooth(r, 4, 1);
            for (int i = 1; i < r.Count; i++) if (r.H[i] > r.H[i - 1]) r.H[i] = r.H[i - 1];
        }

        public static IEnumerable<(int start, int end)> InsideSpans(Run r)
        {
            int s = -1;
            for (int i = 0; i <= r.Count; i++)
            {
                bool inside = i < r.Count && r.Inside[i];
                if (inside && s < 0) s = i;
                if (!inside && s >= 0) { if (i - s >= 3) yield return (s, i - 1); s = -1; }
            }
        }

        /// <summary>A flat-topped strip along the run between two sample indices. UVs are in metres.</summary>
        /// <summary>
        /// A painted line along a road: <paramref name="offset"/> metres left of the centre line (negative is right), in dashes of
        /// <paramref name="dash"/> metres with <paramref name="gap"/> between (gap 0 for a continuous line). Dashes whose middle
        /// satisfies <paramref name="skip"/> are left out (inside junctions). Null if nothing was drawn.
        /// </summary>
        public static Mesh Stripe(Run r, int start, int end, float offset, float width, float dash, float gap, float lift, System.Func<Vector2, bool> skip, System.Func<Vector2, bool> mine = null)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>(); float period = dash + gap, travelled = r.Gone, half = r.Way.width * 0.5f;
            // Across the road exactly as the tarmac strip is built (Ribbon): square to the road at each sample, straight between samples.
            Vector2 Left(int i) { Vector2 dir = (r.P[Mathf.Min(end, i + 1)] - r.P[Mathf.Max(start, i - 1)]).normalized; return new Vector2(-dir.y, dir.x); }
            Vector2 Flat(int s, float t, float side) => Vector2.Lerp(r.P[s] + Left(s) * (offset + side), r.P[s + 1] + Left(s + 1) * (offset + side), t);
            static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
            // The strip between two samples is two flat triangles, folded along the diagonal from this sample's right edge to the next
            // sample's left edge. On a bend the fold is not where a straight blend of the two heights would put it (by up to 6 cm on a
            // steep hairpin), so the paint takes its height from the triangle it lies on.
            Vector3 On(int s, Vector2 p)
            {
                Vector2 l0 = r.P[s] + Left(s) * half, r0 = r.P[s] - Left(s) * half, l1 = r.P[s + 1] + Left(s + 1) * half, r1 = r.P[s + 1] - Left(s + 1) * half;
                bool first = Cross(l1 - r0, p - r0) * Cross(l1 - r0, l0 - r0) >= 0f;                     // on the same side of the fold as this sample's left edge
                Vector2 a = first ? l0 : r1, b = r0, c = l1; float area = Cross(b - a, c - a), w;         // a is the corner off the fold; b is at this sample's height, c at the next one's
                if (Mathf.Abs(area) < 1e-6f) w = 0.5f;
                else { float wb = Cross(c - p, a - p) / area, wc = Cross(a - p, b - p) / area, wa = 1f - wb - wc; w = first ? wc : wc + wa; }
                return new Vector3(p.x, Mathf.LerpUnclamped(r.H[s], r.H[s + 1], Mathf.Clamp01(w)) + lift, p.y);
            }
            // Where along the segment the line at this lateral offset crosses the fold (-1 if it does not).
            float Fold(int s, float side)
            {
                Vector2 r0 = r.P[s] - Left(s) * half, l1 = r.P[s + 1] + Left(s + 1) * half; float f0 = Cross(l1 - r0, Flat(s, 0f, side) - r0), f1 = Cross(l1 - r0, Flat(s, 1f, side) - r0);
                return f0 * f1 < 0f ? f0 / (f0 - f1) : -1f;
            }
            for (int s = start; s < end; s++)
            {
                float length = Vector2.Distance(r.P[s], r.P[s + 1]); if (length < 1e-4f) continue;
                if (mine != null && !mine(r.P[s])) { travelled += length; continue; }        // painted by the next tile
                float fold = Fold(s, 0f);
                // The part of this segment that is paint: from where the current dash starts to where it ends, clipped to the segment.
                float from = 0f;
                while (from < length - 1e-4f)
                {
                    float inPeriod = (travelled + from) % period;
                    if (inPeriod >= dash) { from += period - inPeriod; continue; }                    // in a gap: jump to the next dash
                    float to = Mathf.Min(length, from + (dash - inPeriod));
                    Vector2 middle = Vector2.Lerp(r.P[s], r.P[s + 1], (from + to) * 0.5f / length);
                    if (skip == null || !skip(middle))
                    {
                        float t0 = from / length, t1 = to / length;
                        // One piece, or two that meet on the fold.
                        for (int piece = 0; piece < 2; piece++)
                        {
                            bool split = fold > t0 + 0.02f && fold < t1 - 0.02f; if (piece == 1 && !split) break;
                            float a = piece == 0 ? t0 : fold, b = piece == 0 && split ? fold : t1; int at = v.Count;
                            v.Add(On(s, Flat(s, a, width * 0.5f))); v.Add(On(s, Flat(s, a, -width * 0.5f))); v.Add(On(s, Flat(s, b, width * 0.5f))); v.Add(On(s, Flat(s, b, -width * 0.5f)));
                            uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(0, 1)); uv.Add(new Vector2(1, 1));
                            tri.Add(at); tri.Add(at + 2); tri.Add(at + 1); tri.Add(at + 1); tri.Add(at + 2); tri.Add(at + 3);
                        }
                    }
                    from = to + (gap <= 0f ? 0f : 1e-3f);
                }
                travelled += length;
            }
            if (v.Count == 0) return null;
            var m = new Mesh { indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
            m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }

        /// <param name="spanStart">The strip this is a piece of (when a tile's edge cuts it) runs from here to <paramref name="spanEnd"/>: its cut ends then match the neighbour's exactly.</param>
        public static Mesh Ribbon(Run r, int start, int end, float width, float lift, int spanStart = -1, int spanEnd = -1)
        {
            if (spanStart < 0) spanStart = start; if (spanEnd < 0) spanEnd = end; int n = end - start + 1; var v = new Vector3[n * 2]; var uv = new Vector2[n * 2]; var tri = new int[(n - 1) * 6]; float dist = r.Gone; for (int i = 1; i <= start; i++) dist += Vector2.Distance(r.P[i], r.P[i - 1]);
            for (int i = 0; i < n; i++)
            {
                int s = start + i; Vector2 dir = (r.P[Mathf.Min(spanEnd, s + 1)] - r.P[Mathf.Max(spanStart, s - 1)]).normalized; var side = new Vector2(-dir.y, dir.x) * (width * 0.5f);
                Vector2 l = r.P[s] + side, rr = r.P[s] - side; float y = r.H[s] + lift;
                v[i * 2] = new Vector3(l.x, y, l.y); v[i * 2 + 1] = new Vector3(rr.x, y, rr.y);
                if (i > 0) dist += Vector2.Distance(r.P[s], r.P[s - 1]);
                uv[i * 2] = new Vector2(0, dist); uv[i * 2 + 1] = new Vector2(width, dist);
                if (i < n - 1) { int t = i * 6, a = i * 2; tri[t] = a; tri[t + 1] = a + 2; tri[t + 2] = a + 1; tri[t + 3] = a + 1; tri[t + 4] = a + 2; tri[t + 5] = a + 3; }
            }
            var m = new Mesh { indexFormat = n * 2 > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16, vertices = v, uv = uv, triangles = tri };
            m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds(); return m;
        }

        /// <summary>The stretches of a road that get their own strip of tarmac: on the map, and not taken up by a junction's surface.</summary>
        public static IEnumerable<(int start, int end)> Spans(Run r, bool[] taken)
        {
            int s = -1;
            for (int i = 0; i <= r.Count; i++)
            {
                bool mine = i < r.Count && r.Inside[i] && !taken[i];
                if (mine && s < 0) s = i;
                if (!mine && s >= 0) { if (i - 1 - s >= 1) yield return (s, i - 1); s = -1; }
            }
        }

        /// <summary>The height of the nearest of a junction's own roads at a point: along each road through one of its nodes, <paramref name="along"/> samples either way.</summary>
        static float HeightOnRoads(List<Run> runs, List<(int run, int idx)> nodes, Vector2 p, float otherwise, int along = 8)
        {
            float best = float.MaxValue, h = otherwise; if (nodes == null) return h;
            foreach (var (run, idx) in nodes)
            {
                Run r = runs[run];
                for (int s = Mathf.Max(0, idx - along); s < Mathf.Min(r.Count - 1, idx + along); s++)
                {
                    Vector2 a = r.P[s], ab = r.P[s + 1] - a; float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude), d = (a + ab * t - p).sqrMagnitude;
                    if (d < best) { best = d; h = Mathf.Lerp(r.H[s], r.H[s + 1], t); }
                }
            }
            return h;
        }

        /// <summary>The direction of each rim point of a fan (centre first, then the rim in order round it), as an angle from the first rim point, 0 to 2 pi.</summary>
        public static float[] FanAngles(Vector3[] fan)
        {
            var angles = new float[fan.Length - 1]; float first = Mathf.Atan2(fan[1].z - fan[0].z, fan[1].x - fan[0].x);
            for (int i = 1; i < fan.Length; i++) angles[i - 1] = Mathf.Repeat(Mathf.Atan2(fan[i].z - fan[0].z, fan[i].x - fan[0].x) - first, 2f * Mathf.PI);
            return angles;
        }

        /// <summary>
        /// The height of a fan-shaped surface (a junction) at a point on the map. Outside the rim, up to <paramref name="beyond"/>
        /// metres, the sector's plane is carried on; further out there is no answer.
        /// </summary>
        public static bool HeightOnFan(Vector3[] fan, float[] angles, Vector2 p, float beyond, out float height)
        {
            height = fan[0].y; Vector2 c = new Vector2(fan[0].x, fan[0].z), d = p - c; int n = angles.Length; if (d.sqrMagnitude < 1e-6f) return true;
            float angle = Mathf.Repeat(Mathf.Atan2(d.y, d.x) - Mathf.Atan2(fan[1].z - fan[0].z, fan[1].x - fan[0].x), 2f * Mathf.PI);
            int lo = 0, hi = n - 1; while (lo < hi) { int mid = (lo + hi + 1) / 2; if (angles[mid] <= angle) lo = mid; else hi = mid - 1; }        // the last rim point at or before this direction
            for (int tries = 0; tries < 3; tries++)                         // rim points that share a direction make a sector of no width: try the next
            {
                Vector3 a = fan[1 + (lo + tries) % n], b = fan[1 + (lo + tries + 1) % n]; Vector2 ea = new Vector2(a.x, a.z) - c, eb = new Vector2(b.x, b.z) - c; float det = ea.x * eb.y - ea.y * eb.x;
                if (Mathf.Abs(det) < 1e-6f) continue;
                float s = (d.x * eb.y - d.y * eb.x) / det, t = (ea.x * d.y - ea.y * d.x) / det; if (s < -0.02f || t < -0.02f) continue;
                float sum = s + t; if (sum > 1f && d.magnitude * (1f - 1f / sum) > beyond) return false;
                height = fan[0].y + s * (a.y - fan[0].y) + t * (b.y - fan[0].y); return true;
            }
            return false;
        }

        sealed class Arm { public int Junction, Run, Node, Step, Most, Cut, FarJunction = -1; public bool Shared, Inner; public float Half; }

        static float DistanceToPath(Vector2 p, Run r, int from, int step, int count)
        {
            float best = (r.P[from] - p).sqrMagnitude;
            for (int k = 0; k < count; k++)
            {
                Vector2 a = r.P[from + step * k], ab = r.P[from + step * (k + 1)] - a; float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, (a + ab * t - p).sqrMagnitude);
            }
            return Mathf.Sqrt(best);
        }

        /// <summary>
        /// Builds every junction as one surface. Each road arriving at a junction is cut back to where its strip no longer overlaps
        /// its neighbours' strips, and the junction is the shape those road ends enclose, fanned from its centre: looking out from
        /// the centre in every direction, the surface reaches the far side of the furthest piece of road that way. Its rim meets
        /// each strip's end exactly, so there is nothing to overlap and nothing to step. Junctions a few metres apart on one road
        /// (a staggered crossroads) are built as one. <paramref name="taken"/> marks the samples of each road that now lie inside a
        /// junction and get no strip of their own (see <see cref="Spans"/>). A junction that cannot be built this way (on a bridge
        /// or culvert, or at the map's edge) gets no patch and keeps its round one.
        /// </summary>
        public static List<JunctionPatch> BuildJunctions(List<Run> runs, List<Junction> junctions, bool[][] overWater, float lift, out bool[][] taken)
        {
            const int Longest = 18;          // samples (36 m): beyond this, roads that still overlap are running side by side, which ConformOverlaps looks after
            const int Close = 8;             // samples (16 m): junctions nearer than this along a road are one junction
            taken = new bool[runs.Count][]; for (int r = 0; r < runs.Count; r++) taken[r] = new bool[runs[r].Count];
            var owner = new Dictionary<(int, int), int>(); var usable = new bool[junctions.Count];
            for (int j = 0; j < junctions.Count; j++)
            {
                if (junctions[j].Nodes == null) continue; usable[j] = true;
                foreach (var (run, idx) in junctions[j].Nodes) { owner[(run, idx)] = j; if (overWater[run][idx]) usable[j] = false; }
            }
            var arms = new List<Arm>();
            for (int j = 0; j < junctions.Count; j++)
            {
                if (!usable[j]) continue;
                foreach (var (run, idx) in junctions[j].Nodes)
                    foreach (int step in new[] { 1, -1 })
                    {
                        Run r = runs[run]; var arm = new Arm { Junction = j, Run = run, Node = idx, Step = step, Half = r.Way.width * 0.5f };
                        // How far this arm may be cut back: not off the map, not onto a bridge, and not past the next junction.
                        while (arm.Most < Longest)
                        {
                            int n = idx + step * (arm.Most + 1); if (n < 0 || n >= r.Count || !r.Inside[n] || overWater[run][n] || (n + step >= 0 && n + step < r.Count && overWater[run][n + step])) break;
                            arm.Most++; if (r.IsNode[n]) { if (owner.TryGetValue((run, n), out int far) && usable[far]) arm.FarJunction = far; break; }
                        }
                        if (arm.Most > 0) arms.Add(arm);
                    }
            }
            // Junctions close together along a road become one.
            var group = new int[junctions.Count]; for (int j = 0; j < group.Length; j++) group[j] = j;
            int Find(int x) { while (group[x] != x) x = group[x] = group[group[x]]; return x; }
            foreach (Arm a in arms) if (a.FarJunction >= 0 && a.FarJunction != a.Junction && a.Most <= Close) group[Find(a.Junction)] = Find(a.FarJunction);
            foreach (Arm a in arms) a.Inner = a.FarJunction >= 0 && a.Most <= Close && Find(a.FarJunction) == Find(a.Junction);
            var members = new Dictionary<int, List<Arm>>();
            foreach (Arm a in arms) { int g = Find(a.Junction); if (!members.TryGetValue(g, out var list)) members[g] = list = new List<Arm>(); list.Add(a); }

            // Cut each outward arm at the first sample that is clear of every other road of its junction.
            foreach (Arm a in arms)
            {
                if (a.Inner) { a.Cut = a.Most; continue; }
                Run r = runs[a.Run]; a.Cut = a.Most;
                for (int k = 1; k <= a.Most; k++)
                {
                    Vector2 p = r.P[a.Node + a.Step * k]; bool clear = true;
                    foreach (Arm b in members[Find(a.Junction)])
                    {
                        if (b == a || (b.Run == a.Run && !b.Inner) || (b.Run == a.Run && b.Node == a.Node)) continue;          // the same road carrying on through is not a neighbour
                        if (DistanceToPath(p, runs[b.Run], b.Node, b.Step, b.Most) < a.Half + b.Half + 0.4f) { clear = false; break; }
                    }
                    if (clear) { a.Cut = k; break; }
                }
            }
            // Two separate junctions on one road whose cuts would cross meet halfway and share that end.
            foreach (Arm a in arms)
            {
                if (a.Step != 1 || a.Inner || a.FarJunction < 0) continue; int far = a.Node + a.Most;
                Arm b = arms.Find(x => x.Run == a.Run && x.Node == far && x.Step == -1 && !x.Inner); if (b == null) continue;
                if (a.Node + a.Cut >= far - b.Cut) { int middle = (a.Node + far) / 2; a.Cut = middle - a.Node; b.Cut = far - middle; a.Shared = b.Shared = true; }
            }

            var patches = new List<JunctionPatch>(); int unusable = 0; foreach (bool u in usable) if (!u) unusable++;
            foreach (var entry in members)
            {
                List<Arm> mine = entry.Value; int outward = 0; foreach (Arm a in mine) if (!a.Inner) outward++;
                if (outward < 2) continue;
                var patch = new JunctionPatch { Junction = entry.Key }; Vector2 centre = Vector2.zero; float height = 0f; int nodes = 0; var own = new List<(int run, int idx)>();
                // A hub at each node: a disc as wide as the widest road through that node, which rounds the outside of a bend where no
                // road goes. One per node, not one round the middle: the middle of two junctions joined together is on the link between
                // them, and a disc there as wide as the main road is a blob of tarmac in a lane.
                var hubs = new List<(Vector2 p, float radius)>();
                for (int j = 0; j < junctions.Count; j++)
                {
                    if (!usable[j] || Find(j) != entry.Key) continue; patch.Members.Add(j); float widest = 0f;
                    foreach (var (run, idx) in junctions[j].Nodes) { centre += runs[run].P[idx]; height += runs[run].H[idx]; nodes++; own.Add((run, idx)); widest = Mathf.Max(widest, runs[run].Way.width * 0.5f); if (!patch.Roads.Contains(run)) patch.Roads.Add(run); }
                    hubs.Add((junctions[j].P, widest));
                }
                centre /= nodes; height = HeightOnRoads(runs, own, centre, height / nodes); patch.Centre = centre;
                // Each road as a chain of four-sided pieces, sharing edges, from its node out to its cut (or on to the next node of the
                // same junction); the last edge of an outward arm is exactly the cross-section the road's own strip begins with.
                var pieces = new List<(Vector2 a0, Vector2 a1, Vector2 b1, Vector2 b0, Vector2 from, Vector2 to, float hFrom, float hTo, bool last)>();
                var ends = new List<(Vector2 p, float h)>();
                foreach (Arm arm in mine)
                {
                    Run r = runs[arm.Run];
                    if (arm.Inner && arm.Step == -1 && mine.Exists(x => x.Inner && x.Run == arm.Run && x.Step == 1 && x.Node + x.Most == arm.Node)) continue;       // a link between two nodes, already laid from its other end
                    Vector2 Side(int k)
                    {
                        int s = arm.Node + arm.Step * k; Vector2 dir;
                        if (k == arm.Cut && !arm.Inner) dir = arm.Shared ? r.P[Mathf.Min(r.Count - 1, s + 1)] - r.P[Mathf.Max(0, s - 1)] : arm.Step == 1 ? (s + 1 < r.Count ? r.P[s + 1] - r.P[s] : r.P[s] - r.P[s - 1]) : (s > 0 ? r.P[s] - r.P[s - 1] : r.P[s + 1] - r.P[s]);
                        else if (k == 0 || k == arm.Cut) dir = (r.P[s + arm.Step * (k == 0 ? 1 : 0)] - r.P[s - arm.Step * (k == 0 ? 0 : 1)]) * arm.Step;
                        else dir = (r.P[s + arm.Step] - r.P[s - arm.Step]) * arm.Step;
                        dir.Normalize(); return new Vector2(-dir.y, dir.x) * arm.Half;          // to the left of increasing sample number, as Ribbon has it
                    }
                    for (int k = 0; k < arm.Cut; k++)
                    {
                        int s0 = arm.Node + arm.Step * k, s1 = s0 + arm.Step; Vector2 side0 = Side(k), side1 = Side(k + 1);
                        pieces.Add((r.P[s0] + side0, r.P[s0] - side0, r.P[s1] - side1, r.P[s1] + side1, r.P[s0], r.P[s1], r.H[s0], r.H[s1], !arm.Inner && k == arm.Cut - 1));
                    }
                    if (arm.Inner) continue;
                    int c = arm.Node + arm.Step * arm.Cut; Vector2 end = Side(arm.Cut); ends.Add((r.P[c] + end, r.H[c])); ends.Add((r.P[c] - end, r.H[c]));
                }
                // The rim: looking out from the centre in every direction, the far side of the furthest piece of road or hub that way.
                var rim = new List<(float angle, Vector2 p, float h, bool end)>(); const int Rays = 144;
                foreach (var e in ends) rim.Add((Mathf.Atan2(e.p.y - centre.y, e.p.x - centre.x), e.p, e.h, true));
                for (int i = 0; i < Rays; i++)
                {
                    float angle = -Mathf.PI + (i + 0.5f) * 2f * Mathf.PI / Rays; Vector2 u = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)); float far = 0.3f, h = height; bool atEnd = false, onRoad = false;
                    foreach (var hub in hubs)
                    {
                        Vector2 to = hub.p - centre; float along = Vector2.Dot(u, to), inside = along * along - to.sqrMagnitude + hub.radius * hub.radius; if (inside < 0f) continue;
                        far = Mathf.Max(far, along + Mathf.Sqrt(inside));
                    }
                    foreach (var q in pieces)
                    {
                        // Clip the ray against the piece's four edges (a convex shape, corners in order).
                        float t0 = 0f, t1 = float.MaxValue; bool miss = false; Vector2[] corner = { q.a0, q.a1, q.b1, q.b0 }; float turn = 0f; int exitEdge = -1;
                        for (int e = 0; e < 4; e++) { Vector2 x = corner[(e + 1) % 4] - corner[e], y = corner[(e + 2) % 4] - corner[(e + 1) % 4]; turn += x.x * y.y - x.y * y.x; }
                        for (int e = 0; e < 4 && !miss; e++)
                        {
                            Vector2 edge = corner[(e + 1) % 4] - corner[e], normal = turn > 0f ? new Vector2(edge.y, -edge.x) : new Vector2(-edge.y, edge.x);       // pointing out of the piece
                            float along = Vector2.Dot(u, normal), off = Vector2.Dot(corner[e] - centre, normal);
                            if (Mathf.Abs(along) < 1e-7f) { if (off < -1e-4f) miss = true; continue; }
                            float t = off / along; if (along > 0f) { if (t < t1) { t1 = t; exitEdge = e; } } else if (t > t0) t0 = t;
                        }
                        if (miss || t1 <= t0 + 1e-4f || t1 <= far) continue;
                        Vector2 p = centre + u * t1, ab = q.to - q.from; float w = Mathf.Clamp01(Vector2.Dot(p - q.from, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
                        far = t1; onRoad = true; h = Mathf.Lerp(q.hFrom, q.hTo, w); atEnd = q.last && exitEdge == 2; if (atEnd) h = q.hTo;        // edge 2 is the far cross-section
                    }
                    if (!onRoad) h = HeightOnRoads(runs, own, centre + u * far, height);          // a hub's edge lies on the roads it reaches over, not level with the middle
                    rim.Add((angle, centre + u * far, h, atEnd));
                }
                rim.Sort((x, y) => x.angle.CompareTo(y.angle));
                var v = new Vector3[rim.Count + 1]; var uv = new Vector2[rim.Count + 1]; var tri = new int[rim.Count * 3];
                v[0] = new Vector3(centre.x, height + lift, centre.y); uv[0] = centre;
                for (int i = 0; i < rim.Count; i++)
                {
                    v[i + 1] = new Vector3(rim[i].p.x, rim[i].h + lift, rim[i].p.y); uv[i + 1] = rim[i].p; patch.Reach = Mathf.Max(patch.Reach, (rim[i].p - centre).magnitude);
                    tri[i * 3] = 0; tri[i * 3 + 1] = 1 + (i + 1) % rim.Count; tri[i * 3 + 2] = 1 + i;
                }
                patch.Surface = new Mesh { vertices = v, uv = uv, triangles = tri }; patch.Surface.RecalculateNormals(); patch.Surface.RecalculateTangents(); patch.Surface.RecalculateBounds();
                // A curtain under the rim wherever it is not the end of a road, so that no daylight shows where the ground falls away.
                var sv = new List<Vector3>(); var st = new List<int>(); var suv = new List<Vector2>();
                for (int i = 0; i < rim.Count; i++)
                {
                    int next = (i + 1) % rim.Count; if (rim[i].end && rim[next].end) continue;
                    Vector3 a = v[i + 1], b = v[next + 1], drop = Vector3.down * 2.5f; int at = sv.Count; sv.AddRange(new[] { a, b, a + drop, b + drop });
                    suv.AddRange(new[] { new Vector2(a.x + a.z, a.y), new Vector2(b.x + b.z, b.y), new Vector2(a.x + a.z, a.y - 2.5f), new Vector2(b.x + b.z, b.y - 2.5f) });      // metres along and down
                    st.AddRange(new[] { at, at + 2, at + 1, at + 1, at + 2, at + 3, at, at + 1, at + 2, at + 1, at + 3, at + 2 });          // seen from either side
                }
                if (sv.Count > 0) { patch.Skirt = new Mesh(); patch.Skirt.SetVertices(sv); patch.Skirt.SetUVs(0, suv); patch.Skirt.SetTriangles(st, 0); patch.Skirt.RecalculateNormals(); patch.Skirt.RecalculateBounds(); }
                // Points all over the surface for shaping the ground under it: along each spoke, no closer together than they need to be.
                patch.Ground.Add((centre, height)); float between = 2f * Mathf.PI / rim.Count;
                for (int i = 0; i < rim.Count; i++)
                {
                    float length = (rim[i].p - centre).magnitude; int steps = Mathf.Max(1, Mathf.CeilToInt(length / 2.2f));
                    for (int s = 1; s <= steps; s++)
                    {
                        float w = s / (float)steps, radius = length * w; int every = Mathf.Max(1, Mathf.FloorToInt(1.8f / Mathf.Max(0.05f, between * radius)));
                        if (i % every == 0 || s == steps) patch.Ground.Add((Vector2.Lerp(centre, rim[i].p, w), Mathf.Lerp(height, rim[i].h, w)));
                    }
                }
                patches.Add(patch);
                // The samples inside the junction have no strip of their own: along each arm up to its cut, the whole of a link between
                // two of its nodes, and each node unless a strip has to begin there (the road goes on that side but could not be cut back).
                foreach (Arm a in mine) for (int k = 1; k < (a.Inner ? a.Most : a.Cut); k++) taken[a.Run][a.Node + a.Step * k] = true;
                foreach (int j in patch.Members)
                    foreach (var (run, idx) in junctions[j].Nodes)
                    {
                        bool every = true;
                        foreach (int step in new[] { 1, -1 })
                        {
                            int n = idx + step; bool goesOn = n >= 0 && n < runs[run].Count && runs[run].Inside[n];
                            if (goesOn && !mine.Exists(x => x.Run == run && x.Node == idx && x.Step == step)) every = false;
                        }
                        if (every) taken[run][idx] = true;
                    }
            }
            Debug.Log($"IDUKKI_JUNCTION_BUILD {patches.Count} surfaces for {junctions.Count - unusable} junctions; {unusable} on a bridge or culvert keep a round patch");
            return patches;
        }

        /// <summary>
        /// The round patch of tarmac at a junction that could not be built as one surface (one beside a bridge or culvert). Roads on a
        /// hill meet on a slope, and a road climbing to a deck is not on the same plane as the road it leaves, so the patch is not
        /// flat: its middle is at the junction's height and each point of its rim takes the height of the nearest of the junction's
        /// own roads there. That lays it flush on every one of them. Only the junction's own roads count: the other leg of a hairpin
        /// passes within reach on the map, metres higher.
        /// </summary>
        public static Mesh Disc(Junction j, List<Run> runs, float lift, int segments = 24)
        {
            const int Along = 8;            // samples (16 m) of each road either side of the junction: further than the patch reaches
            float radius = j.Width * 0.60f, centre = 0f; int count = 0;
            if (j.Nodes != null) foreach (var (run, idx) in j.Nodes) { centre += runs[run].H[idx]; count++; }
            centre = count > 0 ? centre / count : j.H;
            float HeightAt(Vector2 p) => HeightOnRoads(runs, j.Nodes, p, centre, Along);
            var v = new Vector3[segments + 1]; var uv = new Vector2[segments + 1]; var tri = new int[segments * 3];
            v[0] = new Vector3(j.P.x, centre + lift, j.P.y); uv[0] = j.P;
            for (int i = 0; i < segments; i++)
            {
                float angle = i * Mathf.PI * 2 / segments; var p = j.P + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                v[i + 1] = new Vector3(p.x, HeightAt(p) + lift, p.y); uv[i + 1] = p;
                tri[i * 3] = 0; tri[i * 3 + 1] = 1 + (i + 1) % segments; tri[i * 3 + 2] = 1 + i;
            }
            var m = new Mesh { vertices = v, uv = uv, triangles = tri }; m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds(); return m;
        }
    }
}
