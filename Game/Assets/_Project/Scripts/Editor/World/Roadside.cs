using System.Collections.Generic;
using System.Linq;
using Idukki.Editor.Art;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    /// <summary>
    /// What stands beside the roads of the hills: a breast wall of rubble masonry with a coping and weep holes where the road is cut into the slope, painted guard stones where the ground falls away on
    /// the valley side, and the slabs of a covered drain before the shops of a village. Only beside the roads that would have them, and never within reach of a junction, a house or a bridge.
    /// </summary>
    public static class Roadside
    {
        const float WallOut = 1.05f,
            Tallest = 2.3f,
            Foot = 0.6f,
            Piece = 44f,
            StoneOut = 0.80f,
            StoneEvery = 2.6f,
            SlabFrom = 0.14f,
            SlabTo = 0.74f,
            Tile = 2.4f;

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

        public static void Create(WorldBuild build)
        {
            Material rubble = MaterialLibrary.Pbr("M_Rubble_Wall", "RubbleMasonry", 1f, new Color(0.80f, 0.78f, 0.74f)),
                cement = MaterialLibrary.Pbr("M_Roadside_Cement", "WornConcrete", 1f, new Color(0.62f, 0.61f, 0.58f)),
                hole = MaterialLibrary.Plain("M_Weep_Hole", new Color(0.03f, 0.03f, 0.03f), 0.1f),
                white = MaterialLibrary.Plain("M_Guard_White", new Color(0.72f, 0.71f, 0.67f), 0.25f),
                black = MaterialLibrary.Plain("M_Guard_Black", new Color(0.045f, 0.045f, 0.048f), 0.3f);
            Transform root = new GameObject("Roadside").transform;
            float walls = 0f;
            int stones = 0;
            float slabs = 0f;
            List<Vector2> shops = build.Sites.Where(s => s.Shop).Select(s => s.P).ToList();
            Vector2[] trail =
                OffRoadTrail.Laid.Length > 1
                    ? new[] { OffRoadTrail.Laid[0] - build.Shift, OffRoadTrail.Laid[^1] - build.Shift }
                    : new Vector2[0];
            for (int r = 0; r < build.Roads.Count; r++)
            {
                Run road = build.Roads[r];
                if (!WorldBuild.Paved(road))
                {
                    continue;
                }

                bool main = road.Way.width >= 4.4f && road.Way.cls is "primary" or "secondary" or "tertiary" or "unclassified";
                float half = road.Way.width * 0.5f;
                foreach (var (from, to) in RoadNetwork.Spans(road, build.InJunction[r]))
                {
                    foreach (var (start, end) in build.Own(road, from, to))
                    {
                        int n = end - start + 1;
                        if (n < 4)
                        {
                            continue;
                        }

                        var side = new Vector2[n];
                        var way = new float[n];
                        for (int k = 0; k < n; k++)
                        {
                            int i = start + k;
                            Vector2 d = (road.P[Mathf.Min(to, i + 1)] - road.P[Mathf.Max(from, i - 1)]).normalized;
                            side[k] = new Vector2(-d.y, d.x);
                            if (k > 0)
                            {
                                way[k] = way[k - 1] + Vector2.Distance(road.P[i], road.P[i - 1]);
                            }
                        }
                        for (int s = -1; s <= 1; s += 2)
                        {
                            Vector2 Out(int k, float off) => road.P[start + k] + side[k] * (s * (half + off));
                            float Up(int k) => road.H[start + k];
                            bool Free(int k, float house)
                            {
                                int i = start + k;
                                Vector2 p = Out(k, 1f);
                                return i - from > 2
                                    && to - i > 2
                                    && build.OnOwnGround(r, i)
                                    && build.HouseNear.Distance(p) > house
                                    && build.WaterNear.Distance(p) > 9f
                                    && build.SignNear.Distance(p) > 5f
                                    && !trail.Any(t => (t - p).sqrMagnitude < 26f * 26f)
                                    && !Beside(build, r, p, 1.4f);
                            }
                            if (main)
                            {
                                // The wall, where the hill rises beside the road: in stretches, as money for it was found.
                                var high = new float[n];
                                for (int k = 0; k < n; k++)
                                {
                                    Vector2 world = Out(k, 0f) + build.Shift;
                                    float rise = build.Ground.Sample(Out(k, 2.6f)) - Up(k);
                                    if (rise > 0.75f && Mathf.PerlinNoise(world.x / 90f + 17f, world.y / 90f + 41f) > 0.46f && Free(k, 13f))
                                    {
                                        high[k] = Mathf.Clamp(build.Ground.Sample(Out(k, 2.1f)) - Up(k) + 0.35f, 0.7f, Tallest);
                                    }
                                }
                                foreach ((int a, int b) in Stretches(high, way, 10f))
                                {
                                    walls += Wall(
                                        build,
                                        root,
                                        road,
                                        a,
                                        b,
                                        high,
                                        way,
                                        k => Out(k, 0f),
                                        k => side[k] * s,
                                        Up,
                                        rubble,
                                        cement,
                                        hole
                                    );
                                }
                                // The guard stones, where it falls.
                                var drops = new float[n];
                                for (int k = 0; k < n; k++)
                                {
                                    if (
                                        Up(k) - Mathf.Min(build.Ground.Sample(Out(k, 3f)), build.Ground.Sample(Out(k, 5f))) > 1.5f
                                        && Up(k) - build.Ground.Sample(Out(k, StoneOut)) < 0.7f
                                        && Free(k, 14f)
                                    )
                                    {
                                        drops[k] = 1f;
                                    }
                                }

                                foreach ((int a, int b) in Stretches(drops, way, 7f))
                                {
                                    stones += Stones(
                                        build,
                                        root,
                                        road,
                                        a,
                                        b,
                                        way,
                                        k => Out(k, StoneOut),
                                        k => side[k] * s,
                                        Up,
                                        white,
                                        black
                                    );
                                }
                            }
                            if (shops.Count > 0)
                            {
                                var near = new float[n];
                                for (int k = 0; k < n; k++)
                                {
                                    Vector2 p = Out(k, 3f);
                                    if (
                                        start + k - from > 1
                                        && to - start - k > 1
                                        && build.OnOwnGround(r, start + k)
                                        && shops.Any(q => (q - p).sqrMagnitude < 9f * 9f)
                                        && !Beside(build, r, Out(k, 0.5f), 0.4f)
                                    )
                                    {
                                        near[k] = 1f;
                                    }
                                }
                                foreach ((int a, int b) in Stretches(near, way, 5f))
                                {
                                    slabs += Slabs(build, root, road, a, b, way, k => Out(k, 0f), k => side[k] * s, Up, cement, hole);
                                }
                            }
                        }
                    }
                }
            }
            if (root.childCount == 0)
            {
                Object.DestroyImmediate(root.gameObject);
            }

            Debug.Log($"IDUKKI_ROADSIDE {build.SceneName}: {walls:0} m of walls, {stones} guard stones, {slabs:0} m of covered drain");
        }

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
            Run road,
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
        )
        {
            var shape = new Shape();
            Vector3 At(int k, float off, float y)
            {
                Vector2 p = edge(k) + outward(k) * off;
                return new Vector3(p.x, y, p.y);
            }
            Vector3 Back(int k)
            {
                Vector2 o = outward(k);
                return new Vector3(-o.x, 0f, -o.y);
            }
            // As high as the lowest of its neighbours nearly, so that the coping runs in long lines; low at both ends.
            float Top(int k)
            {
                float h = 0f;
                int c = 0;
                for (int i = Mathf.Max(a, k - 3); i <= Mathf.Min(b, k + 3); i++)
                {
                    h += high[i];
                    c++;
                }
                h /= Mathf.Max(1, c);
                return up(k) + Mathf.Lerp(0.35f, h, Mathf.Clamp01(Mathf.Min(way[k] - way[a], way[b] - way[k]) / 3.5f + 0.15f));
            }
            for (int k = a; k < b; k++)
            {
                int m = k + 1;
                float t0 = Top(k),
                    t1 = Top(m),
                    f0 = up(k) - Foot,
                    f1 = up(m) - Foot,
                    u0 = way[k] / Tile,
                    u1 = way[m] / Tile;
                Vector3 to = Back(k);
                shape.Facing(
                    0,
                    to,
                    At(k, WallOut, f0),
                    At(k, WallOut + 0.14f, t0),
                    At(m, WallOut + 0.14f, t1),
                    At(m, WallOut, f1),
                    new Vector2(u0, 0f),
                    new Vector2(u0, (t0 - f0) / Tile),
                    new Vector2(u1, (t1 - f1) / Tile),
                    new Vector2(u1, 0f)
                );
                // The coping: a lip towards the road, and back over the earth behind.
                float lip = WallOut + 0.08f,
                    back = WallOut + 1.0f;
                shape.Facing(
                    1,
                    to,
                    At(k, lip, t0 - 0.02f),
                    At(k, lip, t0 + 0.09f),
                    At(m, lip, t1 + 0.09f),
                    At(m, lip, t1 - 0.02f),
                    new Vector2(way[k], 0f),
                    new Vector2(way[k], 0.11f),
                    new Vector2(way[m], 0.11f),
                    new Vector2(way[m], 0f)
                );
                shape.Facing(
                    1,
                    Vector3.up,
                    At(k, lip, t0 + 0.09f),
                    At(k, back, t0 + 0.07f),
                    At(m, back, t1 + 0.07f),
                    At(m, lip, t1 + 0.09f),
                    new Vector2(way[k], 0f),
                    new Vector2(way[k], 0.9f),
                    new Vector2(way[m], 0.9f),
                    new Vector2(way[m], 0f)
                );
                shape.Facing(
                    1,
                    -to,
                    At(k, back, t0 + 0.07f),
                    At(k, back, t0 - 0.7f),
                    At(m, back, t1 - 0.7f),
                    At(m, back, t1 + 0.07f),
                    new Vector2(way[k], 0f),
                    new Vector2(way[k], 0.7f),
                    new Vector2(way[m], 0.7f),
                    new Vector2(way[m], 0f)
                );
            }
            foreach (int k in new[] { a, b })
            {
                Vector2 o = outward(k),
                    d = new Vector2(o.y, -o.x);
                int next = k == a ? a + 1 : b - 1;
                Vector2 off = edge(k) - edge(next);
                if (Vector2.Dot(d, off) < 0f)
                {
                    d = -d;
                }

                shape.Facing(
                    0,
                    new Vector3(d.x, 0f, d.y),
                    At(k, WallOut, up(k) - Foot),
                    At(k, WallOut + 0.14f, Top(k) + 0.09f),
                    At(k, WallOut + 1.0f, Top(k) + 0.07f),
                    At(k, WallOut + 1.0f, up(k) - Foot),
                    Vector2.zero,
                    new Vector2(0f, 0.5f),
                    new Vector2(0.45f, 0.5f),
                    new Vector2(0.45f, 0f)
                );
            }
            // Weep holes: short pipes in two rows, every couple of metres.
            float next_ = way[a] + 1.2f;
            int row = 0;
            for (int k = a; k < b; k++)
            {
                while (next_ < way[k + 1])
                {
                    float t = Mathf.InverseLerp(way[k], way[k + 1], next_),
                        y = Mathf.Lerp(up(k), up(k + 1), t) + (row++ % 2 == 0 ? 0.38f : 0.95f),
                        top = Mathf.Lerp(Top(k), Top(k + 1), t);
                    next_ += 1.15f;
                    if (y > top - 0.25f)
                    {
                        continue;
                    }

                    float lean = Mathf.InverseLerp(up(k) - Foot, top, y) * 0.14f - 0.006f;
                    Vector3 c = Vector3.Lerp(At(k, WallOut + lean, 0f), At(k + 1, WallOut + lean, 0f), t);
                    c.y = y;
                    Vector3 along = (At(k + 1, 0f, 0f) - At(k, 0f, 0f)).normalized * 0.04f,
                        h = Vector3.up * 0.04f;
                    shape.Facing(
                        2,
                        Back(k),
                        c - along - h,
                        c - along + h,
                        c + along + h,
                        c + along - h,
                        Vector2.zero,
                        Vector2.up,
                        Vector2.one,
                        Vector2.right
                    );
                }
            }

            Put(build, root, "Breast Wall", shape, true, rubble, cement, hole);
            return way[b] - way[a];
        }

        static int Stones(
            WorldBuild build,
            Transform root,
            Run road,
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
                    Vector2 p = Vector2.Lerp(at(k), at(k + 1), t),
                        o = outward(k),
                        d = new Vector2(o.y, -o.x);
                    float low = Mathf.Min(build.Ground.Sample(p), Mathf.Lerp(up(k), up(k + 1), t)) - 0.35f,
                        high = Mathf.Lerp(up(k), up(k + 1), t) + 0.62f;
                    var rnd = new System.Random(
                        unchecked(Mathf.RoundToInt((p.x + build.Shift.x) * 7f) * 92821 ^ Mathf.RoundToInt((p.y + build.Shift.y) * 7f))
                    );
                    float lean = ((float)rnd.NextDouble() - 0.5f) * 0.07f;
                    if (rnd.Next(17) == 0)
                    {
                        continue; // one has been knocked over long ago
                    }

                    Vector3 c = new Vector3(p.x, 0f, p.y),
                        x = new Vector3(d.x, 0f, d.y) * 0.11f,
                        z = new Vector3(o.x, 0f, o.y) * 0.09f,
                        tilt = new Vector3(o.x, 0f, o.y) * lean;
                    float[] bands = { low, high - 0.46f, high - 0.23f, high };
                    many++;
                    for (int q = 0; q < 3; q++)
                    {
                        float y0 = bands[q],
                            y1 = bands[q + 1],
                            w0 = 1f - 0.10f * q / 3f,
                            w1 = 1f - 0.10f * (q + 1) / 3f;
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
                }
            }

            Put(build, root, "Guard Stones", shape, true, white, black);
            return many;
        }

        // Slabs a metre long laid across a drain, level with the tar, with the dark of the drain between them.
        static float Slabs(
            WorldBuild build,
            Transform root,
            Run road,
            int a,
            int b,
            float[] way,
            System.Func<int, Vector2> edge,
            System.Func<int, Vector2> outward,
            System.Func<int, float> up,
            Material cement,
            Material hole
        )
        {
            var shape = new Shape();
            Vector3 At(float s, float off, float lift)
            {
                int k = a;
                while (k + 1 < b && way[k + 1] < s)
                {
                    k++;
                }

                float t = Mathf.InverseLerp(way[k], way[k + 1], s);
                Vector2 p = Vector2.Lerp(edge(k) + outward(k) * off, edge(k + 1) + outward(k + 1) * off, t);
                return new Vector3(p.x, Mathf.Lerp(up(k), up(k + 1), t) + lift, p.y);
            }
            for (float s = way[a]; s + 1f < way[b]; s += 1f)
            {
                var rnd = new System.Random(
                    unchecked(
                        Mathf.RoundToInt((At(s, 0f, 0f).x + build.Shift.x) * 31f) * 92821
                        ^ Mathf.RoundToInt((At(s, 0f, 0f).z + build.Shift.y) * 31f)
                    )
                );
                float l0 = 0.022f + 0.010f * (float)rnd.NextDouble(),
                    l1 = 0.022f + 0.010f * (float)rnd.NextDouble(),
                    u = (float)rnd.NextDouble() * 3f;
                const float Gap = 0.018f;
                shape.Facing(
                    0,
                    Vector3.up,
                    At(s + Gap, SlabFrom, l0),
                    At(s + Gap, SlabTo, l0),
                    At(s + 1f - Gap, SlabTo, l1),
                    At(s + 1f - Gap, SlabFrom, l1),
                    new Vector2(u, 0f),
                    new Vector2(u, 0.4f),
                    new Vector2(u + 0.6f, 0.4f),
                    new Vector2(u + 0.6f, 0f)
                );
                shape.Facing(
                    1,
                    Vector3.up,
                    At(s, SlabFrom - 0.02f, 0.012f),
                    At(s, SlabTo + 0.02f, 0.012f),
                    At(s + 1f, SlabTo + 0.02f, 0.012f),
                    At(s + 1f, SlabFrom - 0.02f, 0.012f),
                    Vector2.zero,
                    Vector2.up,
                    Vector2.one,
                    Vector2.right
                );
            }
            Put(build, root, "Covered Drain", shape, false, cement, hole);
            return way[b] - way[a];
        }
    }
}
