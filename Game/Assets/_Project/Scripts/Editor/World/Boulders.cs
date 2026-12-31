using System.Collections.Generic;
using Idukki.Editor.Art;
using Idukki.World;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Boulders: eight shapes made from a sphere, pushed in and out by noise and cut by a few flat breaks as weathered gneiss is, in two levels of detail. They
    /// lie in the rapids of
    /// rivers, in steep streams and along the off-road track, and are kept as places, sizes and turns only (World/StoneField draws them from shapes all share).
    /// </summary>
    public static class Boulders
    {
        const int Kinds = 8;
        static Mesh[] _fine;
        static Mesh[] _coarse;
        static Mesh[] _pebble;
        const float Small = 0.32f; // a stone smaller than this has a simple shape, is not seen from afar and is driven over as part of the ground

        public readonly struct Boulder
        {
            public readonly Vector3 At;
            public readonly Vector3 Size;
            public readonly Quaternion Turn;
            public readonly int Kind;

            public Boulder(Vector3 at, Vector3 size, Quaternion turn, int kind)
            {
                At = at;
                Size = size;
                Turn = turn;
                Kind = kind;
            }
        }

        static void Shapes()
        {
            if (_fine != null && _fine[0])
            {
                return;
            }

            _fine = new Mesh[Kinds];
            _coarse = new Mesh[Kinds];
            _pebble = new Mesh[Kinds];
            for (int k = 0; k < Kinds; k++)
            {
                _fine[k] = Stone(k, 9);
                _coarse[k] = Stone(k, 4);
                _pebble[k] = Stone(k, 3);
            }
        }

        static Mesh Stone(int seed, int n)
        {
            var rnd = new System.Random(seed * 977 + 5);
            var cut = new Vector4[7];
            for (int i = 0; i < cut.Length; i++)
            {
                Vector3 d = new Vector3(
                    (float)rnd.NextDouble() - 0.5f,
                    ((float)rnd.NextDouble() - 0.4f) * 0.9f,
                    (float)rnd.NextDouble() - 0.5f
                ).normalized;
                cut[i] = new Vector4(d.x, d.y, d.z, 0.62f + 0.28f * (float)rnd.NextDouble());
            }
            float o = (float)rnd.NextDouble() * 50f;
            var v = new List<Vector3>();
            var t = new List<int>();
            Vector3[] face = { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
            foreach (Vector3 up in face) // a cube blown up to a sphere: even triangles, no poles
            {
                var x = new Vector3(up.y, up.z, up.x);
                Vector3 z = Vector3.Cross(up, x);
                int at = v.Count;
                for (int j = 0; j <= n; j++)
                {
                    for (int i = 0; i <= n; i++)
                    {
                        Vector3 p = (up + (i * 2f / n - 1f) * x + (j * 2f / n - 1f) * z).normalized;
                        float r =
                            1f
                            + 0.24f * (Mathf.PerlinNoise(p.x * 1.3f + o, p.y * 1.3f + p.z * 1.1f + o) - 0.5f) * 2f
                            + 0.07f * (Mathf.PerlinNoise(p.x * 4f + o, p.z * 4f + p.y * 3f + o) - 0.5f) * 2f;
                        p *= r;
                        foreach (Vector4 c in cut)
                        {
                            float over = Vector3.Dot(p, c) - c.w;
                            if (over > 0f)
                            {
                                p -= (Vector3)c * (over * 0.88f);
                            }
                        }
                        v.Add(p * 0.5f);
                        if (i < n && j < n)
                        {
                            int a = at + j * (n + 1) + i;
                            t.AddRange(new[] { a, a + 1, a + n + 1, a + 1, a + n + 2, a + n + 1 });
                        }
                    }
                }
            }
            for (int i = 0; i < t.Count; i += 3)
            {
                Vector3 a = v[t[i]];
                Vector3 b = v[t[i + 1]];
                Vector3 c = v[t[i + 2]];
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0f)
                {
                    (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
                }
            }
            var m = new Mesh();
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            Vector3[] nrm = m.normals;
            var same = new Dictionary<Vector3Int, Vector3>();
            Vector3Int Key(Vector3 p) => Vector3Int.RoundToInt(p * 2000f);
            for (int i = 0; i < nrm.Length; i++)
            {
                same.TryGetValue(Key(v[i]), out Vector3 s);
                same[Key(v[i])] = s + nrm[i];
            }
            for (int i = 0; i < nrm.Length; i++)
            {
                nrm[i] = same[Key(v[i])].normalized;
            }

            m.normals = nrm;
            return m; // no seams between the six faces
        }

        /// <summary>One at a place: sunk a third into the ground.</summary>
        public static Boulder On(WorldBuild build, Vector2 p, float size, System.Random rnd)
        {
            float R() => (float)rnd.NextDouble();
            var s = new Vector3(size * (0.8f + 0.5f * R()), size * (0.55f + 0.35f * R()), size * (0.8f + 0.5f * R()));
            return new Boulder(
                new Vector3(p.x, build.Ground.Sample(p) + s.y * (0.05f + 0.22f * R()), p.y),
                s,
                Quaternion.Euler((R() - 0.5f) * 30f, R() * 360f, (R() - 0.5f) * 30f),
                rnd.Next(Kinds)
            );
        }

        /// <summary>In the rapids and along the banks of the rivers, and in streams that fall steeply. None on a road or under a bridge's deck.</summary>
        public static List<Boulder> InTheWater(WorldBuild build)
        {
            var all = new List<Boulder>();
            foreach (Run w in build.Waters)
            {
                bool river = w.Way.cls == "river";
                for (int i = 4; i + 4 < w.Count; i++)
                {
                    float half = WorldBuild.BedHalf(w, i);
                    if (half <= 0f || !build.Owns(w.P[i]))
                    {
                        continue;
                    }

                    Vector2 world = w.P[i] + build.Shift;
                    var rnd = new System.Random(unchecked(Mathf.RoundToInt(world.x) * 92821 ^ Mathf.RoundToInt(world.y) * 68917));
                    float fall = (w.H[i - 4] - w.H[i + 4]) / 16f;
                    float many = river ? 0.18f + 5.0f * Mathf.Clamp01(fall * 9f) : Mathf.Clamp01((fall - 0.05f) * 6f) * 1.3f;
                    Vector2 along = (w.P[i + 1] - w.P[i - 1]).normalized;
                    Vector2 side = new Vector2(-along.y, along.x);
                    for (float k = (float)rnd.NextDouble(); k < many; k++)
                    {
                        float u = ((float)rnd.NextDouble() * 2f - 1f);
                        u = Mathf.Sign(u) * Mathf.Pow(Mathf.Abs(u), 0.7f);
                        Vector2 p =
                            w.P[i] + side * (u * (half + WorldBuild.BankReach(w) * 0.55f)) + along * ((float)rnd.NextDouble() - 0.5f) * 3f;
                        float size = river
                            ? 0.5f + 2.4f * Mathf.Pow((float)rnd.NextDouble(), 2.2f)
                            : 0.25f + 0.9f * Mathf.Pow((float)rnd.NextDouble(), 2f);
                        if (build.RoadNear.Distance(p) < 7f + size || build.HouseNear.Distance(p) < 8f)
                        {
                            continue;
                        }

                        if (river && Mathf.Abs(u) < 0.75f)
                        {
                            size = Mathf.Max(size, 1.1f);
                        }

                        all.Add(On(build, p, size, rnd));
                    }
                }
            }
            return all;
        }

        /// <summary>Crags on the steep sides of the gorge under an arch dam: broad blocks sunk deep into the slope.</summary>
        public static void InTheGorge(WorldBuild build, List<Boulder> into)
        {
            if (build.Plan.Region.dams == null)
            {
                return;
            }

            foreach (Dam dam in build.Plan.Region.dams)
            {
                if (dam.kind != "arch")
                {
                    continue;
                }

                float length = dam.Length;
                for (float s = -70f; s < length + 70f; s += 7f)
                {
                    for (float d = 14f; d < dam.toe + 190f; d += 7f)
                    {
                        var rnd = new System.Random(unchecked(Mathf.RoundToInt(s) * 92821 ^ Mathf.RoundToInt(d) * 68917));
                        float R() => (float)rnd.NextDouble();
                        Vector2 p = build.Local(dam.Point(s + (R() - 0.5f) * 6f, d + (R() - 0.5f) * 6f));
                        if (!build.Owns(p))
                        {
                            continue;
                        }

                        float slope = build.Ground.SlopeDegrees(p);
                        bool under = d < dam.toe + 90f && s > -10f && s < length + 10f;
                        if (
                            R()
                                > (
                                    under ? 0.42f
                                    : slope < 27f ? 0f
                                    : (slope - 20f) / 26f
                                )
                            || build.RoadNear.Distance(p) < 12f
                            || build.HouseNear.Distance(p) < 14f
                        )
                        {
                            continue;
                        }

                        float e = 2f;
                        Vector3 up = new Vector3(
                            build.Ground.Sample(p - new Vector2(e, 0f)) - build.Ground.Sample(p + new Vector2(e, 0f)),
                            2f * e,
                            build.Ground.Sample(p - new Vector2(0f, e)) - build.Ground.Sample(p + new Vector2(0f, e))
                        ).normalized;
                        float size = 1.8f + 3.4f * R() * R();
                        var half = new Vector3(size * (0.9f + 0.7f * R()), size * (0.45f + 0.3f * R()), size * (0.9f + 0.7f * R()));
                        into.Add(
                            new Boulder(
                                new Vector3(p.x, build.Ground.Sample(p), p.y) - up * (half.y * 0.35f),
                                half,
                                Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0f, R() * 360f, 0f),
                                rnd.Next(Kinds)
                            )
                        );
                    }
                }
            }
        }

        /// <summary>How large the stones of a class are, in metres: the pattern of the rock is as coarse on a big one as on a small one, so each class has
        /// meshes of its own.</summary>
        static readonly float[] Classes = { 0.30f, 0.65f, 1.15f, 2.0f };
        static StoneField.Shape[] _shared;

        // The shapes the whole world shares, in one asset file: eight kinds in four classes.
        static StoneField.Shape[] Shared()
        {
            string path = WorldBuild.Gen + "/Boulder_Shapes.asset";
            if (_shared != null && _shared[0].Near && AssetDatabase.LoadAssetAtPath<Object>(path))
            {
                return _shared;
            }

            Shapes();
            _shared = new StoneField.Shape[Kinds * Classes.Length];
            bool first = true;
            Mesh Keep(Mesh m, string name)
            {
                m.name = name;
                if (first)
                {
                    AssetDatabase.DeleteAsset(path);
                    AssetDatabase.CreateAsset(m, path);
                    first = false;
                }
                else
                {
                    AssetDatabase.AddObjectToAsset(m, path);
                }

                return m;
            }
            Mesh Sized(Mesh from, float size)
            {
                Vector3[] v = from.vertices;
                Vector3[] n = from.normals;
                var uv = new Vector2[v.Length];
                for (int i = 0; i < v.Length; i++)
                {
                    Vector3 l = v[i] * size;
                    Vector3 a = new Vector3(Mathf.Abs(n[i].x), Mathf.Abs(n[i].y), Mathf.Abs(n[i].z));
                    uv[i] =
                        a.y > a.x && a.y > a.z ? new Vector2(l.x, l.z)
                        : a.x > a.z ? new Vector2(l.z, l.y)
                        : new Vector2(l.x, l.y);
                }
                var m = new Mesh
                {
                    vertices = v,
                    normals = n,
                    uv = uv,
                    triangles = from.triangles,
                };
                m.RecalculateTangents();
                m.RecalculateBounds();
                return m;
            }
            // The body needs no seams and no pattern: every corner once.
            Mesh Plain(Mesh from)
            {
                var at = new Dictionary<Vector3Int, int>();
                var v = new List<Vector3>();
                Vector3[] old = from.vertices;
                var to = new int[old.Length];
                for (int i = 0; i < old.Length; i++)
                {
                    Vector3Int k = Vector3Int.RoundToInt(old[i] * 2000f);
                    if (!at.TryGetValue(k, out to[i]))
                    {
                        at[k] = to[i] = v.Count;
                        v.Add(old[i]);
                    }
                }
                int[] t = from.triangles;
                for (int i = 0; i < t.Length; i++)
                {
                    t[i] = to[t[i]];
                }

                var m = new Mesh();
                m.SetVertices(v);
                m.SetTriangles(t, 0);
                m.RecalculateBounds();
                return m;
            }
            for (int k = 0; k < Kinds; k++)
            {
                Mesh body = Keep(Plain(_coarse[k]), "Body_" + k);
                for (int c = 0; c < Classes.Length; c++)
                {
                    bool little = c == 0;
                    _shared[c * Kinds + k] = new StoneField.Shape
                    {
                        Near = Keep(Sized(little ? _pebble[k] : _fine[k], Classes[c]), $"Near_{k}_{c}"),
                        Far = Keep(Sized(little ? _pebble[k] : _coarse[k], Classes[c]), $"Far_{k}_{c}"),
                        Body = body,
                    };
                }
            }
            AssetDatabase.SaveAssets();
            return _shared;
        }

        public static void Create(WorldBuild build, List<Boulder> stones, string name)
        {
            if (stones.Count == 0)
            {
                return;
            }

            Debug.Log($"IDUKKI_BOULDERS {name} {build.SceneName}: {stones.Count}");
            Material rock = MaterialLibrary.Pbr("M_Boulder", "RockFace", 1.7f, new Color(0.60f, 0.57f, 0.52f));
            if (!rock.enableInstancing)
            {
                rock.enableInstancing = true;
                EditorUtility.SetDirty(rock);
            }
            var all = new StoneField.Stone[stones.Count];
            for (int i = 0; i < all.Length; i++)
            {
                Boulder b = stones[i];
                float wide = Mathf.Max(b.Size.x, b.Size.z);
                float size = (b.Size.x + b.Size.y + b.Size.z) / 3f;
                int c = 1;
                if (wide < Small)
                {
                    c = 0;
                }
                else
                {
                    for (int k = 2; k < Classes.Length; k++)
                    {
                        if (Mathf.Abs(size - Classes[k]) < Mathf.Abs(size - Classes[c]))
                        {
                            c = k;
                        }
                    }
                }

                all[i] = new StoneField.Stone
                {
                    At = b.At,
                    Size = b.Size,
                    Turn = b.Turn,
                    Shape = (byte)(c * Kinds + b.Kind),
                    Solid = c > 0,
                };
            }
            new GameObject(name).AddComponent<StoneField>().Configure(all, Shared(), rock);
        }
    }
}
