using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Planning
{
    /// <summary>The surfaces of roads: ribbons along them, and the round patches of junctions that are not one surface.</summary>
    public static partial class RoadSheets
    {
        /// <param name="spanStart">The strip this is a piece of (when a tile's edge cuts it) runs from here to <paramref name="spanEnd"/>: its cut ends then
        /// match the neighbour's exactly.</param>
        public static Sheet Ribbon(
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

            _ = LayPoints(r, start, width, lift, spanStart, spanEnd, byMap, n, v, uv, tri, dist);
            return new Sheet(v, uv, tri);
        }

        static float LayPoints(
            Run r,
            int start,
            float width,
            float lift,
            int spanStart,
            int spanEnd,
            bool byMap,
            int n,
            Vector3[] v,
            Vector2[] uv,
            int[] tri,
            float dist
        )
        {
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

                PictureAt(width, byMap, uv, dist, i, l, rr);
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

            return dist;
        }

        static void PictureAt(float width, bool byMap, Vector2[] uv, float dist, int i, Vector2 l, Vector2 rr)
        {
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
        }

        /// <summary>
        /// The round patch of tarmac at a junction that could not be built as one surface (one beside a bridge or culvert). Roads on a
        /// hill meet on a slope, and a road climbing to a deck is not on the same plane as the road it leaves, so the patch is not
        /// flat: its middle is at the junction's height and each point of its rim takes the height of the nearest of the junction's
        /// own roads there. That lays it flush on every one of them. Only the junction's own roads count: the other leg of a hairpin
        /// passes within reach on the map, metres higher.
        /// </summary>
        public static Sheet Disc(Junction j, List<Run> runs, float lift, int segments = 24)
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
            float HeightAt(Vector2 p) => RoadLevels.HeightOnRoads(runs, j.Nodes, p, centre, Along);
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
            return new Sheet(v, uv, tri);
        }

        /// <summary>
        /// A painted line along a road: <paramref name="offset"/> metres left of the centre line (negative is right), in dashes of
        /// <paramref name="dash"/> metres with <paramref name="gap"/> between (gap 0 for a continuous line). Dashes whose middle
        /// satisfies <paramref name="skip"/> are left out (inside junctions). Null if nothing was drawn.
        /// </summary>
        public static Sheet Stripe(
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
    }
}
