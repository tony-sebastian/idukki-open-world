using System.Linq;
using Idukki.Editor.Art;
using Idukki.Rules.Water;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    /// <summary>
    /// How wide each river and stream is, and its surface. The map gives only a line and a kind. Water gathers on its way down, so a stream grows with the
    /// length of
    /// all the streams above it; a road that runs beside it holds it back, a road that crosses it gets a longer bridge.
    /// </summary>
    public static class Rivers
    {
        public const int Across = 9; // points across the surface

        internal static (int, int) Key(Vector2 p) => (Mathf.RoundToInt(p.x * 2f), Mathf.RoundToInt(p.y * 2f));

        /// <summary>How deep the bed is cut under the surface: pools and shallows by turns, deeper where it is wide. By the place in the world, so both sides
        /// of a seam agree.</summary>
        public static float Depth(Run water, int i, Vector2 shift)
        {
            Vector2 p = water.P[i] + shift;
            float pool = Mathf.PerlinNoise(p.x * 0.017f + 40f, p.y * 0.017f + 90f);
            return water.Way.cls == "river" ? RiverSize.RiverDepth(pool) : RiverSize.StreamDepth(WorldBuild.BedHalf(water, i), pool);
        }

        /// <summary>
        /// The surface of a stretch, bank to bank. For the shader each point carries how deep the water is there (red), how white it runs (green), and the
        /// current.
        /// </summary>
        public static Mesh Surface(WorldBuild build, Run water, int start, int end, int spanStart, int spanEnd)
        {
            int across = Across;
            int n = end - start + 1;
            var v = new Vector3[n * across];
            var c = new Color[v.Length];
            var uv = new Vector2[v.Length];
            var flow = new Vector2[v.Length];
            var t = new int[(n - 1) * (across - 1) * 6];
            float gone = water.Gone;
            for (int i = 1; i <= start; i++)
            {
                gone += Vector2.Distance(water.P[i], water.P[i - 1]);
            }
            // A stream that comes from no other water comes out of the ground: a thread at first, not a sheet cut off square.
            bool poured = Waterfall.Feeds(build, water.P[0]),
                spring =
                    water.Way.cls != "river"
                    && !poured
                    && !build.Waters.Any(o => o != water && o.P.Any(q => (q - water.P[0]).sqrMagnitude < 64f));
            float head = 0f;
            for (int i = 1; i <= start && head < 12f; i++)
            {
                head += Vector2.Distance(water.P[i], water.P[i - 1]);
            }

            for (int k = 0; k < n; k++)
            {
                int s = start + k;
                if (k > 0)
                {
                    float step = Vector2.Distance(water.P[s], water.P[s - 1]);
                    gone += step;
                    head += step;
                }
                float grown = spring ? Mathf.SmoothStep(0f, 1f, head / 8f) : 1f;
                float calm = poured ? Mathf.SmoothStep(0f, 1f, head / 18f) : 1f;
                int a = Mathf.Max(spanStart, s - 2);
                int b = Mathf.Min(spanEnd, s + 2);
                Vector2 along = water.P[b] - water.P[a];
                float run = Mathf.Max(0.1f, along.magnitude);
                float slope = Mathf.Max(0f, water.H[a] - water.H[b]) / run;
                along /= run;
                int up = Mathf.Max(0, s - 6);
                int low = Mathf.Min(water.Count - 1, s + 6);
                // how white it runs does not change from one step to the next
                float wide = Mathf.Max(0f, water.H[up] - water.H[low]) / Mathf.Max(0.1f, (water.P[up] - water.P[low]).magnitude);
                float bed = WorldBuild.BedHalf(water, s);
                float half = (bed + WorldBuild.BankReach(water)) * Mathf.Lerp(0.03f, 1f, grown);
                float speed = Idukki.Rules.Water.WaterCourse.Speed(slope, bed);
                float white = Mathf.Clamp01(Mathf.InverseLerp(0.045f, 0.30f, wide)) * 0.95f + Mathf.Clamp01((speed - 2f) * 0.22f);
                white *= grown * calm;
                float level = water.H[s];
                LayAcross(build, water, across, n, v, c, uv, flow, t, gone, k, s, along, half, speed, white, level);
            }
            Mesh m = MeshOf(v, c, uv, flow, t);
            return m;
        }

        static Mesh MeshOf(Vector3[] v, Color[] c, Vector2[] uv, Vector2[] flow, int[] t)
        {
            var m = new Mesh
            {
                indexFormat = v.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16,
                vertices = v,
                colors = c,
                uv = uv,
                uv2 = flow,
                triangles = t,
            };
            m.RecalculateNormals();
            if (m.normals.Length > 0 && m.normals[m.normals.Length / 2].y < 0f)
            {
                System.Array.Reverse(t);
                m.triangles = t;
                m.RecalculateNormals();
            }
            m.RecalculateBounds();
            return m;
        }

        static void LayAcross(
            WorldBuild build,
            Run water,
            int across,
            int n,
            Vector3[] v,
            Color[] c,
            Vector2[] uv,
            Vector2[] flow,
            int[] t,
            float gone,
            int k,
            int s,
            Vector2 along,
            float half,
            float speed,
            float white,
            float level
        )
        {
            for (int j = 0; j < across; j++)
            {
                float side = (j / (across - 1f) * 2f - 1f);
                float off = side * half;
                Vector2 p = water.P[s] + new Vector2(-along.y, along.x) * -off;
                int o = k * across + j;
                v[o] = new Vector3(p.x, level, p.y);
                float deep = Mathf.Max(0f, level - build.Ground.Sample(p));
                float slow = 1f - 0.75f * Mathf.Abs(side);
                c[o] = new Color(Mathf.Clamp01(deep / 4f), white * Mathf.Lerp(0.55f, 1f, slow), 0f, 1f);
                uv[o] = new Vector2(off, gone);
                flow[o] = along * speed * slow;
                if (k + 1 < n && j + 1 < across)
                {
                    int q = (k * (across - 1) + j) * 6;
                    t[q] = o;
                    t[q + 1] = o + 1;
                    t[q + 2] = o + across;
                    t[q + 3] = o + 1;
                    t[q + 4] = o + across + 1;
                    t[q + 5] = o + across;
                }
            }
        }

        /// <summary>The layer of every water surface: the mirror (Rendering/WaterMirror) does not draw water in water.</summary>
        public const int WaterLayer = 4;

        public static Material Material(string name, float metresPerTile, float strength, bool still)
        {
            var m = new Material(Shader.Find("Idukki/Water"));
            m.SetTexture("_Ripples", MaterialLibrary.Load<Texture2D>("Assets/_Project/Art/Environment/T_Water_Ripples_Normal.png"));
            m.SetFloat("_RippleScale", metresPerTile);
            m.SetFloat("_RippleStrength", strength);
            m.SetFloat("_Still", still ? 1f : 0f);
            return MaterialLibrary.Save(m, name);
        }

        internal static Material Sprite(string name, string texture)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Simple Lit"));
            m.SetTexture("_BaseMap", MaterialLibrary.Load<Texture2D>("Assets/_Project/Art/Effects/" + texture + ".png"));
            m.SetFloat("_Surface", 1f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetFloat("_Smoothness", 0.4f);
            m.renderQueue = (int)RenderQueue.Transparent + 20;
            return MaterialLibrary.Save(m, name);
        }
    }
}
