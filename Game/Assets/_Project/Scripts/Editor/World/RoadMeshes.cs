using System.Collections.Generic;
using Idukki.Planning;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>The surfaces of roads: ribbons along them, the joints of bridges, round patches.</summary>
    public static partial class RoadMeshes
    {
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

        /// <summary>
        /// The structure of a crossing, under and beside the road surface: a concrete deck slab, a parapet wall on each side, an abutment
        /// at each end set into the bank, and on river spans piers standing on the bed. A stream crossing gets the same with lower parapets
        /// (a culvert bridge). Faces have their own vertices so edges stay sharp.
        /// </summary>
        /// <param name="solid">For the physics: the rails of a river bridge as one closed wall, so that nothing thin has to stop a jeep.</param>
        public static Mesh Bridge(Run r, Crossing c, HeightField hf, bool solid = false) => new BridgeShape(r, c, hf, solid).Run();
    }
}
