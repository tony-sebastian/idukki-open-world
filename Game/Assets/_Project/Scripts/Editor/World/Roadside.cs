using System.Collections.Generic;
using System.Linq;
using Idukki.Planning;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    /// <summary>
    /// What stands beside the roads of the hills: a breast wall of rubble masonry with a coping and weep holes where the road is cut into the slope, painted
    /// guard stones where the ground falls away on
    /// the valley side, and the slabs of a covered drain before the shops of a village. Only beside the roads that would have them, and never within reach of a
    /// junction, a house or a bridge.
    /// </summary>
    public static partial class Roadside
    {
        const float WallOut = 1.05f;
        const float Tallest = 2.3f;
        const float Foot = 0.6f;
        const float Piece = 44f;
        const float StoneOut = 0.80f;
        const float StoneEvery = 2.6f;
        const float SlabFrom = 0.14f;
        const float SlabTo = 0.74f;
        const float Tile = 2.4f;

        sealed class Shape
        {
            readonly List<Vector3> _v = new List<Vector3>();
            readonly List<Vector2> _uv = new List<Vector2>();
            readonly List<List<int>> _t = new List<List<int>>();
            public int Count => _v.Count;

            public void Quad(int part, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                while (_t.Count <= part)
                {
                    _t.Add(new List<int>());
                }

                int o = _v.Count;
                _v.AddRange(new[] { a, b, c, d });
                _uv.AddRange(new[] { ua, ub, uc, ud });
                _t[part].AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 });
            }

            /// <summary>A four-cornered piece that is seen from the side <paramref name="towards"/> points to.</summary>
            public void Facing(
                int part,
                Vector3 towards,
                Vector3 a,
                Vector3 b,
                Vector3 c,
                Vector3 d,
                Vector2 ua,
                Vector2 ub,
                Vector2 uc,
                Vector2 ud
            )
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), towards) > 0f)
                {
                    Quad(part, a, b, c, d, ua, ub, uc, ud);
                }
                else
                {
                    Quad(part, a, d, c, b, ua, ud, uc, ub);
                }
            }

            public Mesh Mesh()
            {
                var m = new Mesh { indexFormat = _v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                m.SetVertices(_v);
                m.SetUVs(0, _uv);
                m.subMeshCount = _t.Count;
                for (int i = 0; i < _t.Count; i++)
                {
                    m.SetTriangles(_t[i], i);
                }

                m.RecalculateNormals();
                m.RecalculateTangents();
                m.RecalculateBounds();
                return m;
            }
        }

        public static void Create(WorldBuild build) => new RoadsideWork(build).Run();

        // Runs of samples that are not nought, no shorter than so many metres, cut into pieces that can be hidden one by one.
        static IEnumerable<(int, int)> Stretches(float[] on, float[] way, float least)
        {
            int s = -1;
            for (int k = 0; k <= on.Length; k++)
            {
                bool yes = k < on.Length && on[k] > 0f;
                if (yes && s < 0)
                {
                    s = k;
                }

                if (yes || s < 0)
                {
                    continue;
                }

                int e = k - 1;
                if (way[e] - way[s] >= least)
                {
                    int a = s;
                    for (int i = s + 1; i <= e; i++)
                    {
                        if (way[i] - way[a] > Piece && way[e] - way[i] > 8f)
                        {
                            yield return (a, i);
                            a = i;
                        }
                    }

                    yield return (a, e);
                }
                s = -1;
            }
        }

        // Another road's tarmac is nearer than so much.
        internal static bool Beside(WorldBuild build, int own, Vector2 p, float room)
        {
            for (int r = 0; r < build.Roads.Count; r++)
            {
                if (r == own)
                {
                    continue;
                }

                Run o = build.Roads[r];
                float reach = o.Way.width * 0.5f + room;
                for (int i = 0; i < o.Count; i += 1)
                {
                    float dx = o.P[i].x - p.x;
                    if (dx > 60f || dx < -60f)
                    {
                        i += 8;
                        continue;
                    }
                    float dz = o.P[i].y - p.y;
                    if (dx * dx + dz * dz < reach * reach + 4f)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        static void Put(WorldBuild build, Transform root, string name, Shape shape, bool solid, params Material[] materials)
        {
            if (shape.Count == 0)
            {
                return;
            }

            Mesh mesh = shape.Mesh();
            build.Meshes.Add(mesh, name);
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var draw = go.AddComponent<MeshRenderer>();
            draw.sharedMaterials = materials.Take(mesh.subMeshCount).ToArray();
            draw.shadowCastingMode = solid ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (solid)
            {
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
            }

            var group = go.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(solid ? 0.055f : 0.12f, new Renderer[] { draw }) });
            group.RecalculateBounds();
        }

        static float Wall(
            WorldBuild build,
            Transform root,
            int a,
            int b,
            float[] high,
            float[] way,
            System.Func<int, Vector2> edge,
            System.Func<int, Vector2> outward,
            System.Func<int, float> up,
            Material rubble,
            Material cement,
            Material hole
        ) => new BreastWall(build, root, a, b, high, way, edge, outward, up, rubble, cement, hole).Run();

        static int Stones(
            WorldBuild build,
            Transform root,
            int a,
            int b,
            float[] way,
            System.Func<int, Vector2> at,
            System.Func<int, Vector2> outward,
            System.Func<int, float> up,
            Material white,
            Material black
        )
        {
            var shape = new Shape();
            int many = 0;
            float next = way[a] + 0.6f;
            for (int k = a; k < b; k++)
            {
                while (next < way[k + 1])
                {
                    float t = Mathf.InverseLerp(way[k], way[k + 1], next);
                    next += StoneEvery;
                    Vector2 p = Vector2.Lerp(at(k), at(k + 1), t);
                    Vector2 o = outward(k);
                    Vector2 d = new Vector2(o.y, -o.x);
                    float low = Mathf.Min(build.Ground.Sample(p), Mathf.Lerp(up(k), up(k + 1), t)) - 0.35f;
                    float high = Mathf.Lerp(up(k), up(k + 1), t) + 0.62f;
                    var rnd = new System.Random(
                        unchecked(Mathf.RoundToInt((p.x + build.Shift.x) * 7f) * 92821 ^ Mathf.RoundToInt((p.y + build.Shift.y) * 7f))
                    );
                    float lean = ((float)rnd.NextDouble() - 0.5f) * 0.07f;
                    if (rnd.Next(17) == 0)
                    {
                        continue; // one has been knocked over long ago
                    }

                    Vector3 c = new Vector3(p.x, 0f, p.y);
                    Vector3 x = new Vector3(d.x, 0f, d.y) * 0.11f;
                    Vector3 z = new Vector3(o.x, 0f, o.y) * 0.09f;
                    Vector3 tilt = new Vector3(o.x, 0f, o.y) * lean;
                    float[] bands = { low, high - 0.46f, high - 0.23f, high };
                    many++;
                    for (int q = 0; q < 3; q++)
                    {
                        Band(shape, low, c, x, z, tilt, bands, q);
                    }
                }
            }

            Put(build, root, "Guard Stones", shape, true, white, black);
            return many;
        }

        static void Band(Shape shape, float low, Vector3 c, Vector3 x, Vector3 z, Vector3 tilt, float[] bands, int q)
        {
            float y0 = bands[q];
            float y1 = bands[q + 1];
            float w0 = 1f - 0.10f * q / 3f;
            float w1 = 1f - 0.10f * (q + 1) / 3f;
            Vector3 B(float y, float w, int i) =>
                c + Vector3.up * y + tilt * ((y - low) / 1f) + (i is 0 or 3 ? -x : x) * w + (i < 2 ? -z : z) * w;
            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4;
                Vector3 face = (B(y0, w0, i) + B(y0, w0, j)) * 0.5f - (c + Vector3.up * y0 + tilt * (y0 - low));
                shape.Facing(
                    q == 1 ? 1 : 0,
                    face,
                    B(y0, w0, i),
                    B(y1, w1, i),
                    B(y1, w1, j),
                    B(y0, w0, j),
                    Vector2.zero,
                    Vector2.up,
                    Vector2.one,
                    Vector2.right
                );
            }
            if (q == 2)
            {
                shape.Facing(
                    0,
                    Vector3.up,
                    B(y1, w1, 0),
                    B(y1, w1, 1),
                    B(y1, w1, 2),
                    B(y1, w1, 3),
                    Vector2.zero,
                    Vector2.up,
                    Vector2.one,
                    Vector2.right
                );
            }
        }

        // Slabs a metre long laid across a drain, level with the tar, with the dark of the drain between them.
        static float Slabs(
            WorldBuild build,
            Transform root,
            int a,
            int b,
            float[] way,
            System.Func<int, Vector2> edge,
            System.Func<int, Vector2> outward,
            System.Func<int, float> up,
            Material cement,
            Material hole
        ) => new DrainCover(build, root, a, b, way, edge, outward, up, cement, hole).Run();
    }
}
