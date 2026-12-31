using System;
using System.Collections.Generic;
using Idukki.Editor.Art;
using Idukki.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Builds the walls of the dams in the main scene: gravity dams with a road over the crest, spillway bays with radial gates between piers, a hoist platform
    /// over them and
    /// an apron below; the Idukki arch, curved both ways. Sizes are the real ones (Tools/geo/dams.py); the ground at the foot is measured.
    /// </summary>
    public static class DamBuilder
    {
        const float CrestWidth = 6.4f;
        const float ArchCrest = 7.6f;
        const float ArchFoot = 19.8f;
        const float Batter = 0.78f;
        const float Neck = 3.5f;
        const float Pier = 2.4f;
        const float Step = 3f;
        const float Rail = 1.05f;

        // Quads with their own corners, so that edges are sharp; or a sheet whose normals flow.
        sealed class Shape
        {
            public List<Vector3> V { get; } = new List<Vector3>();
            public List<Vector2> UV { get; } = new List<Vector2>();
            public List<int> T { get; } = new List<int>();
            public List<Color> C { get; } = new List<Color>();
            public List<Vector2> Flow { get; } = new List<Vector2>();

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int o = V.Count;
                V.AddRange(new[] { a, b, c, d });
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                Vector3 u = Mathf.Abs(n.y) > 0.75f ? Vector3.right : Vector3.Cross(Vector3.up, n).normalized;
                Vector3 w = Mathf.Abs(n.y) > 0.75f ? Vector3.forward : Vector3.Cross(n, u);
                foreach (Vector3 p in new[] { a, b, c, d })
                {
                    UV.Add(new Vector2(Vector3.Dot(p, u), Vector3.Dot(p, w)));
                }

                T.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 });
            }

            /// <summary>A block: its middle, its three half axes.</summary>
            public void Block(Vector3 m, Vector3 x, Vector3 y, Vector3 z)
            {
                Quad(m - x - y - z, m - x + y - z, m + x + y - z, m + x - y - z);
                Quad(m + x - y + z, m + x + y + z, m - x + y + z, m - x - y + z);
                Quad(m - x - y + z, m - x + y + z, m - x + y - z, m - x - y - z);
                Quad(m + x - y - z, m + x + y - z, m + x + y + z, m + x - y + z);
                Quad(m - x + y - z, m - x + y + z, m + x + y + z, m + x + y - z);
                Quad(m - x - y + z, m - x - y - z, m + x - y - z, m + x - y + z);
            }

            public Mesh Mesh(string name, bool turned)
            {
                if (turned)
                {
                    for (int i = 0; i < T.Count; i += 3)
                    {
                        (T[i + 1], T[i + 2]) = (T[i + 2], T[i + 1]);
                    }
                }

                var m = new Mesh { name = name, indexFormat = V.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                m.SetVertices(V);
                m.SetUVs(0, UV);
                if (C.Count > 0)
                {
                    m.SetColors(C);
                    m.SetUVs(1, Flow);
                }
                m.SetTriangles(T, 0);
                m.RecalculateNormals();
                m.RecalculateTangents();
                m.RecalculateBounds();
                return m;
            }
        }

        public static void Create(WorldPlan plan, string gen)
        {
            WorldRegion world = plan.Region;
            if (world.dams == null || world.dams.Length == 0)
            {
                return;
            }

            Transform root = new GameObject("Dams").transform;
            string folder = gen + "/Dams";
            if (!AssetDatabase.IsValidFolder(folder))
            {
                AssetDatabase.CreateFolder(gen, "Dams");
            }

            Material wall = MaterialLibrary.Pbr("M_Dam_Wall", "DamWall", 12f, new Color(0.80f, 0.79f, 0.75f), 1f, MaterialLibrary.Own);
            Material steel = MaterialLibrary.Plain("M_Dam_Steel", new Color(0.16f, 0.24f, 0.27f), 0.45f, 0.55f);
            Material paint = MaterialLibrary.Plain("M_Dam_Paint", new Color(0.78f, 0.77f, 0.70f), 0.25f);
            Material water = Rivers.Material("M_Water_Spill", 4f, 0.9f, false);
            foreach (Dam dam in world.dams)
            {
                Transform at = new GameObject(dam.name).transform;
                at.SetParent(root, false);
                Vector2 mid = dam.Point(dam.Length * 0.5f, 0f);
                at.position = plan.ToScene(mid);
                var place = at.gameObject.AddComponent<WorldPlace>();
                place.DisplayName = dam.name;
                place.Kind = "attraction";
                GameObject Part(string name, Shape s, Material m, bool collide, bool turned = false)
                {
                    if (s.V.Count == 0)
                    {
                        return null;
                    }

                    Mesh mesh = s.Mesh($"{dam.name} {name}", turned);
                    AssetDatabase.CreateAsset(mesh, $"{folder}/{dam.name} {name}.asset");
                    var go = new GameObject(name) { isStatic = true };
                    go.transform.SetParent(at, false);
                    go.transform.position = Vector3.zero;
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var draw = go.AddComponent<MeshRenderer>();
                    draw.sharedMaterial = m;
                    if (collide)
                    {
                        go.AddComponent<MeshCollider>().sharedMesh = mesh;
                    }

                    return go;
                }
                new Work(plan, dam).Build(Part, wall, steel, paint, water);
            }
            Debug.Log($"IDUKKI_DAMS {world.dams.Length} built");
        }

        sealed class Work
        {
            readonly WorldPlan _plan;
            readonly Dam _dam;
            readonly float _crest;
            readonly float _full;
            readonly float _length;
            readonly bool _arch;
            readonly float _from;
            readonly float _to;

            public Work(WorldPlan plan, Dam dam)
            {
                _plan = plan;
                _dam = dam;
                _crest = dam.crest - plan.Region.minHeight;
                _full = dam.full - plan.Region.minHeight;
                _length = dam.Length;
                _arch = dam.kind == "arch";
                _from = Ends(-1f);
                _to = Ends(1f);
            }

            float Ground(float s, float d)
            {
                Vector2 p = _dam.Point(s, d);
                return _plan.Region.Ground(p.x, p.y);
            }

            // The wall runs on into the hillside until the ground is as high as its crest.
            float Ends(float way)
            {
                float s = way < 0f ? 0f : _length;
                for (float more = 0f; more < 70f; more += 2f)
                {
                    if (Mathf.Min(Ground(s + way * more, -3f), Ground(s + way * more, 4f)) > _crest - 0.4f)
                    {
                        return s + way * (more + 3f);
                    }
                }

                return s + way * 70f;
            }

            Vector3 At(float s, float d, float y) => _plan.ToScene(_dam.Point(s, d), y);

            // How far down the wall goes at this place: into the ground, wherever its foot is.
            float Foot(float s, out float reach)
            {
                // The ground here is the valley floor carried up to the wall (GroundShaper.StandDamsClear), so the floor at the toe is what counts; past the
                // ends of the crest it is the hill itself.
                bool hill = s < 0f || s > _length;
                float low = Mathf.Min(_crest - 1f, Ground(s, -4f));
                for (float d = 0f; d <= (hill ? 24f : _dam.toe + 24f); d += 6f)
                {
                    low = Mathf.Min(low, Ground(s, d));
                }

                low -= 3f;
                reach = Face(low);
                return low;
            }

            float Half => (_arch ? ArchCrest : CrestWidth) * 0.5f;

            // The downstream face: how far out it stands at a height.
            float Face(float y)
            {
                if (!_arch)
                {
                    return Half + Mathf.Max(0f, _crest - Neck - y) * Batter;
                }

                float t = Mathf.Clamp01((_crest - y) / Mathf.Max(1f, 150f));
                return Back(y) + Mathf.Lerp(ArchCrest, ArchFoot, t);
            }

            // The upstream face: upright, but the arch bellies out against the water.
            float Back(float y)
            {
                if (!_arch)
                {
                    return -Half;
                }

                float t = Mathf.Clamp01((_crest - y) / 150f);
                return -Half - 17f * 4f * t * (1f - t) * 0.55f - 4f * t;
            }

            public void Build(
                Func<string, Shape, Material, bool, bool, GameObject> part,
                Material wall,
                Material steel,
                Material paint,
                Material water
            )
            {
                int bays = _dam.gates;
                float wide = bays * _dam.gateWidth + Mathf.Max(0, bays - 1) * Pier;
                float spill = Deepest(wide);
                float left = spill - wide * 0.5f;
                float right = spill + wide * 0.5f;
                float sill = _full - _dam.gateHeight;
                var body = new Shape();
                if (bays == 0)
                {
                    Length(body, _from, _to);
                }
                else
                {
                    Length(body, _from, left - Pier);
                    Length(body, right + Pier, _to);
                }
                var trim = new Shape();
                Parapet(trim, _from, _to, -Half + 0.15f);
                Parapet(trim, _from, _to, Half - 0.15f);
                if (bays > 0)
                {
                    Spillway(part, body, trim, steel, water, left, right, sill);
                }

                part("Wall", body, wall, true, false);
                part("Trim", trim, paint, true, false);
            }

            // The spillway stands over the deepest part of the valley, as far as the wall is long enough for it.
            float Deepest(float wide)
            {
                float best = _length * 0.5f;
                float low = float.MaxValue;
                for (float s = wide * 0.5f + 6f; s <= _length - wide * 0.5f - 6f; s += 2f)
                {
                    float g = Ground(s, _dam.toe * 0.7f) + 0.02f * Mathf.Abs(s - _length * 0.5f);
                    if (g < low)
                    {
                        low = g;
                        best = s;
                    }
                }
                return best;
            }

            void Length(Shape m, float a, float b)
            {
                if (b - a < 0.5f)
                {
                    return;
                }

                int n = Mathf.Max(1, Mathf.CeilToInt((b - a) / Step));
                const int Rows = 14;
                for (int i = 0; i < n; i++)
                {
                    float s0 = Mathf.Lerp(a, b, (float)i / n);
                    float s1 = Mathf.Lerp(a, b, (float)(i + 1) / n);
                    float f0 = Foot(s0, out _);
                    float f1 = Foot(s1, out _);
                    m.Quad(At(s0, -Half, _crest), At(s1, -Half, _crest), At(s1, Half, _crest), At(s0, Half, _crest));
                    float Y(float f, int r) =>
                        r == 1 ? Mathf.Max(f, _crest - Neck)
                        : r == 0 ? _crest
                        : Mathf.Lerp(Mathf.Max(f, _crest - Neck), f, (r - 1f) / (Rows - 1f));
                    for (int r = 0; r < Rows; r++)
                    {
                        float a0 = Y(f0, r);
                        float a1 = Y(f1, r);
                        float b0 = Y(f0, r + 1);
                        float b1 = Y(f1, r + 1);
                        if (a0 - b0 < 1e-3f && a1 - b1 < 1e-3f)
                        {
                            continue;
                        }

                        m.Quad(At(s0, Face(a0), a0), At(s1, Face(a1), a1), At(s1, Face(b1), b1), At(s0, Face(b0), b0));
                        m.Quad(At(s1, Back(a1), a1), At(s0, Back(a0), a0), At(s0, Back(b0), b0), At(s1, Back(b1), b1));
                    }
                }
                foreach ((float s, bool first) in new[] { (a, true), (b, false) }) // closed at its ends
                {
                    float f = Foot(s, out _);
                    const int R = 10;
                    for (int r = 0; r < R; r++)
                    {
                        float y0 = Mathf.Lerp(_crest, f, (float)r / R);
                        float y1 = Mathf.Lerp(_crest, f, (r + 1f) / R);
                        Vector3 p = At(s, Back(y0), y0);
                        Vector3 q = At(s, Face(y0), y0);
                        Vector3 u = At(s, Face(y1), y1);
                        Vector3 w = At(s, Back(y1), y1);
                        if (first)
                        {
                            m.Quad(p, q, u, w);
                        }
                        else
                        {
                            m.Quad(q, p, w, u);
                        }
                    }
                }
            }

            void Parapet(Shape m, float a, float b, float d)
            {
                int n = Mathf.CeilToInt((b - a) / Step);
                for (int i = 0; i < n; i++)
                {
                    float s0 = Mathf.Lerp(a, b, (float)i / n);
                    float s1 = Mathf.Lerp(a, b, (float)(i + 1) / n);
                    Vector3 p = At(s0, d, _crest);
                    Vector3 q = At(s1, d, _crest);
                    Vector3 along = (q - p) * 0.5f;
                    Vector3 up = Vector3.up * Rail * 0.5f;
                    Vector3 side = Vector3.Cross(Vector3.up, along.normalized) * 0.14f;
                    m.Block((p + q) * 0.5f + up, along, up, side);
                    m.Block((p + q) * 0.5f + Vector3.up * (Rail + 0.05f), along, Vector3.up * 0.06f, side * 1.5f);
                }
                for (float s = a + 8f; s < b; s += 24f)
                {
                    if (d > 0f)
                    {
                        Vector3 p = At(s, d, _crest + Rail);
                        m.Block(p + Vector3.up * 2.4f, Vector3.right * 0.05f, Vector3.up * 2.4f, Vector3.forward * 0.05f);
                        Vector2 way = _dam.Way(s, out _);
                        var inward = new Vector3(-way.y, 0f, way.x);
                        m.Block(
                            p + Vector3.up * 4.8f + inward * 0.6f,
                            inward * 0.65f,
                            Vector3.up * 0.05f,
                            Vector3.Cross(Vector3.up, inward) * 0.09f
                        );
                    }
                }
            }

            void Spillway(
                Func<string, Shape, Material, bool, bool, GameObject> part,
                Shape body,
                Shape trim,
                Material steel,
                Material water,
                float left,
                float right,
                float sill
            )
            {
                float width = _dam.gateWidth;
                float foot = Foot((left + right) * 0.5f, out _);
                float lip = foot + 4.5f;
                int bays = _dam.gates;
                // The ogee: over the sill, down the face, and out of a bucket at the toe that throws the water clear.
                const float Knee = 21f;
                float drop = 0.052f * Mathf.Pow(Knee, 1.85f);
                float steep = 0.052f * 1.85f * Mathf.Pow(Knee, 0.85f); // a falling jet's own curve, then straight down the face
                float Over(float d)
                {
                    float x = d + 1.5f;
                    float y =
                        x < 0f ? sill - 0.07f * x * x
                        : x < Knee ? sill - 0.052f * Mathf.Pow(x, 1.85f)
                        : sill - drop - (x - Knee) * steep;
                    return Mathf.Max(lip, y);
                }
                float end = -4f;
                while (end < _dam.toe && Over(end) > lip + 0.01f)
                {
                    end += 0.5f;
                }

                float Bucket(float d) => d <= end ? Over(d) : lip + 0.09f * (d - end) * (d - end);
                float last = end + 5.5f;
                var line = new List<float>();
                for (float d = -4f; d < last; d += 1.5f)
                {
                    line.Add(d);
                }

                line.Add(last);
                for (int i = 0; i + 1 < line.Count; i++)
                {
                    float d0 = line[i];
                    float d1 = line[i + 1];
                    body.Quad(
                        At(left - Pier, d0, Bucket(d0)),
                        At(right + Pier, d0, Bucket(d0)),
                        At(right + Pier, d1, Bucket(d1)),
                        At(left - Pier, d1, Bucket(d1))
                    );
                    foreach ((float s, float o) in new[] { (left - Pier * 0.5f, 1f), (right + Pier * 0.5f, -1f) }) // training walls down both sides
                    {
                        float h0 = Bucket(d0) + 3.4f;
                        float h1 = Bucket(d1) + 3.4f;
                        float w = Pier * 0.5f;
                        float g0 = Bucket(d0) - 6f;
                        float g1 = Bucket(d1) - 6f;
                        body.Quad(At(s - w, d0, h0), At(s + w, d0, h0), At(s + w, d1, h1), At(s - w, d1, h1));
                        body.Quad(At(s + w, d0, h0), At(s + w, d0, g0), At(s + w, d1, g1), At(s + w, d1, h1));
                        body.Quad(At(s - w, d1, h1), At(s - w, d1, g1), At(s - w, d0, g0), At(s - w, d0, h0));
                        if (i + 2 == line.Count)
                        {
                            body.Quad(At(s - w, d1, h1), At(s + w, d1, h1), At(s + w, d1, foot), At(s - w, d1, foot));
                        }
                    }
                }
                body.Quad(
                    At(left - Pier, last, Bucket(last)),
                    At(right + Pier, last, Bucket(last)),
                    At(right + Pier, last, foot),
                    At(left - Pier, last, foot)
                );
                body.Quad(
                    At(right + Pier, -4f, Bucket(-4f)),
                    At(left - Pier, -4f, Bucket(-4f)),
                    At(left - Pier, -4f, foot),
                    At(right + Pier, -4f, foot)
                );

                // Piers with round noses, the road over them, the hoists above.
                float high = _crest + 5.2f;
                for (int k = 0; k <= bays; k++)
                {
                    float s = left - Pier * 0.5f + k * (width + Pier);
                    const float Front = -7.5f;
                    const float Rear = 8.5f;
                    Vector2 way = _dam.Way(s, out _);
                    Vector3 x = new Vector3(way.x, 0f, way.y) * (Pier * 0.5f);
                    Vector3 z = new Vector3(way.y, 0f, -way.x);
                    float low = sill - 5f;
                    body.Block(
                        At(s, (Front + Rear) * 0.5f, (low + _crest) * 0.5f - 0.5f),
                        x,
                        Vector3.up * ((_crest - low) * 0.5f - 0.5f),
                        z * ((Rear - Front) * 0.5f)
                    );
                    for (int a = 0; a < 6; a++)
                    {
                        float t0 = Mathf.PI * a / 6f;
                        float t1 = Mathf.PI * (a + 1) / 6f;
                        Vector3 c = At(s, Front, 0f);
                        Vector3 p0 = c - x * Mathf.Cos(t0) - z * (Mathf.Sin(t0) * Pier * 0.5f);
                        Vector3 p1 = c - x * Mathf.Cos(t1) - z * (Mathf.Sin(t1) * Pier * 0.5f);
                        Vector3 up = Vector3.up * (_crest - 1f);
                        Vector3 down = Vector3.up * low;
                        body.Quad(p1 + up, p0 + up, p0 + down, p1 + down);
                    }
                    foreach (float d in new[] { -Half - 0.6f, -Half - 3.4f })
                    {
                        trim.Block(
                            At(s, d, (_crest + high) * 0.5f - 0.5f),
                            x * 0.35f,
                            Vector3.up * ((high - _crest) * 0.5f + 0.5f),
                            z * 0.3f
                        );
                    }
                }
                for (float s = left - Pier; s < right + Pier - 0.1f; s += width + Pier)
                {
                    float to = Mathf.Min(s + width + Pier, right + Pier);
                    Vector3 p = At(s, 0f, _crest - 0.5f);
                    Vector3 q = At(to, 0f, _crest - 0.5f);
                    Vector2 way = _dam.Way((s + to) * 0.5f, out _);
                    var z = new Vector3(way.y, 0f, -way.x);
                    body.Block((p + q) * 0.5f, (q - p) * 0.5f, Vector3.up * 0.5f, z * Half);
                    trim.Block(
                        (p + q) * 0.5f + Vector3.up * (high - _crest + 0.6f) - z * (Half + 2f),
                        (q - p) * 0.5f,
                        Vector3.up * 0.18f,
                        z * 2f
                    );
                }

                for (int k = 0; k < bays; k++)
                {
                    float s = left + width * 0.5f + k * (width + Pier);
                    Vector2 way = _dam.Way(s, out _);
                    Vector3 x = new Vector3(way.x, 0f, way.y);
                    Vector3 z = new Vector3(way.y, 0f, -way.x);
                    Vector3 up = Vector3.up;
                    float radius = _dam.gateHeight * 1.12f;
                    float axis = sill + _dam.gateHeight * 0.55f;
                    float plate = -1.2f;
                    Vector3 pin = At(s, plate + radius, axis);
                    var g = new Shape();
                    float lowest = Mathf.Asin((sill - axis) / radius);
                    float top = Mathf.Asin(Mathf.Min(0.98f, (_full + 0.35f - axis) / radius));
                    const int Curve = 12;
                    float w = width * 0.5f - 0.05f;
                    Vector3 On(float a, float r) => -z * (Mathf.Cos(a) * r) + up * (Mathf.Sin(a) * r);
                    for (int a = 0; a < Curve; a++)
                    {
                        float t0 = Mathf.Lerp(lowest, top, (float)a / Curve);
                        float t1 = Mathf.Lerp(lowest, top, (a + 1f) / Curve);
                        g.Quad(On(t1, radius) + x * w, On(t1, radius) - x * w, On(t0, radius) - x * w, On(t0, radius) + x * w);
                        g.Quad(
                            On(t1, radius - 0.1f) - x * w,
                            On(t1, radius - 0.1f) + x * w,
                            On(t0, radius - 0.1f) + x * w,
                            On(t0, radius - 0.1f) - x * w
                        );
                        if (a % 3 == 1)
                        {
                            Vector3 rib = On(t0, radius - 0.35f);
                            g.Block(rib, x * w, On(t0, 1f) * 0.25f, Vector3.Cross(x, On(t0, 1f)) * 0.08f);
                        }
                    }
                    foreach (float side in new[] { -0.72f, 0.72f })
                    {
                        foreach (float a in new[] { Mathf.Lerp(lowest, top, 0.22f), Mathf.Lerp(lowest, top, 0.78f) })
                        {
                            Vector3 far = On(a, radius - 0.3f) + x * (w * side);
                            Vector3 near = x * (w * side * 1.25f);
                            Vector3 dir = far - near;
                            Vector3 across = Vector3.Cross(dir.normalized, x).normalized;
                            g.Block((far + near) * 0.5f, dir * 0.5f, across * 0.2f, x * 0.16f);
                        }
                    }

                    foreach (float side in new[] { -0.8f, 0.8f })
                    {
                        Vector3 rope = On(lowest + 0.25f, radius + 0.06f) + x * (w * side);
                        g.Block(rope + up * ((high - axis) * 0.5f), x * 0.03f, up * ((high - axis) * 0.5f), z * 0.03f);
                    }
                    GameObject gate = part($"Gate {k + 1}", g, steel, true, false);
                    gate.transform.position = pin;
                    gate.isStatic = false;
                    trim.Block(At(s, -Half - 2f, high + 1.4f), x * 1.1f, up * 0.65f, z * 0.8f); // its winch
                    int turn = Mathf.Abs(k - bays / 2) * 2 - (k > bays / 2 ? 1 : 0); // the middle one first, then outwards (DamGate)
                    var run = new Shape();
                    var course = new List<float>();
                    for (float d = plate + 0.3f; d < last; d += 1.2f)
                    {
                        course.Add(d);
                    }

                    course.Add(last);
                    float fall = 0f;
                    Vector3 before = Vector3.zero;
                    const int Across = 7;
                    // Past the lip it flies on and falls into the river.
                    float vy = 3f,
                        vx = 9f,
                        lipY = Bucket(last);
                    for (float t = 0.12f; t < 3f; t += 0.14f)
                    {
                        float y = lipY + vy * t - 4.9f * t * t;
                        course.Add(last + vx * t);
                        if (y < Ground(s, last + vx * t) - 0.5f)
                        {
                            break;
                        }
                    }
                    for (int i = 0; i < course.Count; i++)
                    {
                        float d = course[i];
                        float t = Mathf.Max(0f, (d - last) / vx);
                        float y =
                            d <= last
                                ? Bucket(d) + Mathf.Lerp(0.75f, 0.32f, Mathf.InverseLerp(plate, 20f, d))
                                : lipY + 0.32f + vy * t - 4.9f * t * t;
                        float spread = 1f + t * 0.16f;
                        Vector3 c = At(s, d, y);
                        if (i > 0)
                        {
                            fall += Vector3.Distance(c, before);
                        }

                        before = c;
                        float speed = Mathf.Min(14f, 4f + fall * 0.35f);
                        for (int j = 0; j < Across; j++)
                        {
                            float o = (j / (Across - 1f) - 0.5f) * width * spread;
                            run.V.Add(c + x * o);
                            run.UV.Add(new Vector2(o, fall));
                            run.C.Add(new Color(0.12f, Mathf.Clamp01(0.6f + fall * 0.04f), 0f, 1f));
                            run.Flow.Add(new Vector2(z.x, z.z) * speed);
                            if (i + 1 < course.Count && j + 1 < Across)
                            {
                                int v = i * Across + j;
                                run.T.AddRange(new[] { v, v + 1, v + Across, v + 1, v + Across + 1, v + Across });
                            }
                        }
                    }
                    GameObject sheet = part(turn == 0 ? "Spill" : $"Spill {k + 1}", run, water, false, false);
                    sheet.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                    sheet.isStatic = false;
                    gate.AddComponent<DamGate>().Configure(turn, x, sheet);
                }
            }
        }
    }
}
