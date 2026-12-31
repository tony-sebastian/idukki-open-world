using System;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// One dam, as Tools/geo/dams.py wrote it: the line of its crest (downstream on the right-hand side), its levels in metres above the sea, its gates.
    /// </summary>
    [Serializable]
    public sealed class Dam
    {
        public string name;
        public string ml;
        public string kind;
        public int gates;
        public float gateWidth;
        public float gateHeight;
        public float crest;
        public float full;
        public float toe;
        public float[] pts;

        public int Count => pts.Length / 2;

        public Vector2 P(int i) => new Vector2(pts[i * 2], pts[i * 2 + 1]);

        public float Length
        {
            get
            {
                float l = 0f;
                for (int i = 1; i < Count; i++)
                {
                    l += Vector2.Distance(P(i), P(i - 1));
                }

                return l;
            }
        }

        /// <summary>How far along the crest a point is (it may lie past an end) and how far downstream of it (negative: on the lake's side).</summary>
        public void Place(Vector2 p, out float along, out float down)
        {
            float best = float.MaxValue;
            float at = 0f;
            along = down = 0f;
            int last = Count - 2;
            for (int k = 0; k <= last; k++)
            {
                Vector2 a = P(k);
                Vector2 ab = P(k + 1) - a;
                float l = ab.magnitude;
                ab /= l;
                Vector2 r = p - a;
                float t = Vector2.Dot(r, ab);
                float u = Mathf.Clamp(t, k == 0 ? float.MinValue : 0f, k == last ? float.MaxValue : l);
                Vector2 o = r - ab * u;
                float q = o.sqrMagnitude;
                if (q < best)
                {
                    best = q;
                    along = at + u;
                    down = Mathf.Sqrt(q) * Mathf.Sign(o.x * ab.y - o.y * ab.x);
                }
                at += l;
            }
        }

        /// <summary>The point so far along the crest and so far downstream of it; past the ends it goes straight on.</summary>
        public Vector2 Point(float along, float down)
        {
            Vector2 way = Way(along, out Vector2 on);
            return on + new Vector2(way.y, -way.x) * down;
        }

        /// <summary>The direction of the crest there, smooth from one piece to the next.</summary>
        public Vector2 Way(float along, out Vector2 on)
        {
            float at = 0f;
            for (int k = 0; k + 1 < Count; k++)
            {
                Vector2 a = P(k);
                Vector2 b = P(k + 1);
                float l = Vector2.Distance(a, b);
                if (along > at + l && k + 2 < Count)
                {
                    at += l;
                    continue;
                }
                float t = (along - at) / l;
                if (t < 0f || t > 1f || Count == 2)
                {
                    on = a + (b - a) * t;
                    return (b - a).normalized;
                }
                Vector2 before = k > 0 ? P(k - 1) : a * 2f - b;
                Vector2 after = k + 2 < Count ? P(k + 2) : b * 2f - a; // a smooth curve through the points of the crest
                on = a + 0.5f * t * (b - before + t * (2f * before - 5f * a + 4f * b - after + t * (3f * (a - b) + after - before)));
                return (
                    0.5f * (b - before + 2f * t * (2f * before - 5f * a + 4f * b - after) + 3f * t * t * (3f * (a - b) + after - before))
                ).normalized;
            }
            on = P(Count - 1);
            return (P(Count - 1) - P(Count - 2)).normalized;
        }

        /// <summary>On the dry side, where the wall stands or the valley under it: no lake reaches here.</summary>
        public bool Below(Vector2 p, float further = 40f)
        {
            Place(p, out float s, out float d);
            return d > 0f && d < toe + further && s > -12f && s < Length + 12f;
        }
    }
}
