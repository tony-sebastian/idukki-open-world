using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    /// <summary>A road or waterway resampled at a fixed step, with a height per sample.</summary>
    public sealed class Run
    {
        public Way Way; public List<Vector2> P = new(); public List<float> H = new(); public List<bool> Inside = new(), IsNode = new();
        public int Count => P.Count;
    }

    public struct Junction { public Vector2 P; public float H, Width; }

    /// <summary>A stretch of road that passes over a river or stream: samples Start..End of road Run, bank to bank.</summary>
    public sealed class Crossing { public int Run, Start, End; public float WaterLevel; public bool River; }

    public static class RoadNetwork
    {
        public const float Step = 2f;

        public static Run Resample(Way way, HeightField hf, float margin = 3f)
        {
            var r = new Run { Way = way }; float[] pts = way.pts;
            void Add(Vector2 p, bool node)
            {
                r.P.Add(p); r.H.Add(hf.Sample(p)); r.IsNode.Add(node);
                r.Inside.Add(p.x > margin && p.y > margin && p.x < hf.SizeX - margin && p.y < hf.SizeZ - margin);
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
                var first = list[0]; if (runs[first.run].Inside[first.idx]) junctions.Add(new Junction { P = runs[first.run].P[first.idx], H = avg, Width = width });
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

        /// <summary>
        /// Finds where roads pass over water. A road sample is over water when it lies within the channel (bed plus banks) of the nearest
        /// waterway; neighbouring samples form one crossing. Long stretches are a road running beside a stream, not a crossing, and are left out.
        /// </summary>
        public static List<Crossing> FindCrossings(List<Run> roads, List<Run> waters, System.Func<Run, float> channelHalfWidth)
        {
            const int MaxStreamSamples = 16, MaxRiverSamples = 34, Gap = 3; var found = new List<Crossing>();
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
                    foreach (Run w in waters)
                    {
                        float half = channelHalfWidth(w), half2 = half * half;
                        for (int k = 0; k < w.Count; k++)
                        {
                            float d2 = (w.P[k] - r.P[i]).sqrMagnitude;
                            if (d2 < half2 && d2 < best) { best = d2; bestLevel = w.H[k]; bestRiver = w.Way.cls == "river"; }
                        }
                    }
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
            for (int j = 0; j < junctions.Count; j++)
            {
                Junction junction = junctions[j]; float top = junction.H;
                foreach (Run r in runs) for (int i = 0; i < r.Count; i++) if ((r.IsNode[i] || i == 0 || i == r.Count - 1) && (r.P[i] - junction.P).sqrMagnitude < 0.09f) top = Mathf.Max(top, r.H[i]);
                junction.H = top; junctions[j] = junction;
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
            float parapet = c.River ? 0.9f : 0.62f, halfRoad = r.Way.width * 0.5f;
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
        public static Mesh Stripe(Run r, int start, int end, float offset, float width, float dash, float gap, float lift, System.Func<Vector2, bool> skip)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>(); float period = dash + gap, travelled = 0f;
            Vector3 At(int s, float t, float side)
            {
                Vector2 a = r.P[s], b = r.P[s + 1], dir = (b - a).normalized, left = new Vector2(-dir.y, dir.x), p = Vector2.Lerp(a, b, t) + left * (offset + side);
                return new Vector3(p.x, Mathf.Lerp(r.H[s], r.H[s + 1], t) + lift, p.y);
            }
            for (int s = start; s < end; s++)
            {
                float length = Vector2.Distance(r.P[s], r.P[s + 1]); if (length < 1e-4f) continue;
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
                        int at = v.Count; float t0 = from / length, t1 = to / length;
                        v.Add(At(s, t0, width * 0.5f)); v.Add(At(s, t0, -width * 0.5f)); v.Add(At(s, t1, width * 0.5f)); v.Add(At(s, t1, -width * 0.5f));
                        uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(0, 1)); uv.Add(new Vector2(1, 1));
                        tri.Add(at); tri.Add(at + 2); tri.Add(at + 1); tri.Add(at + 1); tri.Add(at + 2); tri.Add(at + 3);
                    }
                    from = to + (gap <= 0f ? 0f : 1e-3f);
                }
                travelled += length;
            }
            if (v.Count == 0) return null;
            var m = new Mesh { indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
            m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }

        public static Mesh Ribbon(Run r, int start, int end, float width, float lift)
        {
            int n = end - start + 1; var v = new Vector3[n * 2]; var uv = new Vector2[n * 2]; var tri = new int[(n - 1) * 6]; float dist = 0;
            for (int i = 0; i < n; i++)
            {
                int s = start + i; Vector2 dir = (r.P[Mathf.Min(end, s + 1)] - r.P[Mathf.Max(start, s - 1)]).normalized; var side = new Vector2(-dir.y, dir.x) * (width * 0.5f);
                Vector2 l = r.P[s] + side, rr = r.P[s] - side; float y = r.H[s] + lift;
                v[i * 2] = new Vector3(l.x, y, l.y); v[i * 2 + 1] = new Vector3(rr.x, y, rr.y);
                if (i > 0) dist += Vector2.Distance(r.P[s], r.P[s - 1]);
                uv[i * 2] = new Vector2(0, dist); uv[i * 2 + 1] = new Vector2(width, dist);
                if (i < n - 1) { int t = i * 6, a = i * 2; tri[t] = a; tri[t + 1] = a + 2; tri[t + 2] = a + 1; tri[t + 3] = a + 1; tri[t + 4] = a + 2; tri[t + 5] = a + 3; }
            }
            var m = new Mesh { indexFormat = n * 2 > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16, vertices = v, uv = uv, triangles = tri };
            m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds(); return m;
        }

        /// <summary>A round patch that fills the gap where road strips meet.</summary>
        /// <summary>
        /// The patch of tarmac at a junction. Roads on a hill meet on a slope, so the patch is not level: it is the plane that best fits
        /// the roads arriving at it (their points within reach of the centre), which makes it lie flush with each of them.
        /// </summary>
        public static Mesh Disc(Junction j, List<Run> runs, float lift, int segments = 18)
        {
            float radius = j.Width * 0.60f, reach = radius * 1.7f; double n = 0, sx = 0, sz = 0, sh = 0, sxx = 0, szz = 0, sxz = 0, sxh = 0, szh = 0;
            foreach (Run r in runs)
                for (int i = 0; i < r.Count; i++)
                {
                    Vector2 d = r.P[i] - j.P; if (d.sqrMagnitude > reach * reach) continue;
                    n++; sx += d.x; sz += d.y; sh += r.H[i]; sxx += d.x * d.x; szz += d.y * d.y; sxz += d.x * d.y; sxh += d.x * r.H[i]; szh += d.y * r.H[i];
                }
            // Least squares for h = a + b x + c z, about the centroid of the points.
            float a = j.H, bx = 0f, cz = 0f;
            if (n >= 3)
            {
                double mx = sx / n, mz = sz / n, mh = sh / n, vxx = sxx - n * mx * mx, vzz = szz - n * mz * mz, vxz = sxz - n * mx * mz, vxh = sxh - n * mx * mh, vzh = szh - n * mz * mh, det = vxx * vzz - vxz * vxz;
                if (det > 1e-3 * (vxx + vzz) * (vxx + vzz))       // points spread in two directions; a single straight road gives no cross slope
                {
                    bx = Mathf.Clamp((float)((vxh * vzz - vzh * vxz) / det), -0.2f, 0.2f); cz = Mathf.Clamp((float)((vzh * vxx - vxh * vxz) / det), -0.2f, 0.2f);
                }
                else if (vxx + vzz > 1e-6)                          // one line of points: slope along it only
                {
                    double along = (vxh * vxx + vzh * vzz) / (vxx * vxx + vzz * vzz + 2 * vxz * vxz + 1e-9);
                    Vector2 dir = new Vector2((float)vxx, (float)vzz).sqrMagnitude > 0f ? new Vector2((float)System.Math.Sqrt(vxx), (float)(System.Math.Sign(vxz == 0 ? 1 : vxz) * System.Math.Sqrt(vzz))).normalized : Vector2.right;
                    float slope = Mathf.Clamp((float)((vxh * dir.x + vzh * dir.y) / (vxx * dir.x * dir.x + 2 * vxz * dir.x * dir.y + vzz * dir.y * dir.y + 1e-9)), -0.2f, 0.2f);
                    bx = slope * dir.x; cz = slope * dir.y;
                }
                a = (float)(mh - bx * mx - cz * mz);
            }
            var v = new Vector3[segments + 1]; var uv = new Vector2[segments + 1]; var tri = new int[segments * 3];
            v[0] = new Vector3(j.P.x, a + lift, j.P.y); uv[0] = j.P;
            for (int i = 0; i < segments; i++)
            {
                float angle = i * Mathf.PI * 2 / segments; var o = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius; var p = j.P + o;
                v[i + 1] = new Vector3(p.x, a + bx * o.x + cz * o.y + lift, p.y); uv[i + 1] = p;
                tri[i * 3] = 0; tri[i * 3 + 1] = 1 + (i + 1) % segments; tri[i * 3 + 2] = 1 + i;
            }
            var m = new Mesh { vertices = v, uv = uv, triangles = tri }; m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds(); return m;
        }
    }
}
