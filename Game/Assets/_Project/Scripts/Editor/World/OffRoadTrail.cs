using System.Collections.Generic;
using Idukki.Planning;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// The off-road track of the game: the only way up to the grass hill over the waterfall. It leaves a road and climbs to the hut of the winds. The ground is
    /// a mesh of its own, a point every quarter of a metre, because the terrain's two metres
    /// cannot hold a rut: washed wheel ruts, mud with standing water, broken rock, ledges, roots, holes that lift a wheel, slopes across, loose climbs. Each
    /// stretch has its own grip.
    /// </summary>
    public sealed partial class OffRoadTrail
    {
        public enum Kind
        {
            Earth,
            Ruts,
            Mud,
            Rocks,
            Ledges,
            Roots,
            Holes,
            Across,
            Loose,
            Ford,
        }

        public sealed class Stretch
        {
            public Kind What { get; set; }
            public float From { get; set; }
            public float To { get; set; }
        }

        const float Along = 0.25f;
        const float Half = 2.0f;
        const float Edge = 3.7f;
        const float Under = 0.62f;
        const float Steepest = 0.46f;
        const float Chunk = 40f;
        public List<Vector2> P { get; } = new List<Vector2>();
        public List<float> H { get; } = new List<float>();
        public List<float> S { get; } = new List<float>();
        public List<Stretch> Stretches { get; } = new List<Stretch>();
        public float Length => S.Count > 0 ? S[S.Count - 1] : 0f;
        readonly List<(float s, float u, float r)> _pools = new List<(float, float, float)>();
        readonly int _seed = 20261228;

        /// <summary>The track that was laid, for the map: its line in metres from the world's corner.</summary>
        public static Vector2[] Laid { get; private set; } = System.Array.Empty<Vector2>();

        public static void Forget() => Laid = System.Array.Empty<Vector2>();

        /// <summary>Lays the way and shapes the ground for it, in the square it lies in; null anywhere else.</summary>
        public static OffRoadTrail Lay(WorldBuild build)
        {
            Vector2[] line = WorldRegion.Points(build.Plan.Region.track);
            if (line.Length < 4 || !build.Owns(build.Local(line[line.Length / 2])))
            {
                return null;
            }

            var t = new OffRoadTrail();
            t.Follow(build, line);
            t.Heights(build);
            t.Divide();
            t.Shape(build);
            Laid = t.P.ConvertAll(p => p + build.Shift).ToArray();
            float low = float.MaxValue;
            float high = float.MinValue;
            float steep = 0f;
            for (int i = 0; i < t.P.Count; i++)
            {
                low = Mathf.Min(low, t.H[i]);
                high = Mathf.Max(high, t.H[i]);
                if (i >= 20)
                {
                    steep = Mathf.Max(steep, Mathf.Abs(t.H[i] - t.H[i - 20]) / 10f);
                }
            }
            string what = "";
            foreach (Stretch s in t.Stretches)
            {
                what += $" {s.What}:{s.To - s.From:0}";
            }

            Vector3 at = build.Plan.ToScene(t.P[0] + build.Shift);
            Debug.Log($"IDUKKI_TRAIL {t.Length:0} m from ({at.x:0}, {at.z:0}), climbs {high - low:0} m, steepest {steep * 100f:0}%;{what}");
            return t;
        }

        // The way itself comes with the world's data: up the hill from the road to its end, where nothing else leads. Smoothed until no bend is tighter than
        // seven metres.
        void Follow(WorldBuild build, Vector2[] way)
        {
            var line = new List<Vector2>();
            foreach (Vector2 p in way)
            {
                line.Add(build.Local(p));
            }

            line = Even(line, 2f);
            for (int pass = 0; pass < 60; pass++)
            {
                var next = new List<Vector2>(line);
                for (int i = 1; i + 1 < line.Count; i++)
                {
                    next[i] = (line[i - 1] + 2f * line[i] + line[i + 1]) * 0.25f;
                }

                line = next;
            }
            P.AddRange(Even(line, Along));
            float s = 0f;
            for (int i = 0; i < P.Count; i++)
            {
                if (i > 0)
                {
                    s += Vector2.Distance(P[i], P[i - 1]);
                }

                S.Add(s);
            }
        }

        static List<Vector2> Even(List<Vector2> line, float step)
        {
            var o = new List<Vector2> { line[0] };
            float left = step;
            for (int i = 1; i < line.Count; i++)
            {
                Vector2 a = line[i - 1];
                Vector2 b = line[i];
                float l = Vector2.Distance(a, b);
                float at = 0f;
                while (l - at >= left)
                {
                    at += left;
                    o.Add(Vector2.Lerp(a, b, at / l));
                    left = step;
                }
                left -= l - at;
            }
            o.Add(line[^1]);
            return o;
        }

        void Heights(WorldBuild build)
        {
            int n = P.Count;
            foreach (Vector2 p in P)
            {
                H.Add(build.Ground.Sample(p));
            }
            Soft(16, n);
            Soft(12, n);
            for (int pass = 0; pass < 3; pass++)
            {
                for (int i = 1; i < n; i++)
                {
                    H[i] = Mathf.Clamp(H[i], H[i - 1] - Steepest * Along, H[i - 1] + Steepest * Along);
                }

                for (int i = n - 2; i >= 0; i--)
                {
                    H[i] = Mathf.Clamp(H[i], H[i + 1] - Steepest * Along, H[i + 1] + Steepest * Along);
                }
            }
            // Through a stream it goes over the bed: a wheel deep.
            OverTheStreams(build, n);
            GentleOutOfTheFords(n);
            // It leaves the road level with the tar. Its other end lies on the hill, as the ground lies there.
            foreach (bool end in new[] { false })
            {
                int c = end ? n - 1 : 0;
                float road = Tar(build, P[c]);
                for (int k = 0; k < Mathf.Min(n, 72); k++)
                {
                    int i = end ? n - 1 - k : k;
                    H[i] = Mathf.Lerp(road + 0.02f, H[i], Mathf.SmoothStep(0f, 1f, (k * Along - 3f) / 14f));
                }
            }
        }

        void GentleOutOfTheFords(int n)
        {
            if (_ford.Count > 0)
            {
                for (int i = 1; i < n; i++)
                {
                    if (!_ford.Contains(i))
                    {
                        H[i] = Mathf.Clamp(H[i], H[i - 1] - Steepest * Along, H[i - 1] + Steepest * Along);
                    }
                }

                for (int i = n - 2; i >= 0; i--)
                {
                    if (!_ford.Contains(i))
                    {
                        H[i] = Mathf.Clamp(H[i], H[i + 1] - Steepest * Along, H[i + 1] + Steepest * Along);
                    }
                }
            }
        }

        void OverTheStreams(WorldBuild build, int n)
        {
            foreach (Run w in build.Waters)
            {
                for (int k = 0; k < w.Count; k++)
                {
                    float half = WorldBuild.BedHalf(w, k);
                    if (half <= 0f || half > 6f)
                    {
                        continue;
                    }

                    for (int i = 0; i < n; i++)
                    {
                        if ((P[i] - w.P[k]).sqrMagnitude < (half + 0.5f) * (half + 0.5f))
                        {
                            H[i] = Mathf.Min(H[i], w.H[k] - 0.30f);
                            H[i] = Mathf.Max(H[i], w.H[k] - 0.42f);
                            _ford.Add(i);
                        }
                    }
                }
            }
        }

        void Soft(int reach, int n)
        {
            var q = new float[n];
            double sum = 0;
            var pre = new double[n + 1];
            for (int i = 0; i < n; i++)
            {
                pre[i + 1] = sum += H[i];
            }

            for (int i = 0; i < n; i++)
            {
                int r = Mathf.Min(reach, Mathf.Min(i, n - 1 - i));
                q[i] = (float)((pre[i + r + 1] - pre[i - r]) / (2 * r + 1));
            }
            for (int i = 0; i < n; i++)
            {
                H[i] = q[i];
            }
        }

        readonly HashSet<int> _ford = new HashSet<int>();

        static float Tar(WorldBuild build, Vector2 p)
        {
            float best = float.MaxValue;
            float h = build.Ground.Sample(p);
            foreach (Run r in build.Roads)
            {
                for (int i = 0; i < r.Count; i++)
                {
                    float d = (r.P[i] - p).sqrMagnitude;
                    if (d < best)
                    {
                        best = d;
                        h = r.H[i];
                    }
                }
            }

            return h;
        }

        // Stretches of thirty to seventy metres, by what the slope asks for; no two alike in a row.
        void Divide() => new Division(this).Run();

        int Index(float s) => Mathf.Clamp(Mathf.RoundToInt(s / Along), 0, P.Count - 1);

        bool Climbs(float s) => H[Index(s + 6f)] >= H[Index(s - 6f)];

        // The terrain goes down under the track, and rises again to what it was a few steps to either side.
        void Shape(WorldBuild build)
        {
            for (int i = 0; i < P.Count; i += 16)
            {
                build.SignNear.Stamp(P[i], 14f);
                build.HouseNear.Stamp(P[i], 12f, -4f);
            } // no trees on it, and none so near that it cannot be seen
            for (int i = 0; i < Index(16f); i += 4)
            {
                build.SignNear.Stamp(P[i], 20f, 7f); // the board can be read from the road
            }

            build.Ground.BeginCarve();
            for (int i = 0; i < P.Count; i += 4)
            {
                if (S[i] > 5f && S[i] < Length - 5f)
                {
                    build.Ground.Stamp(P[i], H[i] - Under, Half + 0.5f, 3.4f);
                }
            }

            build.Ground.EndCarve(false);
            // Where it runs beside the road it leaves, the earth stays under the tar.
            build.Ground.BeginCarve();
            for (int r = 0; r < build.Roads.Count; r++)
            {
                Run road = build.Roads[r];
                float half = road.Way.width * 0.5f;
                float reach = half + Half + 6f;
                for (int i = 0; i < road.Count; i++)
                {
                    bool near = false;
                    foreach (bool end in new[] { false })
                    {
                        for (int k = 0; k < Mathf.Min(P.Count, 240) && !near; k += 4)
                        {
                            near = (P[end ? P.Count - 1 - k : k] - road.P[i]).sqrMagnitude < reach * reach;
                        }
                    }

                    if (near && build.OnOwnGround(r, i))
                    {
                        build.Ground.Stamp(road.P[i], road.H[i] - GroundShaper.RoadBed, half + 1.2f, 1.5f, r + 1);
                    }
                }
            }
            build.Ground.EndCarve(true);
        }

        Vector2 Side(int i)
        {
            Vector2 d = P[Mathf.Min(P.Count - 1, i + 6)] - P[Mathf.Max(0, i - 6)];
            d.Normalize();
            return new Vector2(-d.y, d.x);
        }
    }
}
