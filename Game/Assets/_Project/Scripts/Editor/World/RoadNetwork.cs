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
        public static Mesh Disc(Junction j, float lift, int segments = 18)
        {
            float radius = j.Width * 0.60f; var v = new Vector3[segments + 1]; var uv = new Vector2[segments + 1]; var tri = new int[segments * 3];
            v[0] = new Vector3(j.P.x, j.H + lift, j.P.y); uv[0] = j.P;
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2 / segments; var p = j.P + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
                v[i + 1] = new Vector3(p.x, j.H + lift, p.y); uv[i + 1] = p;
                tri[i * 3] = 0; tri[i * 3 + 1] = 1 + (i + 1) % segments; tri[i * 3 + 2] = 1 + i;
            }
            var m = new Mesh { vertices = v, uv = uv, triangles = tri }; m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds(); return m;
        }
    }
}
