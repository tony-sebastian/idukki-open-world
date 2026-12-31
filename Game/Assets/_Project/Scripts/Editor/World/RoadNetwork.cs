using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    /// <summary>A road or waterway resampled at a fixed step, with a height per sample.</summary>
    public sealed class Run
    {
        /// <summary>Metres of the road before this stretch begins, so that its texture runs on from tile to tile.</summary>
        public float Gone { get; set; }
        public Way Way { get; set; }
        public List<Vector2> P { get; set; } = new();
        public List<float> H { get; set; } = new();
        public List<bool> Inside { get; set; } = new();
        public List<bool> IsNode { get; set; } = new();

        /// <summary>Half the width of a waterway's bed at each point (Rivers.Widen); null for a road.</summary>
        public List<float> Bed { get; set; }
        public int Count => P.Count;
    }

    public struct Junction
    {
        public Vector2 P;
        public float H;
        public float Width;
        public List<(int run, int idx)> Nodes;
    }

    /// <summary>The tarmac of one junction as a single surface (<see cref="JunctionBuilder"/>), with the ground it needs under it.</summary>
    public sealed class JunctionPatch
    {
        public int Junction { get; set; }
        public Mesh Surface { get; set; }
        public Mesh Skirt { get; set; }
        public Vector2 Centre { get; set; }
        public float Reach { get; set; } // Reach: how far from the centre the surface extends
        public List<int> Members { get; } = new List<int>(); // the junctions it covers (several, when they are a few metres apart)
        public List<int> Roads { get; } = new List<int>(); // the roads that meet here (indices into the list of runs)
        public SheetField Field { get; set; }
        public bool Tar { get; set; }
        public bool Earth { get; set; } // its height everywhere; whether tar and bare earth are parts of it (sub-meshes, tar first)

        // points of the surface, close enough together to shape the terrain under it
        public List<(Vector2 p, float h)> Ground { get; } = new List<(Vector2, float)>();
    }

    /// <summary>A stretch of road that passes over a river or stream: samples Start..End of road Run, bank to bank.</summary>
    public sealed class Crossing
    {
        public int Run { get; set; }
        public int Start { get; set; }
        public int End { get; set; }
        public float WaterLevel { get; set; }
        public bool River { get; set; }
    }

    public static class RoadNetwork
    {
        public const float Step = 2f;

        public static Run Resample(Way way, HeightField hf, float margin = 3f) =>
            Resample(way, hf.Sample, p => p.x > margin && p.y > margin && p.x < hf.SizeX - margin && p.y < hf.SizeZ - margin);

        /// <summary>A road or river as a point every two metres, at the height of the ground.</summary>
        public static Run Resample(Way way, System.Func<Vector2, float> height, System.Func<Vector2, bool> inside)
        {
            var r = new Run { Way = way };
            float[] pts = way.pts;
            void Add(Vector2 p, bool node)
            {
                r.P.Add(p);
                r.H.Add(height(p));
                r.IsNode.Add(node);
                r.Inside.Add(inside(p));
            }
            for (int i = 0; i + 3 < pts.Length; i += 2)
            {
                var a = new Vector2(pts[i], pts[i + 1]);
                var b = new Vector2(pts[i + 2], pts[i + 3]);
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / Step));
                for (int k = 0; k < n; k++)
                {
                    Add(Vector2.Lerp(a, b, k / (float)n), k == 0);
                }

                if (i + 4 >= pts.Length)
                {
                    Add(b, true);
                }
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
                    float sum = 0;
                    int n = 0;
                    for (int k = Mathf.Max(0, i - window); k <= Mathf.Min(r.Count - 1, i + window); k++)
                    {
                        sum += src[k];
                        n++;
                    }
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
            const int Fade = 40; // samples (80 m) over which an end correction dies away
            foreach (var kv in pinned)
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
            return junctions;
        }

        /// <summary>The steepest a road is built, as rise over run: a main road, the concrete side roads of these hills, a jeep track.</summary>
        public static float SteepestGrade(Way way) =>
            way.cls switch
            {
                "primary" or "secondary" or "tertiary" or "trunk" => 0.20f,
                "track" or "path" => 0.35f,
                _ => 0.30f,
            };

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
            for (int r = 0; r < runs.Count; r++)
            {
                for (int i = 0; i < runs[r].Count; i++)
                {
                    if (runs[r].IsNode[i] || i == 0 || i == runs[r].Count - 1)
                    {
                        if (!shared.TryGetValue(Key(runs[r].P[i]), out var l))
                        {
                            shared[Key(runs[r].P[i])] = l = new List<(int, int)>();
                        }

                        l.Add((r, i));
                    }
                }
            }

            var meets = new List<List<(int run, int idx)>>();
            foreach (var l in shared.Values)
            {
                if (l.Count > 1)
                {
                    meets.Add(l);
                }
            }

            // sign +1: the lowest heights that still reach every neighbour; -1: the highest (the same walk upside down).
            float[][] Envelope(float sign)
            {
                var h = new float[runs.Count][];
                for (int r = 0; r < runs.Count; r++)
                {
                    h[r] = runs[r].H.ToArray();
                    if (sign < 0f)
                    {
                        for (int i = 0; i < h[r].Length; i++)
                        {
                            h[r][i] = -h[r][i];
                        }
                    }
                }
                for (int pass = 0; pass < 400; pass++)
                {
                    bool moved = false;
                    for (int r = 0; r < runs.Count; r++)
                    {
                        float grade = SteepestGrade(runs[r].Way);
                        float[] a = h[r];
                        for (int i = 1; i < a.Length; i++)
                        {
                            float most = a[i - 1] + grade * Vector2.Distance(runs[r].P[i], runs[r].P[i - 1]);
                            if (a[i] > most + 1e-4f)
                            {
                                a[i] = most;
                                moved = true;
                            }
                        }
                        for (int i = a.Length - 2; i >= 0; i--)
                        {
                            float most = a[i + 1] + grade * Vector2.Distance(runs[r].P[i], runs[r].P[i + 1]);
                            if (a[i] > most + 1e-4f)
                            {
                                a[i] = most;
                                moved = true;
                            }
                        }
                    }
                    foreach (var meet in meets)
                    {
                        float low = float.MaxValue;
                        foreach (var (r, i) in meet)
                        {
                            low = Mathf.Min(low, h[r][i]);
                        }

                        foreach (var (r, i) in meet)
                        {
                            if (h[r][i] > low + 1e-4f)
                            {
                                h[r][i] = low;
                                moved = true;
                            }
                        }
                    }
                    if (!moved)
                    {
                        break;
                    }
                }
                return h;
            }
            float[][] below = Envelope(1f);
            float[][] above = Envelope(-1f);
            float largest = 0f;
            int points = 0;
            int far = 0;
            for (int r = 0; r < runs.Count; r++)
            {
                for (int i = 0; i < runs[r].Count; i++)
                {
                    float h = 0.5f * (below[r][i] - above[r][i]);
                    points++;
                    if (Mathf.Abs(h - runs[r].H[i]) > 3f)
                    {
                        far++;
                    }

                    largest = Mathf.Max(largest, Mathf.Abs(h - runs[r].H[i]));
                    runs[r].H[i] = h;
                }
            }

            Debug.Log($"IDUKKI_GRADES {far} of {points} road points moved more than 3 m, the most {largest:0.0} m");
            return largest;
        }

        /// <summary>
        /// Finds where roads pass over water. A road sample is over water when it lies within the channel (bed plus banks) of the nearest
        /// waterway; neighbouring samples form one crossing. Long stretches are a road running beside a stream, not a crossing, and are left out.
        /// </summary>
        public static List<Crossing> FindCrossings(List<Run> roads, List<Run> waters, System.Func<Run, int, float> channelHalfWidth)
        {
            const int MaxStreamSamples = 20;
            const int MaxRiverSamples = 46;
            const int Gap = 3;
            const float Cell = 32f;
            var found = new List<Crossing>();
            // The water in squares of 32 metres (no channel is wider), so that a road asks only the water beside it.
            var near = new Dictionary<(int, int), List<(Vector2 p, float h, float half2, bool river)>>();
            foreach (Run w in waters)
            {
                for (int k = 0; k < w.Count; k++)
                {
                    float half = channelHalfWidth(w, k);
                    var key = (Mathf.FloorToInt(w.P[k].x / Cell), Mathf.FloorToInt(w.P[k].y / Cell));
                    if (!near.TryGetValue(key, out var l))
                    {
                        near[key] = l = new List<(Vector2, float, float, bool)>();
                    }

                    l.Add((w.P[k], w.H[k], half * half, w.Way.cls == "river"));
                }
            }
            for (int ri = 0; ri < roads.Count; ri++)
            {
                Run r = roads[ri];
                int start = -1;
                int last = -1;
                float level = float.MinValue;
                bool river = false;
                void Close()
                {
                    if (start >= 0)
                    {
                        int a = Mathf.Max(0, start - 1);
                        int b = Mathf.Min(r.Count - 1, last + 1);
                        if (b - a >= 1 && b - a <= (river ? MaxRiverSamples : MaxStreamSamples))
                        {
                            found.Add(
                                new Crossing
                                {
                                    Run = ri,
                                    Start = a,
                                    End = b,
                                    WaterLevel = level,
                                    River = river,
                                }
                            );
                        }
                    }
                    if (start >= 0 && river && last - start + 2 > MaxRiverSamples)
                    {
                        Debug.Log(
                            $"IDUKKI_WET_ROAD {r.Way.id} {r.Way.name} lies in a river for {last - start + 1} samples near {r.P[start]}"
                        );
                    }

                    start = -1;
                    level = float.MinValue;
                    river = false;
                }
                for (int i = 0; i < r.Count; i++)
                {
                    if (!r.Inside[i])
                    {
                        continue;
                    }

                    float best = float.MaxValue;
                    float bestLevel = 0f;
                    bool bestRiver = false;
                    int cx = Mathf.FloorToInt(r.P[i].x / Cell);
                    int cz = Mathf.FloorToInt(r.P[i].y / Cell);
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        for (int dz = -1; dz <= 1; dz++)
                        {
                            if (near.TryGetValue((cx + dx, cz + dz), out var beside))
                            {
                                foreach (var w in beside)
                                {
                                    float d2 = (w.p - r.P[i]).sqrMagnitude;
                                    if (d2 < w.half2 && d2 < best)
                                    {
                                        best = d2;
                                        bestLevel = w.h;
                                        bestRiver = w.river;
                                    }
                                }
                            }
                        }
                    }

                    if (best == float.MaxValue)
                    {
                        continue;
                    }

                    if (start >= 0 && i - last > Gap)
                    {
                        Close();
                    }

                    if (start < 0)
                    {
                        start = i;
                    }

                    last = i;
                    level = Mathf.Max(level, bestLevel);
                    river |= bestRiver;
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
                Run r = roads[c.Run];
                float deckMin = c.WaterLevel + DeckHeightAboveWater(c);
                float lift = 0f;
                for (int i = c.Start; i <= c.End; i++)
                {
                    lift = Mathf.Max(lift, deckMin - r.H[i]);
                }

                if (lift > 0.001f)
                {
                    for (int i = Mathf.Max(0, c.Start - Approach); i <= Mathf.Min(r.Count - 1, c.End + Approach); i++)
                    {
                        int d =
                            i < c.Start ? c.Start - i
                            : i > c.End ? i - c.End
                            : 0;
                        r.H[i] += lift * Mathf.SmoothStep(1f, 0f, d / (float)Approach);
                    }
                }

                float ha = r.H[c.Start];
                float hb = r.H[c.End];
                for (int i = c.Start; i <= c.End; i++)
                {
                    r.H[i] = Mathf.Max(deckMin, Mathf.Lerp(ha, hb, (i - c.Start) / (float)(c.End - c.Start)));
                }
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
            static (int, int) Key(Vector2 p) => (Mathf.RoundToInt(p.x * 4f), Mathf.RoundToInt(p.y * 4f)); // quarter-metre grid
            for (int pass = 0; pass < 4; pass++) // easing one joint can nudge its neighbour
            {
                var meeting = new Dictionary<(int, int), List<(int run, int idx)>>();
                for (int r = 0; r < runs.Count; r++)
                {
                    for (int i = 0; i < runs[r].Count; i++)
                    {
                        if (runs[r].IsNode[i] || i == 0 || i == runs[r].Count - 1)
                        {
                            if (!meeting.TryGetValue(Key(runs[r].P[i]), out var list))
                            {
                                meeting[Key(runs[r].P[i])] = list = new List<(int, int)>();
                            }

                            list.Add((r, i));
                        }
                    }
                }

                bool moved = false;
                foreach (List<(int run, int idx)> group in meeting.Values)
                {
                    if (group.Count < 2)
                    {
                        continue;
                    }

                    float top = float.MinValue;
                    foreach ((int run, int idx) in group)
                    {
                        top = Mathf.Max(top, runs[run].H[idx]);
                    }

                    foreach ((int run, int idx) in group)
                    {
                        Run r = runs[run];
                        float lift = top - r.H[idx];
                        if (lift < 0.005f)
                        {
                            continue;
                        }

                        moved = true;
                        for (int k = -blend; k <= blend; k++)
                        {
                            int i = idx + k;
                            if (i >= 0 && i < r.Count)
                            {
                                r.H[i] += lift * Mathf.SmoothStep(1f, 0f, Mathf.Abs(k) / (float)blend);
                            }
                        }
                    }
                }
                if (!moved)
                {
                    break;
                }
            }
            if (junctions == null)
            {
                return;
            }

            var highest = new Dictionary<(int, int), float>();
            foreach (Run r in runs)
            {
                for (int i = 0; i < r.Count; i++)
                {
                    if (r.IsNode[i] || i == 0 || i == r.Count - 1)
                    {
                        var key = Key(r.P[i]);
                        if (!highest.TryGetValue(key, out float had) || r.H[i] > had)
                        {
                            highest[key] = r.H[i];
                        }
                    }
                }
            }

            for (int j = 0; j < junctions.Count; j++)
            {
                Junction junction = junctions[j];
                float top = junction.H;
                (int kx, int kz) = Key(junction.P);
                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dz = -1; dz <= 1; dz++)
                    {
                        if (highest.TryGetValue((kx + dx, kz + dz), out float h))
                        {
                            top = Mathf.Max(top, h);
                        }
                    }
                }

                junction.H = top;
                junctions[j] = junction;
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
            static (int, int) Key(Vector2 p) => (Mathf.RoundToInt(p.x * 4f), Mathf.RoundToInt(p.y * 4f)); // quarter-metre grid
            // The widest road through each point where roads meet, and which road that is.
            var joined = new Dictionary<(int, int), (int run, float half)>();
            for (int r = 0; r < runs.Count; r++)
            {
                for (int i = 1; i < runs[r].Count - 1; i++) // passing through, not ending
                {
                    if (!runs[r].IsNode[i])
                    {
                        continue;
                    }

                    float half = runs[r].Way.width * 0.5f;
                    if (!joined.TryGetValue(Key(runs[r].P[i]), out var widest) || half > widest.half)
                    {
                        joined[Key(runs[r].P[i])] = (r, half);
                    }
                }
            }

            for (int r = 0; r < runs.Count; r++)
            {
                Run road = runs[r];
                if (road.Count < 3)
                {
                    continue;
                }

                foreach (int end in new[] { 0, road.Count - 1 })
                {
                    if (!joined.TryGetValue(Key(road.P[end]), out var through) || through.run == r)
                    {
                        continue;
                    }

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
                    if (last == end)
                    {
                        continue;
                    }

                    float rise = top - road.H[last]; // what the first point beyond the level stretch must make up
                    for (int i = end; i != last + step; i += step)
                    {
                        road.H[i] = top;
                    }

                    for (int k = 1; k <= blend; k++)
                    {
                        int i = last + step * k;
                        if (i < 0 || i >= road.Count)
                        {
                            break;
                        }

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
            const float Cell = 8f;
            const float SeparateLevels = 1f; // further apart than this in height, two roads are not one surface (the legs of a hairpin)
            int n = runs.Count;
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
                }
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

        /// <summary>
        /// Rolls the whole network smooth, as a road is graded before it is tarred: every point moves towards the line between its neighbours, across junctions
        /// too, so that a road has long even curves and no kinks. Points where roads meet stay one height; decks stay where they are.
        /// </summary>
        public static void Grade(List<Run> runs, List<Crossing> crossings, int passes, float only = 0f)
        {
            // With "only": just the places where the slope still changes by more than this from one point to the next, and a few points either side.
            var rolls = new bool[runs.Count][];
            for (int r = 0; r < runs.Count; r++)
            {
                rolls[r] = new bool[runs[r].Count];
                if (only <= 0f)
                {
                    System.Array.Fill(rolls[r], true);
                }
            }
            void Look(List<List<(int run, int idx)>> joints)
            {
                const int Around = 5;
                for (int r = 0; r < runs.Count; r++)
                {
                    Run a = runs[r];
                    System.Array.Clear(rolls[r], 0, a.Count);
                    for (int i = 1; i + 1 < a.Count; i++)
                    {
                        float before = Mathf.Max(0.5f, Vector2.Distance(a.P[i], a.P[i - 1]));
                        float after = Mathf.Max(0.5f, Vector2.Distance(a.P[i], a.P[i + 1]));
                        if (Mathf.Abs((a.H[i + 1] - a.H[i]) / after - (a.H[i] - a.H[i - 1]) / before) > only)
                        {
                            for (int k = Mathf.Max(0, i - Around); k <= Mathf.Min(a.Count - 1, i + Around); k++)
                            {
                                rolls[r][k] = true;
                            }
                        }
                    }
                }
                foreach (var joint in joints)
                {
                    if (joint.Exists(n => rolls[n.run][n.idx]))
                    {
                        foreach (var (r, i) in joint)
                        {
                            for (int k = Mathf.Max(0, i - Around); k <= Mathf.Min(runs[r].Count - 1, i + Around); k++)
                            {
                                rolls[r][k] = true;
                            }
                        }
                    }
                }
            }
            static (int, int) Key(Vector2 p) => (Mathf.RoundToInt(p.x * 4f), Mathf.RoundToInt(p.y * 4f));
            var fixedAt = new bool[runs.Count][];
            for (int r = 0; r < runs.Count; r++)
            {
                fixedAt[r] = new bool[runs[r].Count];
            }

            var least = new Dictionary<(int, int), float>();
            foreach (Crossing c in crossings)
            {
                float ends = Mathf.Min(runs[c.Run].H[c.Start], runs[c.Run].H[c.End]);
                float low = Mathf.Max(c.WaterLevel + DeckHeightAboveWater(c), ends - 0.5f);
                for (int i = c.Start; i <= c.End; i++)
                {
                    fixedAt[c.Run][i] = true;
                    least[(c.Run, i)] = low;
                }
            } // a deck bends with the road, but never below its clearance over the water
            var shared = new Dictionary<(int, int), List<(int run, int idx)>>();
            for (int r = 0; r < runs.Count; r++)
            {
                for (int i = 0; i < runs[r].Count; i++)
                {
                    if (runs[r].IsNode[i] || i == 0 || i == runs[r].Count - 1)
                    {
                        if (!shared.TryGetValue(Key(runs[r].P[i]), out var l))
                        {
                            shared[Key(runs[r].P[i])] = l = new List<(int, int)>();
                        }

                        l.Add((r, i));
                    }
                }
            }

            var meets = new List<List<(int run, int idx)>>();
            foreach (var l in shared.Values)
            {
                if (l.Count > 1)
                {
                    meets.Add(l);
                }
            }

            var next = new float[runs.Count][];
            for (int r = 0; r < runs.Count; r++)
            {
                next[r] = new float[runs[r].Count];
            }

            for (int pass = 0; pass < passes; pass++)
            {
                if (only > 0f && pass % 10 == 0)
                {
                    Look(meets);
                }

                for (int r = 0; r < runs.Count; r++)
                {
                    Run a = runs[r];
                    for (int i = 0; i < a.Count; i++)
                    {
                        next[r][i] = a.H[i];
                        if (i == 0 || i == a.Count - 1 || !rolls[r][i])
                        {
                            continue;
                        }

                        float before = Mathf.Max(0.05f, Vector2.Distance(a.P[i], a.P[i - 1]));
                        float after = Mathf.Max(0.05f, Vector2.Distance(a.P[i], a.P[i + 1]));
                        next[r][i] = Mathf.Lerp(a.H[i], (a.H[i - 1] * after + a.H[i + 1] * before) / (before + after), 0.5f);
                        if (fixedAt[r][i])
                        {
                            next[r][i] = Mathf.Max(next[r][i], least[(r, i)]);
                        }
                    }
                }
                foreach (var meet in meets)
                {
                    if (!meet.Exists(n => rolls[n.run][n.idx]))
                    {
                        continue;
                    }

                    float sum = 0f;
                    float weight = 0f;
                    float now = 0f;
                    float floor = float.MinValue;
                    foreach (var (r, i) in meet)
                    {
                        Run a = runs[r];
                        now += a.H[i] / meet.Count;
                        if (fixedAt[r][i])
                        {
                            floor = Mathf.Max(floor, least[(r, i)]);
                        }

                        foreach (int k in new[] { i - 1, i + 1 })
                        {
                            if (k >= 0 && k < a.Count)
                            {
                                float w = a.Way.width / Mathf.Max(0.3f, Vector2.Distance(a.P[i], a.P[k]));
                                sum += w * a.H[k];
                                weight += w;
                            }
                        }
                    }
                    float h = Mathf.Max(floor, weight > 0f ? Mathf.Lerp(now, sum / weight, 0.5f) : now);
                    foreach (var (r, i) in meet)
                    {
                        next[r][i] = h;
                    }
                }
                for (int r = 0; r < runs.Count; r++)
                {
                    for (int i = 0; i < runs[r].Count; i++)
                    {
                        runs[r].H[i] = next[r][i];
                    }
                }
            }
        }

        const int Hairpin = 48;

        /// <summary>
        /// The map gives a road as straight lines between points; a road is built in curves. Every point moves towards the middle of its neighbours, at most
        /// <paramref name="most"/> metres from where the map has it; points shared by several roads move together, and the ends of a road stay.
        /// </summary>
        public static void RoundBends(List<Run> runs, int passes = 24, float most = 1.6f)
        {
            static (int, int) Key(Vector2 p) => (Mathf.RoundToInt(p.x * 4f), Mathf.RoundToInt(p.y * 4f));
            var from = new Vector2[runs.Count][];
            for (int r = 0; r < runs.Count; r++)
            {
                from[r] = runs[r].P.ToArray();
            }

            var shared = new Dictionary<(int, int), List<(int run, int idx)>>();
            for (int r = 0; r < runs.Count; r++)
            {
                for (int i = 0; i < runs[r].Count; i++)
                {
                    if (runs[r].IsNode[i])
                    {
                        if (!shared.TryGetValue(Key(runs[r].P[i]), out var l))
                        {
                            shared[Key(runs[r].P[i])] = l = new List<(int, int)>();
                        }

                        l.Add((r, i));
                    }
                }
            }

            var meets = new List<List<(int run, int idx)>>();
            foreach (var l in shared.Values)
            {
                bool several = false;
                foreach (var n in l)
                {
                    several |= n.run != l[0].run;
                }

                if (several)
                {
                    meets.Add(l);
                }
            }
            var meeting = new HashSet<(int, int)>();
            foreach (var l in meets)
            {
                foreach (var n in l)
                {
                    meeting.Add(n);
                }
            }
            // Hairpins drawn on the map as a corner may move more, until a lorry could get round: the inside of the bend keeps a radius of its own.
            var may = new float[runs.Count][];
            for (int r = 0; r < runs.Count; r++)
            {
                may[r] = new float[runs[r].Count];
                System.Array.Fill(may[r], most);
            }
            void LetHairpinsMove()
            {
                for (int r = 0; r < runs.Count; r++)
                {
                    List<Vector2> p = runs[r].P;
                    float least = runs[r].Way.width * 0.5f + 3f;
                    for (int i = 2; i + 2 < p.Count; i++)
                    {
                        if (Radius(p[i - 2], p[i], p[i + 2]) < least)
                        {
                            for (int k = Mathf.Max(0, i - 7); k <= Mathf.Min(p.Count - 1, i + 7); k++)
                            {
                                may[r][k] = Mathf.Max(may[r][k], Mathf.Lerp(5.5f, most, Mathf.Abs(k - i) / 8f));
                            }
                        }
                    }
                }
            }
            static float Radius(Vector2 a, Vector2 b, Vector2 c)
            {
                float area = Mathf.Abs((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x));
                return area < 1e-4f ? 1e4f : (b - a).magnitude * (c - b).magnitude * (a - c).magnitude / (2f * area);
            }
            for (int pass = 0; pass < passes + Hairpin; pass++)
            {
                if (pass >= passes && (pass - passes) % 8 == 0)
                {
                    LetHairpinsMove();
                }

                var next = new Vector2[runs.Count][];
                for (int r = 0; r < runs.Count; r++)
                {
                    List<Vector2> p = runs[r].P;
                    next[r] = p.ToArray();
                    for (int i = 1; i + 1 < p.Count; i++)
                    {
                        if (!meeting.Contains((r, i)))
                        {
                            next[r][i] =
                                from[r][i]
                                + Vector2.ClampMagnitude(Vector2.Lerp(p[i], (p[i - 1] + p[i + 1]) * 0.5f, 0.5f) - from[r][i], may[r][i]);
                        }
                    }
                }
                // Where roads meet, the bigger road's curve decides; a road that only ends there follows.
                foreach (var meet in meets)
                {
                    Vector2 sum = Vector2.zero;
                    Vector2 first = from[meet[0].run][meet[0].idx];
                    Vector2 now = runs[meet[0].run].P[meet[0].idx];
                    float weight = 0f;
                    float widest = 0f;
                    foreach (var (r, _) in meet)
                    {
                        widest = Mathf.Max(widest, runs[r].Way.width);
                    }

                    int ways = 0;
                    foreach (var (r, i) in meet)
                    {
                        if (runs[r].Way.width > widest - 0.1f)
                        {
                            foreach (int k in new[] { i - 1, i + 1 })
                            {
                                if (k >= 0 && k < runs[r].Count)
                                {
                                    sum += runs[r].P[k];
                                    weight++;
                                    ways++;
                                }
                            }
                        }
                    }

                    Vector2 at = ways == 2 ? first + Vector2.ClampMagnitude(Vector2.Lerp(now, sum / weight, 0.5f) - first, most) : now;
                    foreach (var (r, i) in meet)
                    {
                        next[r][i] = at;
                    }
                }
                for (int r = 0; r < runs.Count; r++)
                {
                    for (int i = 0; i < runs[r].Count; i++)
                    {
                        runs[r].P[i] = next[r][i];
                    }
                }
            }
        }

        /// <summary>For each road, which samples are on a crossing (no ground is built under those).</summary>
        public static bool[][] OverWater(List<Run> roads, List<Crossing> crossings)
        {
            var over = new bool[roads.Count][];
            for (int i = 0; i < roads.Count; i++)
            {
                over[i] = new bool[roads[i].Count];
            }

            foreach (Crossing c in crossings)
            {
                for (int i = c.Start; i <= c.End; i++)
                {
                    over[c.Run][i] = true;
                }
            }

            return over;
        }

        /// <summary>
        /// The structure of a crossing, under and beside the road surface: a concrete deck slab, a parapet wall on each side, an abutment
        /// at each end set into the bank, and on river spans piers standing on the bed. A stream crossing gets the same with lower parapets
        /// (a culvert bridge). Faces have their own vertices so edges stay sharp.
        /// </summary>
        /// <param name="solid">For the physics: the rails of a river bridge as one closed wall, so that nothing thin has to stop a jeep.</param>
        public static Mesh Bridge(Run r, Crossing c, HeightField hf, bool solid = false)
        {
            const float SlabThickness = 0.5f;
            const float DeckOverhang = 0.45f;
            const float ParapetThickness = 0.24f;
            const float PierSpacing = 9f;
            const float PierThickness = 0.9f;
            const float AbutmentLength = 1.4f;
            const float AbutmentDepth = 2.8f;
            float parapet = c.River ? 1.0f : 0.9f;
            float halfRoad = r.Way.width * 0.5f;
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var tri = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 cc, Vector3 d, Vector3 outward)
            {
                int n = v.Count;
                v.Add(a);
                v.Add(b);
                v.Add(cc);
                v.Add(d);
                bool flat = Mathf.Abs(outward.y) > 0.7f;
                foreach (Vector3 p in new[] { a, b, cc, d })
                {
                    uv.Add(flat ? new Vector2(p.x, p.z) : new Vector2(p.x + p.z, p.y));
                }

                if (Vector3.Dot(Vector3.Cross(b - a, cc - a), outward) >= 0f)
                {
                    tri.Add(n);
                    tri.Add(n + 1);
                    tri.Add(n + 2);
                    tri.Add(n);
                    tri.Add(n + 2);
                    tri.Add(n + 3);
                }
                else
                {
                    tri.Add(n);
                    tri.Add(n + 2);
                    tri.Add(n + 1);
                    tri.Add(n);
                    tri.Add(n + 3);
                    tri.Add(n + 2);
                }
            }
            // A bar that follows a path: rectangular in section, offset sideways from the centre line, between two heights.
            void Bar(
                List<Vector3> centre,
                List<Vector3> side,
                float lateral,
                float half,
                System.Func<int, float> top,
                System.Func<int, float> bottom
            )
            {
                Vector3 Corner(int i, float sideSign, bool up)
                {
                    Vector3 p = centre[i] + side[i] * (lateral + sideSign * half);
                    p.y = up ? top(i) : bottom(i);
                    return p;
                }
                for (int i = 0; i + 1 < centre.Count; i++)
                {
                    int j = i + 1;
                    Quad(Corner(i, 1, true), Corner(j, 1, true), Corner(j, -1, true), Corner(i, -1, true), Vector3.up);
                    Quad(Corner(i, 1, false), Corner(j, 1, false), Corner(j, -1, false), Corner(i, -1, false), Vector3.down);
                    Quad(Corner(i, 1, true), Corner(j, 1, true), Corner(j, 1, false), Corner(i, 1, false), side[i]);
                    Quad(Corner(i, -1, true), Corner(j, -1, true), Corner(j, -1, false), Corner(i, -1, false), -side[i]);
                }
                int e = centre.Count - 1;
                Vector3 along = (centre[e] - centre[0]).normalized;
                Quad(Corner(0, 1, true), Corner(0, -1, true), Corner(0, -1, false), Corner(0, 1, false), -along);
                Quad(Corner(e, 1, true), Corner(e, -1, true), Corner(e, -1, false), Corner(e, 1, false), along);
            }
            Vector3 At(int i) => new Vector3(r.P[i].x, r.H[i], r.P[i].y);
            Vector3 Side(int i)
            {
                Vector2 d = (r.P[Mathf.Min(r.Count - 1, i + 1)] - r.P[Mathf.Max(0, i - 1)]).normalized;
                return new Vector3(-d.y, 0f, d.x);
            }
            Vector3 Along(int i)
            {
                Vector2 d = (r.P[Mathf.Min(r.Count - 1, i + 1)] - r.P[Mathf.Max(0, i - 1)]).normalized;
                return new Vector3(d.x, 0f, d.y);
            }

            var path = new List<Vector3>();
            var sides = new List<Vector3>();
            for (int i = c.Start; i <= c.End; i++)
            {
                path.Add(At(i));
                sides.Add(Side(i));
            }
            Bar(path, sides, 0f, halfRoad + DeckOverhang, i => path[i].y - 0.02f, i => path[i].y - SlabThickness);
            foreach (float sign in new[] { 1f, -1f })
            {
                float off = sign * (halfRoad + DeckOverhang - ParapetThickness * 0.5f);
                if (!c.River || solid)
                {
                    Bar(path, sides, off, ParapetThickness * 0.5f, i => path[i].y + parapet, i => path[i].y - SlabThickness);
                    continue;
                }
                // The handrail of the public works: a kerb, posts of concrete every two metres or so, and three rails cast between them.
                Bar(path, sides, off, ParapetThickness * 0.5f, i => path[i].y + 0.24f, i => path[i].y - SlabThickness);
                foreach (float rail in new[] { 0.45f, 0.68f, 0.91f })
                {
                    Bar(path, sides, off, 0.05f, i => path[i].y + rail + 0.055f, i => path[i].y + rail - 0.055f);
                }

                float total = 0f;
                float run = 0f;
                for (int i = 1; i < path.Count; i++)
                {
                    total += Vector3.Distance(path[i], path[i - 1]);
                }

                int posts = Mathf.Max(2, Mathf.RoundToInt(total / 2f));
                int at = 0;
                for (int k = 0; k <= posts; k++)
                {
                    float want = total * k / posts;
                    while (at + 2 < path.Count && run + Vector3.Distance(path[at], path[at + 1]) < want)
                    {
                        run += Vector3.Distance(path[at], path[at + 1]);
                        at++;
                    }
                    float t = Mathf.Clamp01((want - run) / Mathf.Max(0.01f, Vector3.Distance(path[at], path[at + 1])));
                    Vector3 p = Vector3.Lerp(path[at], path[at + 1], t);
                    Vector3 along = (path[at + 1] - path[at]).normalized;
                    Vector3 side = Vector3.Slerp(sides[at], sides[at + 1], t);
                    bool last = k == 0 || k == posts;
                    float thick = last ? 0.17f : 0.10f;
                    float high = last ? 1.12f : 1.02f;
                    Vector3 set = last ? along * (k == 0 ? thick : -thick) : Vector3.zero;
                    Bar(
                        new List<Vector3> { p + set - along * thick, p + set + along * thick },
                        new List<Vector3> { side, side },
                        off,
                        last ? 0.15f : 0.10f,
                        _ => p.y + high,
                        _ => p.y + 0.2f
                    );
                }
            }

            foreach (int end in new[] { c.Start, c.End }) // abutments: blocks under each end of the deck, set back into the bank
            {
                Vector3 p = At(end);
                Vector3 outwards = Along(end) * (end == c.Start ? -1f : 1f);
                var two = new List<Vector3> { p, p + outwards * AbutmentLength };
                var twoSides = new List<Vector3> { Side(end), Side(end) };
                Bar(two, twoSides, 0f, halfRoad + DeckOverhang + 0.15f, _ => p.y - SlabThickness, _ => p.y - AbutmentDepth);
            }
            if (c.River) // piers: one every PierSpacing metres, from the slab down into the river bed
            {
                float since = 0f;
                for (int i = c.Start + 1; i < c.End; i++)
                {
                    since += Vector2.Distance(r.P[i], r.P[i - 1]);
                    if (since < PierSpacing || i >= c.End - 2)
                    {
                        continue;
                    }

                    since = 0f;
                    Vector3 p = At(i);
                    Vector3 along = Along(i);
                    float bed = hf.Sample(r.P[i]) - 0.6f;
                    var two = new List<Vector3> { p - along * (PierThickness * 0.5f), p + along * (PierThickness * 0.5f) };
                    var twoSides = new List<Vector3> { Side(i), Side(i) };
                    Bar(two, twoSides, 0f, halfRoad * 0.8f, _ => p.y - SlabThickness, _ => bed);
                }
            }
            var m = new Mesh { indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(v);
            m.SetUVs(0, uv);
            m.SetTriangles(tri, 0);
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>The joints of a river bridge: strips of dark rubber across the tar at both ends of the deck and over every pier, where the slabs may
        /// move.</summary>
        public static Mesh BridgeJoints(Run r, Crossing c)
        {
            const float PierSpacing = 9f;
            const float Half = 0.045f;
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            float halfRoad = r.Way.width * 0.5f + 0.18f;
            float since = 0f;
            for (int i = c.Start; i <= c.End; i++)
            {
                if (i > c.Start)
                {
                    since += Vector2.Distance(r.P[i], r.P[i - 1]);
                }

                bool pier = i > c.Start && i < c.End - 2 && since >= PierSpacing;
                if (pier)
                {
                    since = 0f;
                }

                if (!pier && i != c.Start && i != c.End)
                {
                    continue;
                }

                int a = Mathf.Max(0, i - 1);
                int b = Mathf.Min(r.Count - 1, i + 1);
                Vector2 d = (r.P[b] - r.P[a]).normalized;
                Vector2 s = new Vector2(-d.y, d.x);
                float slope = (r.H[b] - r.H[a]) / Mathf.Max(0.1f, Vector2.Distance(r.P[a], r.P[b]));
                int o = v.Count;
                foreach ((float x, float z) in new[] { (-1f, -1f), (-1f, 1f), (1f, 1f), (1f, -1f) })
                {
                    Vector2 p = r.P[i] + s * (x * halfRoad) + d * (z * Half);
                    v.Add(new Vector3(p.x, r.H[i] + slope * z * Half + 0.010f, p.y));
                    uv.Add(new Vector2(x * halfRoad, z * Half));
                }
                bool up = Vector3.Cross(v[o + 1] - v[o], v[o + 2] - v[o]).y > 0f;
                t.AddRange(up ? new[] { o, o + 1, o + 2, o, o + 2, o + 3 } : new[] { o, o + 2, o + 1, o, o + 3, o + 2 });
            }
            var m = new Mesh();
            m.SetVertices(v);
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Orders samples from the high end to the low end and clamps the level so water never rises downstream.</summary>
        public static void MakeFlowDownhill(Run r)
        {
            if (r.Count < 2)
            {
                return;
            }

            int k = Mathf.Max(1, r.Count / 10);
            float head = 0;
            float tail = 0;
            for (int i = 0; i < k; i++)
            {
                head += r.H[i];
                tail += r.H[r.Count - 1 - i];
            }
            if (tail > head)
            {
                r.P.Reverse();
                r.H.Reverse();
                r.Inside.Reverse();
                r.IsNode.Reverse();
                r.Bed?.Reverse();
            }
            Smooth(r, 4, 1);
            for (int i = 1; i < r.Count; i++)
            {
                if (r.H[i] > r.H[i - 1])
                {
                    r.H[i] = r.H[i - 1];
                }
            }
        }

        public static IEnumerable<(int start, int end)> InsideSpans(Run r)
        {
            int s = -1;
            for (int i = 0; i <= r.Count; i++)
            {
                bool inside = i < r.Count && r.Inside[i];
                if (inside && s < 0)
                {
                    s = i;
                }

                if (!inside && s >= 0)
                {
                    if (i - s >= 3)
                    {
                        yield return (s, i - 1);
                    }

                    s = -1;
                }
            }
        }

        /// <summary>
        /// The course of a road between two samples, drawn finely where it bends: four points for one along a smooth curve through the samples, which keep
        /// their
        /// places. The first and last pieces stay straight, because a junction's sheet meets them square. <paramref name="at"/>: where each sample is in it.
        /// </summary>
        public static Run Fine(Run r, int start, int end, out int[] at)
        {
            var f = new Run { Way = r.Way, Gone = r.Gone };
            for (int i = 1; i <= start; i++)
            {
                f.Gone += Vector2.Distance(r.P[i], r.P[i - 1]);
            }

            f.Gone %= 60f;
            at = new int[end - start + 1];
            float Turn(int i) => i <= start || i >= end ? 0f : Vector2.Angle(r.P[i] - r.P[i - 1], r.P[i + 1] - r.P[i]);
            void Put(Vector2 p, float h, bool node)
            {
                f.P.Add(p);
                f.H.Add(h);
                f.Inside.Add(true);
                f.IsNode.Add(node);
            }
            for (int i = start; i <= end; i++)
            {
                at[i - start] = f.Count;
                Put(r.P[i], r.H[i], r.IsNode[i]);
                if (i == end || i == start || i == end - 1 || Turn(i) < 2.5f && Turn(i + 1) < 2.5f)
                {
                    continue;
                }

                for (int k = 1; k < 4; k++)
                {
                    float t = k * 0.25f;
                    float u = 1f - t;
                    Vector2 a = r.P[i - 1];
                    Vector2 b = r.P[i];
                    Vector2 c = r.P[i + 1];
                    Vector2 d = r.P[i + 2];
                    Vector2 p = b + 0.5f * t * (c - a + t * (2f * a - 5f * b + 4f * c - d + t * (3f * (b - c) + d - a)));
                    Put(p, r.H[i] * u + r.H[i + 1] * t, false);
                }
            }
            return f;
        }

        /// <summary>
        /// A painted line along a road: <paramref name="offset"/> metres left of the centre line (negative is right), in dashes of
        /// <paramref name="dash"/> metres with <paramref name="gap"/> between (gap 0 for a continuous line). Dashes whose middle
        /// satisfies <paramref name="skip"/> are left out (inside junctions). Null if nothing was drawn.
        /// </summary>
        public static Mesh Stripe(
            Run r,
            int start,
            int end,
            float offset,
            float width,
            float dash,
            float gap,
            float lift,
            System.Func<Vector2, bool> skip,
            System.Func<Vector2, bool> mine = null
        )
        {
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var tri = new List<int>();
            float period = dash + gap;
            float travelled = r.Gone;
            float half = r.Way.width * 0.5f;
            // Across the road exactly as the tarmac strip is built (Ribbon): square to the road at each sample, straight between samples.
            Vector2 Left(int i)
            {
                Vector2 dir = (r.P[Mathf.Min(end, i + 1)] - r.P[Mathf.Max(start, i - 1)]).normalized;
                return new Vector2(-dir.y, dir.x);
            }
            Vector2 Flat(int s, float t, float side) =>
                Vector2.Lerp(r.P[s] + Left(s) * (offset + side), r.P[s + 1] + Left(s + 1) * (offset + side), t);
            static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
            // The strip between two samples is two flat triangles, folded along the diagonal from this sample's right edge to the next
            // sample's left edge. On a bend the fold is not where a straight blend of the two heights would put it (by up to 6 cm on a
            // steep hairpin), so the paint takes its height from the triangle it lies on.
            Vector3 On(int s, Vector2 p)
            {
                Vector2 l0 = r.P[s] + Left(s) * half;
                Vector2 r0 = r.P[s] - Left(s) * half;
                Vector2 l1 = r.P[s + 1] + Left(s + 1) * half;
                Vector2 r1 = r.P[s + 1] - Left(s + 1) * half;
                bool first = Cross(l1 - r0, p - r0) * Cross(l1 - r0, l0 - r0) >= 0f; // on the same side of the fold as this sample's left edge
                Vector2 a = first ? l0 : r1;
                Vector2 b = r0;
                Vector2 c = l1;
                float area = Cross(b - a, c - a);
                float w; // a is the corner off the fold; b is at this sample's height, c at the next one's
                if (Mathf.Abs(area) < 1e-6f)
                {
                    w = 0.5f;
                }
                else
                {
                    float wb = Cross(c - p, a - p) / area;
                    float wc = Cross(a - p, b - p) / area;
                    float wa = 1f - wb - wc;
                    w = first ? wc : wc + wa;
                }
                return new Vector3(p.x, Mathf.LerpUnclamped(r.H[s], r.H[s + 1], Mathf.Clamp01(w)) + lift, p.y);
            }
            // Where along the segment the line at this lateral offset crosses the fold (-1 if it does not).
            float Fold(int s, float side)
            {
                Vector2 r0 = r.P[s] - Left(s) * half;
                Vector2 l1 = r.P[s + 1] + Left(s + 1) * half;
                float f0 = Cross(l1 - r0, Flat(s, 0f, side) - r0);
                float f1 = Cross(l1 - r0, Flat(s, 1f, side) - r0);
                return f0 * f1 < 0f ? f0 / (f0 - f1) : -1f;
            }
            for (int s = start; s < end; s++)
            {
                float length = Vector2.Distance(r.P[s], r.P[s + 1]);
                if (length < 1e-4f)
                {
                    continue;
                }

                if (mine != null && !mine(r.P[s]))
                {
                    travelled += length;
                    continue;
                } // painted by the next tile
                float fold = Fold(s, 0f);
                // The part of this segment that is paint: from where the current dash starts to where it ends, clipped to the segment.
                float from = 0f;
                while (from < length - 1e-4f)
                {
                    float inPeriod = (travelled + from) % period;
                    if (inPeriod >= dash)
                    {
                        from += period - inPeriod;
                        continue;
                    } // in a gap: jump to the next dash
                    float to = Mathf.Min(length, from + (dash - inPeriod));
                    Vector2 middle = Vector2.Lerp(r.P[s], r.P[s + 1], (from + to) * 0.5f / length);
                    if (skip == null || !skip(middle))
                    {
                        float t0 = from / length;
                        float t1 = to / length;
                        // One piece, or two that meet on the fold.
                        for (int piece = 0; piece < 2; piece++)
                        {
                            bool split = fold > t0 + 0.02f && fold < t1 - 0.02f;
                            if (piece == 1 && !split)
                            {
                                break;
                            }

                            float a = piece == 0 ? t0 : fold;
                            float b = piece == 0 && split ? fold : t1;
                            int at = v.Count;
                            v.Add(On(s, Flat(s, a, width * 0.5f)));
                            v.Add(On(s, Flat(s, a, -width * 0.5f)));
                            v.Add(On(s, Flat(s, b, width * 0.5f)));
                            v.Add(On(s, Flat(s, b, -width * 0.5f)));
                            uv.Add(new Vector2(0, 0));
                            uv.Add(new Vector2(1, 0));
                            uv.Add(new Vector2(0, 1));
                            uv.Add(new Vector2(1, 1));
                            tri.Add(at);
                            tri.Add(at + 2);
                            tri.Add(at + 1);
                            tri.Add(at + 1);
                            tri.Add(at + 2);
                            tri.Add(at + 3);
                        }
                    }
                    from = to + (gap <= 0f ? 0f : 1e-3f);
                }
                travelled += length;
            }
            if (v.Count == 0)
            {
                return null;
            }

            var m = new Mesh { indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(v);
            m.SetUVs(0, uv);
            m.SetTriangles(tri, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <param name="spanStart">The strip this is a piece of (when a tile's edge cuts it) runs from here to <paramref name="spanEnd"/>: its cut ends then
        /// match the neighbour's exactly.</param>
        public static Mesh Ribbon(
            Run r,
            int start,
            int end,
            float width,
            float lift,
            int spanStart = -1,
            int spanEnd = -1,
            bool byMap = false
        )
        {
            if (spanStart < 0)
            {
                spanStart = start;
            }

            if (spanEnd < 0)
            {
                spanEnd = end;
            }

            int n = end - start + 1;
            var v = new Vector3[n * 2];
            var uv = new Vector2[n * 2];
            var tri = new int[(n - 1) * 6];
            float dist = r.Gone;
            for (int i = 1; i <= start; i++)
            {
                dist += Vector2.Distance(r.P[i], r.P[i - 1]);
            }

            for (int i = 0; i < n; i++)
            {
                int s = start + i;
                Vector2 dir = (r.P[Mathf.Min(spanEnd, s + 1)] - r.P[Mathf.Max(spanStart, s - 1)]).normalized;
                var side = new Vector2(-dir.y, dir.x) * (width * 0.5f);
                Vector2 l = r.P[s] + side;
                Vector2 rr = r.P[s] - side;
                float y = r.H[s] + lift;
                v[i * 2] = new Vector3(l.x, y, l.y);
                v[i * 2 + 1] = new Vector3(rr.x, y, rr.y);
                if (i > 0)
                {
                    dist += Vector2.Distance(r.P[s], r.P[s - 1]);
                }

                if (byMap)
                {
                    uv[i * 2] = l;
                    uv[i * 2 + 1] = rr;
                }
                else
                {
                    uv[i * 2] = new Vector2(0, dist);
                    uv[i * 2 + 1] = new Vector2(width, dist);
                }
                if (i < n - 1)
                {
                    int t = i * 6;
                    int a = i * 2;
                    tri[t] = a;
                    tri[t + 1] = a + 2;
                    tri[t + 2] = a + 1;
                    tri[t + 3] = a + 1;
                    tri[t + 4] = a + 2;
                    tri[t + 5] = a + 3;
                }
            }
            var m = new Mesh
            {
                indexFormat = n * 2 > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16,
                vertices = v,
                uv = uv,
                triangles = tri,
            };
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>The stretches of a road that get their own strip of tarmac: on the map, and not taken up by a junction's surface.</summary>
        public static IEnumerable<(int start, int end)> Spans(Run r, bool[] taken)
        {
            int s = -1;
            for (int i = 0; i <= r.Count; i++)
            {
                bool mine = i < r.Count && r.Inside[i] && !taken[i];
                if (mine && s < 0)
                {
                    s = i;
                }

                if (!mine && s >= 0)
                {
                    if (i - 1 - s >= 1)
                    {
                        yield return (s, i - 1);
                    }

                    s = -1;
                }
            }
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

        /// <summary>
        /// The round patch of tarmac at a junction that could not be built as one surface (one beside a bridge or culvert). Roads on a
        /// hill meet on a slope, and a road climbing to a deck is not on the same plane as the road it leaves, so the patch is not
        /// flat: its middle is at the junction's height and each point of its rim takes the height of the nearest of the junction's
        /// own roads there. That lays it flush on every one of them. Only the junction's own roads count: the other leg of a hairpin
        /// passes within reach on the map, metres higher.
        /// </summary>
        public static Mesh Disc(Junction j, List<Run> runs, float lift, int segments = 24)
        {
            const int Along = 8; // samples (16 m) of each road either side of the junction: further than the patch reaches
            float radius = j.Width * 0.60f;
            float centre = 0f;
            int count = 0;
            if (j.Nodes != null)
            {
                foreach (var (run, idx) in j.Nodes)
                {
                    centre += runs[run].H[idx];
                    count++;
                }
            }

            centre = count > 0 ? centre / count : j.H;
            float HeightAt(Vector2 p) => HeightOnRoads(runs, j.Nodes, p, centre, Along);
            var v = new Vector3[segments + 1];
            var uv = new Vector2[segments + 1];
            var tri = new int[segments * 3];
            v[0] = new Vector3(j.P.x, centre + lift, j.P.y);
            uv[0] = j.P;
            for (int i = 0; i < segments; i++)
            {
                float angle = i * Mathf.PI * 2 / segments;
                var p = j.P + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                v[i + 1] = new Vector3(p.x, HeightAt(p) + lift, p.y);
                uv[i + 1] = p;
                tri[i * 3] = 0;
                tri[i * 3 + 1] = 1 + (i + 1) % segments;
                tri[i * 3 + 2] = 1 + i;
            }
            var m = new Mesh
            {
                vertices = v,
                uv = uv,
                triangles = tri,
            };
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }
    }
}
