using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class RoadNetwork
    {
        internal const float Cell = 32f;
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
        public static float LimitGrades(List<Run> runs) => new GradeLimit(runs).Run();

        /// <summary>Clearance from the water surface to the top of the deck: slab thickness plus room for the stream in flood.</summary>
        public static float DeckHeightAboveWater(Crossing c) => c.River ? 2.6f : 1.15f;

        internal static (int, int) Key(Vector2 p) => (Mathf.RoundToInt(p.x * 4f), Mathf.RoundToInt(p.y * 4f)); // quarter-metre grid

        /// <summary>
        /// Rolls the whole network smooth, as a road is graded before it is tarred: every point moves towards the line between its neighbours, across junctions
        /// too, so that a road has long even curves and no kinks. Points where roads meet stay one height; decks stay where they are.
        /// </summary>
        public static void Grade(List<Run> runs, List<Crossing> crossings, int passes, float only = 0f) =>
            new Grading(runs, crossings, passes, only).Run();

        const int Hairpin = 48;

        /// <summary>
        /// The map gives a road as straight lines between points; a road is built in curves. Every point moves towards the middle of its neighbours, at most
        /// <paramref name="most"/> metres from where the map has it; points shared by several roads move together, and the ends of a road stay.
        /// </summary>
        public static void RoundBends(List<Run> runs, int passes = 24, float most = 1.6f) => new Bends(runs, passes, most).Run();

        /// <summary>
        /// The structure of a crossing, under and beside the road surface: a concrete deck slab, a parapet wall on each side, an abutment
        /// at each end set into the bank, and on river spans piers standing on the bed. A stream crossing gets the same with lower parapets
        /// (a culvert bridge). Faces have their own vertices so edges stay sharp.
        /// </summary>
        /// <param name="solid">For the physics: the rails of a river bridge as one closed wall, so that nothing thin has to stop a jeep.</param>
        public static Mesh Bridge(Run r, Crossing c, HeightField hf, bool solid = false) => new BridgeShape(r, c, hf, solid).Run();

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
        ) => new PaintedStripe(r, start, end, offset, width, dash, gap, lift, skip, mine).Run();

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
    }
}
