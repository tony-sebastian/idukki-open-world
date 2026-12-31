using System.Collections.Generic;
using Idukki.Editor.Art;
using Idukki.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Two small things in the hills: the hut of the winds (Kattumadam) at the end of the off-road track, a rest house of laterite pillars and a tiled roof,
    /// open to the wind on all sides, and the stone
    /// tank at the spring (Thenurava) from which the river takes its beginning.
    /// </summary>
    public static class HillPlaces
    {
        const float HutLong = 5.4f;
        const float HutWide = 4.4f;
        const float Plinth = 0.45f;
        const float Eaves = 2.55f;
        const float Ridge = 4.05f;
        const float Over = 0.75f;
        const float PastTheTrack = 8f;

        static (Vector2 at, float yaw)? Hut(WorldBuild build)
        {
            Vector2[] track = WorldRegion.Points(build.Plan.Region.track);
            if (track.Length < 8)
            {
                return null;
            }

            Vector2 end = track[^1];
            Vector2 way = (end - track[^6]).normalized;
            Vector2 at = build.Local(end + way * PastTheTrack);
            return build.Owns(at) ? (at, Mathf.Atan2(-way.x, -way.y) * Mathf.Rad2Deg) : ((Vector2, float)?)null; // its steps towards him who comes
        }

        static (Vector2 at, float yaw)? Tank(WorldBuild build)
        {
            foreach (Run water in build.Waters)
            {
                if (water.Count < 12 || water.Way.name != "Shankhuppuzha" || water.Way.cls == "river")
                {
                    continue;
                }

                Vector2 way = (water.P[8] - water.P[0]).normalized;
                Vector2 at = water.P[0] - way * 1.3f;
                Place spring = System.Array.Find(build.Plan.Region.places, p => p.name == "Thenurava");
                if (spring == null || (build.Local(new Vector2(spring.x, spring.z)) - water.P[0]).magnitude > 12f || !build.Owns(at))
                {
                    continue;
                }

                return (at, Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg);
            }
            return null;
        }

        /// <summary>Level ground under both, and an open view round the hut.</summary>
        public static void Shape(WorldBuild build)
        {
            HeightField g = build.Ground;
            if (Hut(build) is { } hut)
            {
                g.BeginCarve();
                g.Stamp(hut.at, g.Sample(hut.at), 4.4f, 7f);
                g.EndCarve(false);
                build.SignNear.Stamp(hut.at, 26f);
                build.HouseNear.Stamp(hut.at, 13f, -2f);
            }
            if (Tank(build) is { } tank)
            {
                g.BeginCarve();
                g.Stamp(tank.at, g.Sample(tank.at), 1.9f, 3f);
                g.EndCarve(false);
                build.SignNear.Stamp(tank.at, 7f);
                build.HouseNear.Stamp(tank.at, 10f, -2f);
            }
        }

        public static void Create(WorldBuild build)
        {
            if (Hut(build) is { } hut)
            {
                CreateHut(build, hut.at, hut.yaw);
            }

            if (Tank(build) is { } tank)
            {
                CreateTank(build, tank.at, tank.yaw);
            }
        }

        static void CreateHut(WorldBuild build, Vector2 at, float yaw)
        {
            var root = new GameObject("Kattumadam Hut") { isStatic = true }.transform;
            root.SetPositionAndRotation(new Vector3(at.x, build.Ground.Sample(at) - 0.05f, at.y), Quaternion.Euler(0f, yaw, 0f));
            float x = HutLong * 0.5f;
            float z = HutWide * 0.5f;
            Bricks stone = StoneOfTheHut(x, z);
            Bricks wood = WoodOfTheHut(x, z);
            Bricks tiles = TilesOfTheHut(x, z);
            Put(build, root, "Stone", stone, MaterialLibrary.Pbr("M_Hut_Laterite", "Laterite", 2f, new Color(0.92f, 0.78f, 0.70f)), true);
            Put(build, root, "Beams", wood, MaterialLibrary.Pbr("M_Hut_Wood", "WoodDoor", 1.1f, new Color(0.50f, 0.38f, 0.28f)), false);
            Put(
                build,
                root,
                "Tiles",
                tiles,
                MaterialLibrary.Pbr("M_Roof_ClayTiles", "ClayRoofTiles", 1.6f, new Color(0.92f, 0.82f, 0.78f)),
                true
            );
            foreach (
                var (sx, sz, turn) in new[]
                {
                    (-1.2f, -z + 0.30f, 0f),
                    (0.9f, -z + 0.30f, 0f),
                    (-x + 0.30f, 0.2f, 90f),
                    (x - 0.30f, -0.3f, 270f),
                }
            )
            {
                var seat = new GameObject("Seat").AddComponent<Seat>();
                seat.transform.SetParent(root, false);
                seat.transform.localPosition = new Vector3(sx, Plinth + 0.44f, sz);
                seat.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
            }
            Debug.Log($"IDUKKI_HUT at {build.Plan.ToScene(at + build.Shift)}");
        }

        static Bricks WoodOfTheHut(float x, float z)
        {
            var wood = new Bricks();
            foreach (float pz in new[] { -z + 0.28f, z - 0.28f })
            {
                wood.Box(new Vector3(0f, Eaves + 0.09f, pz), new Vector3(HutLong + 0.3f, 0.18f, 0.16f));
            }

            foreach (float px in new[] { -x + 0.28f, 0f, x - 0.28f })
            {
                wood.Box(new Vector3(px, Eaves + 0.09f, 0f), new Vector3(0.14f, 0.18f, HutWide + 0.1f));
            }

            wood.Box(new Vector3(0f, (Eaves + Ridge) * 0.5f, 0f), new Vector3(0.14f, Ridge - Eaves - 0.1f, 0.14f));
            return wood;
        }

        static Bricks TilesOfTheHut(float x, float z)
        {
            var tiles = new Bricks();
            float ox = x + Over;
            float oz = z + Over;
            float low = Eaves - 0.12f;
            float half = 0.95f;
            Vector3 a = new Vector3(-ox, low, -oz);
            Vector3 b = new Vector3(ox, low, -oz);
            Vector3 c = new Vector3(ox, low, oz);
            Vector3 d = new Vector3(-ox, low, oz);
            Vector3 r0 = new Vector3(-half, Ridge, 0f);
            Vector3 r1 = new Vector3(half, Ridge, 0f);
            foreach (float drop in new[] { 0f, -0.07f })
            {
                Vector3 o = Vector3.up * drop;
                bool under = drop < 0f;
                tiles.Slope(under, d + o, c + o, r1 + o, r0 + o);
                tiles.Slope(under, b + o, a + o, r0 + o, r1 + o);
                tiles.Slope(under, c + o, b + o, r1 + o);
                tiles.Slope(under, a + o, d + o, r0 + o);
            }

            return tiles;
        }

        static Bricks StoneOfTheHut(float x, float z)
        {
            var stone = new Bricks();
            stone.Box(new Vector3(0f, Plinth * 0.5f - 0.3f, 0f), new Vector3(HutLong, Plinth + 0.6f, HutWide));
            stone.Box(new Vector3(0f, Plinth * 0.33f - 0.15f, z + 0.3f), new Vector3(1.7f, Plinth * 0.66f + 0.3f, 0.6f));
            stone.Box(new Vector3(0f, Plinth * 0.16f - 0.15f, z + 0.75f), new Vector3(1.7f, Plinth * 0.33f + 0.3f, 0.5f));
            foreach (float px in new[] { -x + 0.28f, 0f, x - 0.28f })
            {
                foreach (float pz in new[] { -z + 0.28f, z - 0.28f })
                {
                    if (px != 0f || pz < 0f)
                    {
                        stone.Box(new Vector3(px, (Plinth + Eaves) * 0.5f, pz), new Vector3(0.40f, Eaves - Plinth, 0.40f));
                    }
                }
            }
            // A low wall to sit on, on three sides; the front is open.
            stone.Box(new Vector3(0f, Plinth + 0.22f, -z + 0.28f), new Vector3(HutLong - 0.96f, 0.44f, 0.46f));
            foreach (float s in new[] { -1f, 1f })
            {
                stone.Box(new Vector3(s * (x - 0.28f), Plinth + 0.22f, 0f), new Vector3(0.46f, 0.44f, HutWide - 0.96f));
            }

            return stone;
        }

        static void CreateTank(WorldBuild build, Vector2 at, float yaw)
        {
            const float Half = 1.05f;
            const float Thick = 0.34f;
            const float High = 0.62f;
            var root = new GameObject("Thenurava Tank") { isStatic = true }.transform;
            float ground = build.Ground.Sample(at);
            root.SetPositionAndRotation(new Vector3(at.x, ground, at.y), Quaternion.Euler(0f, yaw, 0f));
            var stone = new Bricks();
            foreach (float s in new[] { -1f, 1f })
            {
                stone.Box(
                    new Vector3(s * (Half + Thick * 0.5f), High * 0.5f - 0.4f, 0f),
                    new Vector3(Thick, High + 0.8f, Half * 2f + Thick * 2f)
                );
            }

            stone.Box(new Vector3(0f, High * 0.75f - 0.4f, -Half - Thick * 0.5f), new Vector3(Half * 2f, High * 1.5f + 0.8f, Thick));
            foreach (float s in new[] { -1f, 1f })
            {
                stone.Box(
                    new Vector3(s * (Half * 0.5f + 0.16f), High * 0.5f - 0.4f, Half + Thick * 0.5f),
                    new Vector3(Half - 0.32f, High + 0.8f, Thick)
                );
            }

            // the lip over which it runs out
            stone.Box(new Vector3(0f, High * 0.5f - 0.52f, Half + Thick * 0.5f), new Vector3(0.70f, High + 0.45f, Thick + 0.12f));
            stone.Box(new Vector3(0f, High * 0.95f, -Half + 0.05f), new Vector3(0.30f, 0.16f, 0.55f)); // the spout it comes from
            Put(
                build,
                root,
                "Stone",
                stone,
                MaterialLibrary.Pbr("M_Rubble_Wall", "RubbleMasonry", 1f, new Color(0.80f, 0.78f, 0.74f)),
                true
            );
            var water = new Bricks();
            water.Slope(
                false,
                new Vector3(-Half, High * 0.72f, Half),
                new Vector3(Half, High * 0.72f, Half),
                new Vector3(Half, High * 0.72f, -Half),
                new Vector3(-Half, High * 0.72f, -Half)
            );
            GameObject surface = Put(build, root, "Water", water, Rivers.Material("M_Water_Puddle", 2.5f, 0.12f, true), false);
            surface.layer = Rivers.WaterLayer;
            Mesh sheet = surface.GetComponent<MeshFilter>().sharedMesh;
            var deep = new Color[sheet.vertexCount];
            System.Array.Fill(deep, new Color(0.18f, 0f, 0f, 1f));
            sheet.colors = deep;
            sheet.uv2 = new Vector2[sheet.vertexCount];
            Debug.Log($"IDUKKI_SPRING tank at {build.Plan.ToScene(at + build.Shift)}");
        }

        static GameObject Put(WorldBuild build, Transform root, string name, Bricks shape, Material look, bool solid)
        {
            Mesh mesh = shape.Done();
            build.Meshes.Add(mesh, "Hill" + name);
            var go = new GameObject(name) { isStatic = true };
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var draw = go.AddComponent<MeshRenderer>();
            draw.sharedMaterial = look;
            draw.shadowCastingMode = name == "Water" ? ShadowCastingMode.Off : ShadowCastingMode.On;
            if (solid)
            {
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
            }

            return go;
        }

        /// <summary>A shape put together from boxes and slopes, its picture laid on in metres.</summary>
        sealed class Bricks
        {
            readonly List<Vector3> _v = new List<Vector3>();
            readonly List<Vector2> _uv = new List<Vector2>();
            readonly List<int> _t = new List<int>();

            public void Box(Vector3 middle, Vector3 size)
            {
                foreach (Vector3 n in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
                {
                    Vector3 u = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.Cross(Vector3.up, n);
                    Vector3 w = Vector3.Cross(n, u);
                    float hu = Mathf.Abs(Vector3.Dot(u, size)) * 0.5f;
                    float hw = Mathf.Abs(Vector3.Dot(w, size)) * 0.5f;
                    float hn = Mathf.Abs(Vector3.Dot(n, size)) * 0.5f;
                    int i = _v.Count;
                    foreach ((float a, float b) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) })
                    {
                        Vector3 p = middle + n * hn + u * (a * hu) + w * (b * hw);
                        _v.Add(p);
                        _uv.Add(new Vector2(Vector3.Dot(p, u), Vector3.Dot(p, w)));
                    }
                    Quad(i, n);
                }
            }

            void Quad(int i, Vector3 n)
            {
                bool turned = Vector3.Dot(Vector3.Cross(_v[i + 1] - _v[i], _v[i + 2] - _v[i]), n) < 0f;
                _t.AddRange(turned ? new[] { i, i + 2, i + 1, i, i + 3, i + 2 } : new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }

            /// <summary>A flat piece of roof, its first two corners along the eaves; seen from above, or from under it.</summary>
            public void Slope(bool under, params Vector3[] p)
            {
                int i = _v.Count;
                Vector3 along = (p[1] - p[0]).normalized;
                Vector3 n = Vector3.Cross(p[1] - p[0], p[2] - p[0]).normalized;
                Vector3 up = Vector3.Cross(n, along);
                foreach (Vector3 q in p)
                {
                    _v.Add(q);
                    _uv.Add(new Vector2(Vector3.Dot(q - p[0], along), Vector3.Dot(q - p[0], up)));
                }
                bool flip = n.y > 0f == under;
                for (int k = 2; k < p.Length; k++)
                {
                    _t.AddRange(flip ? new[] { i, i + k, i + k - 1 } : new[] { i, i + k - 1, i + k });
                }
            }

            public Mesh Done()
            {
                var m = new Mesh();
                m.SetVertices(_v);
                m.SetUVs(0, _uv);
                m.SetTriangles(_t, 0);
                m.RecalculateNormals();
                m.RecalculateTangents();
                m.RecalculateBounds();
                return m;
            }
        }
    }
}
