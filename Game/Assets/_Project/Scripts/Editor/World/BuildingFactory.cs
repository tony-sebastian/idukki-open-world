using System.Collections.Generic;
using Idukki.Editor.Art;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Procedural Kerala hill-country buildings: tiled-roof houses with a front verandah, and roadside shops with shutters
    /// and a tin awning. Positions chosen here are plausible, not surveyed - real buildings replace them as they are mapped.
    /// Local space: +Z is the front (faces the road), origin on the ground at the centre of the building.
    /// </summary>
    public static class BuildingFactory
    {
        public struct Site
        {
            public Vector2 P;
            public float Yaw;
            public float PadHeight;
            public float Width;
            public float Depth;
            public bool Shop;
            public string Landmark;
            public int[] Trades;
            public int Open;
            public int Seed;
            public int Storeys;
            public HomeFactory.Wanted? Home;
        }

        const int Plaster = 0;
        const int Roof = 1;
        const int Wood = 2;
        const int Glass = 3;
        const int Concrete = 4;
        const int Iron = 5;
        const int Trim = 6;
        const int Board = 7;
        const int Goods = 8;
        const int Parts = 9;
        static Material[] _plaster;
        static Material[] _trim;
        static Material _tiles;
        static Material _wood;
        static Material _glass;
        static Material _concrete;
        static Material _iron;
        static Material _boards;
        static Material _goods;
        public static Material Boards => _boards;
        static Object _meshHost;
        static string _gen;

        public static void Begin(string gen)
        {
            _gen = gen;
            NextTile(null);
            Bazaar.Begin();
            // Houses here are painted, and not shyly: a wall colour and the colour of its pillars, bands and frames. One in three has kept an old, faded coat.
            (Color wall, Color trim)[] paints =
            {
                (C(0.98f, 0.97f, 0.93f), C(0.62f, 0.13f, 0.10f)),
                (C(0.96f, 0.88f, 0.66f), C(0.55f, 0.24f, 0.12f)),
                (C(0.90f, 0.84f, 0.74f), C(0.40f, 0.52f, 0.42f)),
                (C(0.80f, 0.88f, 0.84f), C(0.28f, 0.42f, 0.52f)), // old and quiet
                (C(0.16f, 0.72f, 0.72f), C(1.00f, 0.98f, 0.94f)),
                (C(0.56f, 0.82f, 0.22f), C(0.98f, 0.94f, 0.55f)),
                (C(1.00f, 0.74f, 0.10f), C(0.66f, 0.10f, 0.16f)),
                (C(0.98f, 0.42f, 0.58f), C(1.00f, 0.95f, 0.92f)),
                (C(0.58f, 0.38f, 0.82f), C(1.00f, 0.86f, 0.36f)),
                (C(1.00f, 0.46f, 0.12f), C(1.00f, 0.95f, 0.82f)),
                (C(0.24f, 0.56f, 0.94f), C(1.00f, 0.88f, 0.30f)),
                (C(0.94f, 0.96f, 0.44f), C(0.10f, 0.52f, 0.40f)),
                (C(0.90f, 0.20f, 0.24f), C(1.00f, 0.92f, 0.70f)),
                (C(0.40f, 0.86f, 0.66f), C(0.92f, 0.30f, 0.42f)),
                (C(1.00f, 0.80f, 0.64f), C(0.50f, 0.22f, 0.58f)),
            };
            // Paint that has stood a few monsoons: a little of its colour has gone.
            static Color C(float r, float g, float b) =>
                Color.Lerp(new Color(r, g, b), Color.white * (r * 0.3f + g * 0.59f + b * 0.11f), 0.16f) * 0.96f;
            _plaster = new Material[paints.Length];
            _trim = new Material[paints.Length];
            for (int i = 0; i < paints.Length; i++)
            {
                _plaster[i] = MaterialLibrary.Pbr("M_Plaster_Tint" + i, "PaintedPlaster", 2.5f, paints[i].wall, 0.7f);
                _trim[i] = MaterialLibrary.Pbr("M_Plaster_Trim" + i, "PaintedPlaster", 1.5f, paints[i].trim, 0.4f);
            }
            _boards = MaterialLibrary.Plain(
                "M_Sign_Shops",
                MaterialLibrary.Load<Texture2D>("Assets/_Project/Art/Signs/T_Sign_Shops.png"),
                0.45f,
                0.12f
            );
            _goods = MaterialLibrary.Plain(
                "M_Shop_Goods",
                MaterialLibrary.Load<Texture2D>("Assets/_Project/Art/Signs/T_Shop_Goods.png"),
                0.35f
            );
            _tiles = MaterialLibrary.Pbr("M_Roof_ClayTiles", "ClayRoofTiles", 1.6f, new Color(0.92f, 0.82f, 0.78f));
            _wood = MaterialLibrary.Pbr("M_Wood_Door", "WoodDoor", 1.1f, new Color(0.62f, 0.50f, 0.40f));
            _glass = MaterialLibrary.Save(
                new Material(MaterialLibrary.Load<Shader>("Assets/_Project/Art/Shaders/IdukkiWindow.shader"))
                {
                    name = "M_Window_Dark",
                    enableInstancing = true,
                },
                "M_Window_Dark"
            );
            _concrete = MaterialLibrary.Pbr("M_Concrete_Worn", "WornConcrete", 2.5f, new Color(0.80f, 0.79f, 0.76f));
            _iron = MaterialLibrary.Pbr("M_Iron_Corrugated", "CorrugatedIron", 1.2f, new Color(0.72f, 0.74f, 0.76f));
            FarHouse.Begin(_tiles, _glass);
        }

        /// <summary>Each tile keeps its building meshes in a file of its own.</summary>
        public static void NextTile(string tile)
        {
            _meshHost = null;
            _tile = tile;
        }

        static string _tile;

        /// <summary>Walks the roads and proposes building sites: a shop row at the hamlet centre and homesteads along the lanes.</summary>
        public static List<Site> ChooseSites(WorldBuild build, int seed, List<Site> homes)
        {
            const float FromSeam = 26f; // a pad shapes the ground round it, and the next tile knows nothing of it
            List<Run> roads = build.Roads;
            HeightField hf = build.Ground;
            float[,] roadDist = build.Road.Distance;
            float[,] roadFlat = build.Road.Flat;
            ProximityGrid water = build.WaterNear;
            Rect core = build.Core;
            var villages = new List<(Vector2 at, float reach)>();
            foreach (var v in build.Plan.Villages)
            {
                villages.Add((build.Local(v.at), v.reach));
            }
            // Floors: a town builds upwards, most of all in its middle; elsewhere one house in five has an upper floor.
            int Storeys(Vector2 p, bool shop, int n)
            {
                float town = 99f;
                float village = 99f;
                foreach (var (at, reach) in villages)
                {
                    float d = Vector2.Distance(at, p) / reach;
                    if (reach > 400f)
                    {
                        town = Mathf.Min(town, d);
                    }
                    else
                    {
                        village = Mathf.Min(village, d);
                    }
                }
                n %= 10;
                if (town < 0.7f)
                {
                    return n < 4 ? 3
                        : n < 9 ? 2
                        : 1;
                }

                if (town < 1.8f)
                {
                    return n < 1 && shop ? 3
                        : n < 6 ? 2
                        : 1;
                }

                return
                    n
                    < (
                        village < 1f ? 4
                        : shop ? 1
                        : 2
                    )
                    ? 2
                    : 1;
            }
            // How far into the country a point is: under 1 in the bazaar of a village or town, 3 where the last of its houses stand.
            float Outside(Vector2 p)
            {
                float o = 99f;
                foreach (var (at, reach) in villages)
                {
                    o = Mathf.Min(o, Vector2.Distance(at, p) / reach);
                }

                return o;
            }
            var rnd = new System.Random(seed);
            var sites = new List<Site>(homes);
            bool Free(Vector2 p, float clearance)
            {
                if (p.x < core.xMin + FromSeam || p.y < core.yMin + FromSeam || p.x > core.xMax - FromSeam || p.y > core.yMax - FromSeam)
                {
                    return false;
                }

                int x = Mathf.RoundToInt(p.x / hf.Cx);
                int z = Mathf.RoundToInt(p.y / hf.Cz);
                if (roadDist[z, x] != float.MaxValue && roadDist[z, x] < roadFlat[z, x] + 1.5f)
                {
                    return false;
                }

                if (water.Distance(p) < 8f || hf.SlopeDegrees(p) > 21f)
                {
                    return false;
                }

                foreach (var s in sites)
                {
                    if (
                        Vector2.Distance(s.P, p)
                        < (s.Home.HasValue ? Mathf.Max(clearance, 24f) : clearance + Mathf.Max(0f, s.Width * 0.5f - 4.5f))
                    )
                    {
                        return false;
                    }
                }

                return true;
            }
            // A shop's steps and awning stay off the tar, at a bend too: its front corners are looked at, not only its middle.
            bool OffTheRoad(Vector2 p, float yaw, float w, float depth)
            {
                var turn = Quaternion.Euler(0f, yaw, 0f);
                foreach (float x in new[] { -0.5f, 0f, 0.5f })
                {
                    Vector3 o = turn * new Vector3(x * (w + 0.4f), 0f, depth * 0.5f + 1.95f);
                    var c = new Vector2(p.x + o.x, p.y + o.z);
                    foreach (Run r in roads)
                    {
                        float keep = r.Way.width * 0.5f + 0.1f;
                        for (int i = 0; i < r.Count; i++)
                        {
                            if ((r.P[i] - c).sqrMagnitude < keep * keep)
                            {
                                return false;
                            }
                        }
                    }
                }
                foreach (Junction j in build.Junctions)
                {
                    if (j.Nodes.Count > 0 && Vector2.Distance(j.P, p) < j.Width * 0.5f + depth * 0.5f + 1.9f)
                    {
                        return false;
                    }
                }
                // The mouth of a junction is wider than the roads that meet in it.
                foreach (JunctionPatch patch in build.Patches)
                {
                    if (Vector2.Distance(patch.Centre, p) < patch.Reach + w * 0.5f + 4f)
                    {
                        foreach (float x in new[] { -0.5f, -0.25f, 0f, 0.25f, 0.5f })
                        {
                            Vector3 o = turn * new Vector3(x * (w + 0.4f), 0f, depth * 0.5f + 1.7f);
                            var c = new Vector2(p.x + o.x, p.y + o.z);
                            foreach ((Vector2 q, float _) in patch.Ground)
                            {
                                if ((q - c).sqrMagnitude < 1.3f * 1.3f)
                                {
                                    return false;
                                }
                            }
                        }
                    }
                }

                return true;
            }
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            // Buildings the map has: where they really stand and about as large, facing the nearest road.
            foreach (Building b in build.Plan.Region.buildings)
            {
                Vector2 low = new Vector2(float.MaxValue, float.MaxValue);
                Vector2 high = -low;
                for (int k = 0; k + 1 < b.pts.Length; k += 2)
                {
                    var c = build.Local(new Vector2(b.pts[k], b.pts[k + 1]));
                    low = Vector2.Min(low, c);
                    high = Vector2.Max(high, c);
                }
                Vector2 p = (low + high) * 0.5f;
                Vector2 size = high - low;
                if (size.x < 3.5f || size.y < 3.5f || !Free(p, 7f + Mathf.Max(size.x, size.y) * 0.5f))
                {
                    continue;
                }

                float nearest = 45f;
                Vector2 toRoad = Vector2.zero;
                float roadHeight = 0f;
                foreach (Run r in roads)
                {
                    for (int i = 1; i < r.Count - 1; i++)
                    {
                        float d = Vector2.Distance(r.P[i], p) - r.Way.width * 0.5f;
                        if (d < nearest)
                        {
                            nearest = d;
                            toRoad = (r.P[i] - p).normalized;
                            roadHeight = r.H[i];
                        }
                    }
                }

                if (toRoad == Vector2.zero)
                {
                    toRoad = new Vector2(0f, -1f);
                }

                bool shop = nearest < 15f && Outside(p) < 1f;
                if (shop && nearest > 5.2f)
                {
                    p += toRoad * (nearest - 4.9f);
                    nearest = 4.9f;
                } // a bazaar stands at the road, not behind a yard
                float ground = hf.Sample(p);
                float pad = nearest < 45f ? roadHeight + Mathf.Clamp(ground - roadHeight, -1.5f, 2.5f) : ground;
                if (nearest < 14f && Mathf.Abs(ground - roadHeight) > 4f)
                {
                    continue;
                }

                float w = Mathf.Clamp(Mathf.Max(size.x, size.y), 6.5f, 13f);
                float depth = shop ? 5f : Mathf.Clamp(Mathf.Min(size.x, size.y), 6f, 9f);
                float yaw = Mathf.Atan2(toRoad.x, toRoad.y) * Mathf.Rad2Deg;
                if (shop)
                {
                    for (int back = 0; back < 5 && !OffTheRoad(p, yaw, w, depth); back++)
                    {
                        p -= toRoad * 0.7f;
                        nearest += 0.7f;
                    } // set back a little if its steps would stand on the tar
                }

                if (
                    nearest < depth * 0.5f + (shop ? 1.9f : 3.4f)
                    || (shop && (!OffTheRoad(p, yaw, w, depth) || !Free(p, 7f + Mathf.Max(size.x, size.y) * 0.5f)))
                )
                {
                    continue;
                }

                sites.Add(
                    new Site
                    {
                        P = p,
                        Yaw = Mathf.Atan2(toRoad.x, toRoad.y) * Mathf.Rad2Deg,
                        PadHeight = pad,
                        Width = w,
                        Depth = depth,
                        Shop = shop,
                        Seed = (int)(b.id & 0x7fffffff),
                        Storeys = Mathf.Max(Mathf.Min(b.levels, 3), Storeys(p, shop, (int)(b.id % 97))),
                    }
                );
            }
            // What gives a junction its face, before the shops along the road take the places: Bazaar says what, here it finds room beside the road.
            // Every village has its shelter where the bus stops, junction or not; the other junctions get what falls to them.
            foreach (var village in build.Plan.Villages)
            {
                Vector2 middle = build.Local(village.at);
                if (Outside(middle) <= 0.9f)
                {
                    Landmark(middle, 0f, 90f, "Shed");
                }
            }

            foreach (Junction j in build.Junctions)
            {
                if (
                    j.Nodes.Count == 0
                    || j.Width < 4.2f
                    || Outside(j.P) > 0.9f
                    || sites.Exists(s => s.Landmark != null && Vector2.Distance(s.P, j.P) < 110f)
                )
                {
                    continue;
                }

                Landmark(j.P, j.Width * 0.6f + 6f, 34f, Bazaar.LandmarkOf(j.P + build.Shift));
            }

            void Landmark(Vector2 middle, float from, float to, string face)
            {
                bool done = false;
                foreach (Run r in roads)
                {
                    if (r.Way.bridge || r.Way.cls is "path" or "steps" or "track")
                    {
                        continue;
                    }

                    for (int i = 2; i < r.Count - 2 && !done; i++)
                    {
                        float away = Vector2.Distance(r.P[i], middle);
                        if (away < from || away > to || !r.Inside[i])
                        {
                            continue;
                        }

                        Vector2 dir = (r.P[i + 1] - r.P[i - 1]).normalized;
                        Vector2 normal = new Vector2(-dir.y, dir.x);
                        foreach (float side in new[] { 1f, -1f })
                        {
                            Vector2 p = r.P[i] + normal * side * (r.Way.width * 0.5f + 3.1f);
                            float ground = hf.Sample(p);
                            if (
                                !Free(p, 8.5f)
                                || Mathf.Abs(ground - r.H[i]) > 1.2f
                                || build.Junctions.Exists(o => Vector2.Distance(o.P, p) < o.Width * 0.6f + 4f)
                            )
                            {
                                continue;
                            }

                            Vector2 face2 = -normal * side;
                            sites.Add(
                                new Site
                                {
                                    P = p,
                                    Yaw = Mathf.Atan2(face2.x, face2.y) * Mathf.Rad2Deg,
                                    PadHeight = r.H[i] + Mathf.Clamp(ground - r.H[i], -0.05f, 0.15f),
                                    Width = 4.6f,
                                    Depth = 2.6f,
                                    Landmark = face,
                                    Seed = rnd.Next(),
                                    Storeys = 1,
                                }
                            );
                            done = true;
                            break;
                        }
                    }
                    if (done)
                    {
                        break;
                    }
                }
            }
            int tried = 0;
            int full = 0;
            int steep = 0;
            int road = 0;
            foreach (Run r in roads)
            {
                if (r.Way.bridge || r.Way.cls is "path" or "steps" or "track")
                {
                    continue;
                }

                float next = R(10, 40);
                float dist = 0;
                for (int i = 2; i < r.Count - 2; i++)
                {
                    dist += RoadNetwork.Step;
                    if (dist < next || !r.Inside[i])
                    {
                        continue;
                    }

                    float outside = Outside(r.P[i]);
                    bool shop = outside < 1f && r.Way.width >= 4.5f;
                    Vector2 dir = (r.P[i + 1] - r.P[i - 1]).normalized;
                    Vector2 normal = new Vector2(-dir.y, dir.x);
                    for (int sideIndex = 0; sideIndex < (shop ? 2 : 1); sideIndex++)
                    {
                        float side = shop ? (sideIndex == 0 ? 1 : -1) : (rnd.Next(2) == 0 ? 1 : -1);
                        float width = shop ? R(6.5f, 10.5f) : R(7.5f, 11f);
                        float depth = shop ? 5f : R(6f, 8f);
                        float setback = r.Way.width * 0.5f + (shop ? 2.2f : R(6f, 12f)) + depth * 0.5f + (shop ? 0f : 2.4f);
                        Vector2 p = r.P[i] + normal * side * setback;
                        float ground = hf.Sample(p);
                        if (shop)
                        {
                            tried++;
                        }

                        if (!Free(p, shop ? width * 0.5f + 5.5f : 20f))
                        {
                            if (shop)
                            {
                                full++;
                            }

                            continue;
                        }
                        if (Mathf.Abs(ground - r.H[i]) > (shop ? 2.2f : 4.5f))
                        {
                            if (shop)
                            {
                                steep++;
                            }

                            continue;
                        }
                        Vector2 face = -normal * side;
                        if (shop)
                        {
                            road++;
                        }

                        if (shop && !OffTheRoad(p, Mathf.Atan2(face.x, face.y) * Mathf.Rad2Deg, width, depth))
                        {
                            continue;
                        }

                        sites.Add(
                            new Site
                            {
                                P = p,
                                Yaw = Mathf.Atan2(face.x, face.y) * Mathf.Rad2Deg,
                                PadHeight = r.H[i] + Mathf.Clamp(ground - r.H[i], shop ? -0.1f : -0.8f, shop ? 0.25f : 1.8f),
                                Width = width,
                                Depth = depth,
                                Shop = shop,
                                Seed = rnd.Next(),
                                Storeys = Storeys(p, shop, rnd.Next(97)),
                            }
                        );
                    }
                    dist = 0;
                    next = shop ? R(9, 13) : (outside < 3f ? R(28, 55) : R(60, 150));
                }
            }
            if (tried > 0)
            {
                Debug.Log(
                    $"IDUKKI_SHOPS {build.SceneName}: {sites.FindAll(s => s.Shop).Count} chosen; of {tried} places along the roads {full} not "
                        + $"free, {steep} too steep, {road} looked at against the road"
                );
            }

            return sites;
        }

        public static GameObject Create(Site s, Transform parent)
        {
            if (s.Landmark != null)
            {
                return Bazaar.Stand(s, parent);
            }

            GameObject go = new GameObject(s.Shop ? "Shop" : "House") { isStatic = true };
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(new Vector3(s.P.x, s.PadHeight, s.P.y), Quaternion.Euler(0, s.Yaw, 0));
            int paint = new System.Random(s.Seed ^ 0x5bd1).Next(100) is var n && n < 30 ? n % 4 : 4 + n % (_plaster.Length - 4);
            var lods = new LOD[2];
            // Near, all of it; from some eighty metres only walls and roofs: a town is hundreds of buildings, and a small computer has to draw them.
            for (int level = 0; level < 2; level++)
            {
                var rnd = new System.Random(s.Seed);
                var mb = new MeshBuilder(Parts);
                bool detail = level == 0;
                if (s.Shop)
                {
                    Shop(mb, s, Mathf.Max(1, s.Storeys), rnd, detail);
                }
                else if (s.Storeys > 1)
                {
                    TerraceHouse(mb, s.Width, s.Depth, rnd, detail);
                }
                else
                {
                    House(mb, s.Width, s.Depth, rnd, detail);
                }

                mb.Windows(Glass, s.Seed);
                Mesh mesh = mb.Build($"SM_Building_{go.name}_{s.Seed}_LOD{level}", out int[] used);
                Material[] all = { _plaster[paint], _tiles, _wood, _glass, _concrete, _iron, _trim[paint], _boards, _goods };
                Material[] stuffs = System.Array.ConvertAll(used, u => all[u]);
                if (level == 1)
                {
                    FarHouse.Flatten(mesh, stuffs);
                    stuffs = new[] { FarHouse.All };
                }
                MeshPacker.Pack(mesh);
                if (_meshHost == null)
                {
                    AssetDatabase.CreateAsset(mesh, $"{_gen}/Tiles/{_tile}_Buildings.asset");
                    _meshHost = mesh;
                }
                else
                {
                    AssetDatabase.AddObjectToAsset(mesh, _meshHost);
                }

                GameObject part = level == 0 ? go : new GameObject("Far") { isStatic = true };
                if (level > 0)
                {
                    part.transform.SetParent(go.transform, false);
                }

                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                var draw = part.AddComponent<MeshRenderer>();
                draw.sharedMaterials = stuffs;
                draw.shadowCastingMode = ShadowCastingMode.Off;
                if (level == 1)
                {
                    Shadow(go.transform, mesh);
                }

                if (level == 0)
                {
                    go.AddComponent<MeshCollider>().sharedMesh = mesh;
                }

                var shown = new List<Renderer> { draw };
                if (level == 0 && s.Shop)
                {
                    for (int u = 0; u < s.Trades.Length; u++)
                    {
                        if ((s.Open >> u & 1) != 0)
                        {
                            shown.Add(Bazaar.Fit(go.transform, s.Trades[u], ShopFront(s, u)));
                        }
                    }
                }

                lods[level] = new LOD(level == 0 ? 0.075f : 0.006f, shown.ToArray());
            }
            var group = go.AddComponent<LODGroup>();
            group.fadeMode = EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android ? LODFadeMode.None : LODFadeMode.CrossFade;
            lods[0].fadeTransitionWidth = lods[1].fadeTransitionWidth = 0.25f;
            group.SetLODs(lods);
            group.RecalculateBounds();
            return go;
        }

        // One plain shape casts the shadow of the whole house: its walls and roofs, in one draw. With ten paints and stuffs a house was ten draws in every step
        // of the shadow.
        static void Shadow(Transform house, Mesh far)
        {
            Mesh shape = Object.Instantiate(far);
            shape.name = far.name.Replace("_LOD1", "_Shadow");
            shape.SetTriangles(far.triangles, 0);
            shape.subMeshCount = 1;
            AssetDatabase.AddObjectToAsset(shape, _meshHost);
            var go = new GameObject("Shadow") { isStatic = true };
            go.transform.SetParent(house, false);
            go.AddComponent<MeshFilter>().sharedMesh = shape;
            var draw = go.AddComponent<MeshRenderer>();
            draw.sharedMaterial = _concrete;
            draw.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        }

        static void Wall(MeshBuilder mb, int sub, Vector3 bl, Vector3 br, float h) =>
            mb.Quad(sub, bl, br, br + Vector3.up * h, bl + Vector3.up * h);

        static void House(MeshBuilder mb, float W, float D, System.Random rnd, bool detail)
        {
            const float y0 = 0.5f;
            const float wallH = 3.0f;
            const float over = 0.65f;
            const float vd = 2.3f;
            float y1 = y0 + wallH;
            float hw = W / 2;
            float hd = D / 2;
            float pitch = Mathf.Tan(27f * Mathf.Deg2Rad);
            mb.Box(Concrete, new Vector3(0, y0 - 0.9f, 0), new Vector3(W + 0.5f, 1.8f, D + 0.5f));
            mb.Box(Concrete, new Vector3(0, y0 - 0.9f, hd + vd / 2), new Vector3(W + 0.5f, 1.8f, vd));
            mb.Box(Concrete, new Vector3(0, y0 - 1.1f, hd + vd + 0.35f), new Vector3(1.6f, 1.4f, 0.5f)); // front step
            Wall(mb, Plaster, new Vector3(hw, y0, hd), new Vector3(-hw, y0, hd), wallH);
            Wall(mb, Plaster, new Vector3(-hw, y0, -hd), new Vector3(hw, y0, -hd), wallH);
            Wall(mb, Plaster, new Vector3(hw, y0, -hd), new Vector3(hw, y0, hd), wallH);
            Wall(mb, Plaster, new Vector3(-hw, y0, hd), new Vector3(-hw, y0, -hd), wallH);
            float eave = y1 - over * pitch;
            float ridge = y1 + hd * pitch;
            float ex = hw + 0.45f;
            float ez = hd + over;
            Vector3 fa = new(ex, eave, ez);
            Vector3 fb = new(-ex, eave, ez);
            Vector3 fc = new(-ex, ridge, 0);
            Vector3 fd = new(ex, ridge, 0);
            Vector3 ba = new(-ex, eave, -ez);
            Vector3 bb = new(ex, eave, -ez);
            mb.Quad(Roof, fa, fb, fc, fd);
            mb.Quad(Roof, ba, bb, fd, fc);
            Vector3 dn = Vector3.down * 0.09f;
            mb.Quad(Wood, fb + dn, fa + dn, fd + dn, fc + dn);
            mb.Quad(Wood, bb + dn, ba + dn, fc + dn, fd + dn);
            mb.Tri(Plaster, new Vector3(hw, y1, -hd), new Vector3(hw, y1, hd), new Vector3(hw, ridge - 0.05f, 0));
            mb.Tri(Plaster, new Vector3(-hw, y1, hd), new Vector3(-hw, y1, -hd), new Vector3(-hw, ridge - 0.05f, 0));
            if (detail)
            {
                foreach (float z in new[] { hd + 0.012f, -hd - 0.012f })
                {
                    mb.Box(Trim, new Vector3(0, y0 + 0.32f, z), new Vector3(W + 0.02f, 0.64f, 0.03f));
                }
            }

            if (detail)
            {
                foreach (float x in new[] { hw + 0.012f, -hw - 0.012f })
                {
                    mb.Box(Trim, new Vector3(x, y0 + 0.32f, 0), new Vector3(0.03f, 0.64f, D)); // the dark band at the foot of the walls, against splashing rain
                }
            }
            // verandah: lean-to roof on square pillars
            float vh = y1 - 0.25f,
                vl = vh - 0.80f,
                vz = hd + vd + 0.45f;
            Vector3 va = new(ex, vl, vz);
            Vector3 vb = new(-ex, vl, vz);
            Vector3 vc = new(-ex, vh, hd);
            Vector3 vdd = new(ex, vh, hd);
            mb.Quad(Roof, va, vb, vc, vdd);
            mb.Quad(Wood, vb + dn, va + dn, vdd + dn, vc + dn);
            if (!detail)
            {
                return;
            }

            int pillars = W > 9f ? 4 : 3;
            float pz = hd + vd - 0.2f;
            float ptop = Mathf.Lerp(vh, vl, (pz - hd) / (vz - hd)) - 0.08f;
            for (int i = 0; i < pillars; i++)
            {
                float x = Mathf.Lerp(-hw + 0.25f, hw - 0.25f, i / (float)(pillars - 1));
                mb.Box(Trim, new Vector3(x, (y0 + ptop) / 2, pz), new Vector3(0.26f, ptop - y0, 0.26f));
                if (i > 0 && i != pillars / 2)
                {
                    mb.Box(
                        Plaster,
                        new Vector3(x - (W - 0.5f) / (pillars - 1) * 0.5f, y0 + 0.3f, pz),
                        new Vector3((W - 0.5f) / (pillars - 1) - 0.26f, 0.6f, 0.14f)
                    );
                }
            } // the low wall people sit on, open where the step is
            float doorX = (rnd.Next(3) - 1) * W * 0.12f;
            mb.Box(Wood, new Vector3(doorX, y0 + 1.05f, hd + 0.03f), new Vector3(1.0f, 2.1f, 0.07f));
            foreach (float s in new[] { -1f, 1f })
            {
                float wx = s * W * 0.31f;
                mb.Box(Wood, new Vector3(wx, y0 + 1.6f, hd + 0.03f), new Vector3(1.25f, 1.3f, 0.07f));
                mb.Box(Glass, new Vector3(wx, y0 + 1.6f, hd + 0.05f), new Vector3(1.03f, 1.08f, 0.06f));
                mb.Box(Wood, new Vector3(s * (hw + 0.03f), y0 + 1.6f, 0), new Vector3(0.07f, 1.3f, 1.25f));
                mb.Box(Glass, new Vector3(s * (hw + 0.05f), y0 + 1.6f, 0), new Vector3(0.06f, 1.08f, 1.03f));
            }
        }

        /// <summary>The newer kind of house: concrete, two floors, a balcony over the porch, sunshades over the windows, and as many colours as the owner
        /// likes.</summary>
        static void TerraceHouse(MeshBuilder mb, float W, float D, System.Random rnd, bool detail)
        {
            const float y0 = 0.5f;
            const float H = 3.0f;
            float hw = W / 2;
            float hd = D / 2;
            float y1 = y0 + H;
            float y2 = y1 + 0.14f + H;
            float porch = 2.4f;
            float side = rnd.Next(2) == 0 ? 1f : -1f;
            float boxW = W * 0.42f;
            float boxX = side * (hw - boxW * 0.5f); // one bay stands forward in the second colour
            mb.Box(Concrete, new Vector3(0, y0 - 0.9f, porch * 0.5f), new Vector3(W + 0.5f, 1.8f, D + 0.5f + porch));
            if (detail)
            {
                mb.Box(Concrete, new Vector3(-side * W * 0.22f, y0 - 1.1f, hd + porch + 0.35f), new Vector3(1.8f, 1.4f, 0.6f));
            }

            foreach ((float low, float high) in new[] { (y0, y1), (y1 + 0.14f, y2) })
            {
                float h = high - low;
                Wall(mb, Plaster, new Vector3(hw, low, hd), new Vector3(-hw, low, hd), h);
                Wall(mb, Plaster, new Vector3(-hw, low, -hd), new Vector3(hw, low, -hd), h);
                Wall(mb, Plaster, new Vector3(hw, low, -hd), new Vector3(hw, low, hd), h);
                Wall(mb, Plaster, new Vector3(-hw, low, hd), new Vector3(-hw, low, -hd), h);
            }
            mb.Box(Trim, new Vector3(boxX, (y0 + y2) * 0.5f + 0.25f, hd + 0.45f), new Vector3(boxW, y2 - y0 + 0.5f, 0.9f)); // the bay
            mb.Box(Concrete, new Vector3(0, y1 + 0.07f, porch * 0.5f), new Vector3(W + 0.7f, 0.14f, D + 0.7f + porch));
            mb.Box(Concrete, new Vector3(0, y2 + 0.07f, 0.3f), new Vector3(W + 1.0f, 0.14f, D + 1.6f)); // floor and roof slabs
            foreach (
                (Vector3 c, Vector3 size) in new[]
                {
                    (new Vector3(0, y2 + 0.42f, hd + 0.95f), new Vector3(W + 0.8f, 0.56f, 0.12f)),
                    (new Vector3(0, y2 + 0.42f, -hd - 0.35f), new Vector3(W + 0.8f, 0.56f, 0.12f)),
                    (new Vector3(hw + 0.36f, y2 + 0.42f, 0.3f), new Vector3(0.12f, 0.56f, D + 1.4f)),
                    (new Vector3(-hw - 0.36f, y2 + 0.42f, 0.3f), new Vector3(0.12f, 0.56f, D + 1.4f)),
                }
            )
            {
                mb.Box(Plaster, c, size);
            }

            if (rnd.Next(2) == 0)
            {
                float e = hd + 1.5f;
                float rise = 1.5f;
                float ry = y2 + 0.62f;
                Vector3 a = new(hw + 0.7f, ry - 0.5f, e);
                Vector3 b = new(-hw - 0.7f, ry - 0.5f, e);
                Vector3 c = new(-hw - 0.7f, ry + rise, 0f);
                Vector3 d = new(hw + 0.7f, ry + rise, 0f);
                Vector3 a2 = new(-hw - 0.7f, ry - 0.5f, -e + 0.6f);
                Vector3 b2 = new(hw + 0.7f, ry - 0.5f, -e + 0.6f);
                Vector3 dn = Vector3.down * 0.08f;
                mb.Quad(Roof, a, b, c, d);
                mb.Quad(Roof, a2, b2, d, c);
                mb.Quad(Iron, b + dn, a + dn, d + dn, c + dn);
                mb.Quad(Iron, b2 + dn, a2 + dn, c + dn, d + dn);
            } // many put a tiled roof over the terrace
            else if (detail)
            {
                mb.Box(Plaster, new Vector3(-side * W * 0.28f, y2 + 1.2f, -hd * 0.4f), new Vector3(2.2f, 2.1f, 2.6f));
                mb.Box(Glass, new Vector3(side * W * 0.2f, y2 + 0.75f, -hd * 0.3f), new Vector3(1.2f, 1.2f, 1.2f));
            } // the head of the stairs, and the black water tank
            if (!detail)
            {
                return;
            }

            float clear = W - boxW;
            for (int i = 0; i < 2; i++)
            {
                float x = -side * hw + side * (0.2f + i * (clear - 0.4f));
                mb.Box(Trim, new Vector3(x, (y0 + y1) * 0.5f, hd + porch - 0.15f), new Vector3(0.3f, H, 0.3f));
            } // porch pillars
            float railX = -side * (hw - clear * 0.5f);
            float railZ = hd + porch + 0.1f;
            mb.Box(Trim, new Vector3(railX, y1 + 1.12f, railZ), new Vector3(clear, 0.1f, 0.12f));
            mb.Box(Plaster, new Vector3(railX, y1 + 0.3f, railZ), new Vector3(clear, 0.32f, 0.1f));
            for (int i = 0; i <= 8; i++)
            {
                mb.Box(Trim, new Vector3(railX - clear * 0.5f + clear * i / 8f, y1 + 0.7f, railZ), new Vector3(0.07f, 0.8f, 0.07f));
            }

            mb.Box(Trim, new Vector3(-side * hw, y1 + 1.12f, hd + porch * 0.5f), new Vector3(0.12f, 0.1f, porch));
            mb.Box(Plaster, new Vector3(-side * hw, y1 + 0.45f, hd + porch * 0.5f), new Vector3(0.1f, 0.62f, porch));
            float doorX = -side * (hw - clear * 0.35f);
            foreach (float low in new[] { y0, y1 + 0.14f })
            {
                mb.Box(Wood, new Vector3(doorX, low + 1.05f, hd + 0.03f), new Vector3(1.05f, 2.1f, 0.07f));
                Window(new Vector3(doorX + side * 1.7f, low + 1.55f, hd), Vector3.forward, 1.2f);
                Window(new Vector3(boxX, low + 1.55f, hd + 0.9f), Vector3.forward, Mathf.Min(1.7f, boxW - 0.7f));
                foreach (float s in new[] { -1f, 1f })
                {
                    Window(new Vector3(s * hw, low + 1.55f, -hd * 0.3f), Vector3.right * s, 1.2f);
                }

                Window(new Vector3(-W * 0.2f, low + 1.55f, -hd), Vector3.back, 1.2f);
            }
            void Window(Vector3 at, Vector3 out_, float w)
            {
                bool x = Mathf.Abs(out_.x) > 0.5f;
                Vector3 S(float along, float up, float deep) => x ? new Vector3(deep, up, along) : new Vector3(along, up, deep);
                mb.Box(Trim, at + out_ * 0.02f, S(w + 0.24f, 1.5f, 0.06f));
                mb.Box(Glass, at + out_ * 0.04f, S(w, 1.26f, 0.06f));
                mb.Box(Concrete, at + out_ * 0.28f + Vector3.up * 0.86f, S(w + 0.6f, 0.08f, 0.56f));
                for (int k = 1; k < 3; k++)
                {
                    Vector3 bar = (x ? Vector3.forward : Vector3.right) * (w * (k / 3f - 0.5f));
                    mb.Box(Wood, at + out_ * 0.055f + bar, S(0.05f, 1.26f, 0.06f));
                }
            }
        }

        const float ShopFloor = 0.3f;

        /// <summary>The middle of the open front of one of a building's shops, on its floor.</summary>
        public static Vector3 ShopFront(Site s, int unit)
        {
            float w = s.Width / s.Trades.Length;
            return new Vector3(-s.Width * 0.5f + (unit + 0.5f) * w, ShopFloor, s.Depth * 0.5f);
        }

        /// <summary>A shop row: shutters and a painted name board below, in a town one or two floors with windows above.</summary>
        static void Shop(MeshBuilder mb, Site site, int storeys, System.Random rnd, bool detail)
        {
            const float y0 = ShopFloor;
            const float wallH = 3.2f;
            const float upperH = 2.9f;
            float W = site.Width;
            float D = site.Depth;
            float hw = W / 2;
            float hd = D / 2;
            float y1 = y0 + wallH;
            mb.Box(Concrete, new Vector3(0, y0 - 0.9f, 0.6f), new Vector3(W + 0.4f, 1.8f, D + 1.6f));
            Wall(mb, Plaster, new Vector3(-hw, y0, -hd), new Vector3(hw, y0, -hd), wallH);
            Wall(mb, Plaster, new Vector3(hw, y0, -hd), new Vector3(hw, y0, hd), wallH);
            Wall(mb, Plaster, new Vector3(-hw, y0, hd), new Vector3(-hw, y0, -hd), wallH);
            mb.Box(Concrete, new Vector3(0, y1 + 0.09f, 0), new Vector3(W + 0.5f, 0.18f, D + 0.5f));
            mb.Box(Trim, new Vector3(0, y1 - 0.28f, hd + 0.04f), new Vector3(W, 0.56f, 0.1f));
            // The same walls seen from inside, and steps up from the road: the floor is level and the road beside it is not.
            Wall(mb, Plaster, new Vector3(hw - 0.03f, y0, hd), new Vector3(hw - 0.03f, y0, -hd), wallH);
            Wall(mb, Plaster, new Vector3(-hw + 0.03f, y0, -hd), new Vector3(-hw + 0.03f, y0, hd), wallH);
            for (int k = 1; k <= 3; k++)
            {
                mb.Box(Concrete, new Vector3(0f, y0 - 0.18f * k - 0.5f, hd + 1.4f + 0.13f * k), new Vector3(W + 0.4f, 1f, 0.26f * k));
            }

            int bays = site.Trades.Length;
            float bw = W / bays;
            for (int i = 0; i < bays; i++)
            {
                bool open = (site.Open >> i & 1) != 0;
                float xc = -hw + (i + 0.5f) * bw;
                float sh = open ? 0.24f : 2.64f;
                float half = bw * 0.5f - 0.05f;
                float back = hd - 3.55f;
                mb.Box(Iron, new Vector3(xc, y1 - 0.56f - sh / 2, hd - 0.06f), new Vector3(bw - 0.3f, sh, 0.05f));
                if (i > 0)
                {
                    mb.Box(Plaster, new Vector3(-hw + i * bw, y0 + wallH * 0.5f, 0f), new Vector3(0.1f, wallH, D - 0.1f));
                }

                if (!open)
                {
                    continue;
                }
                // An open shop: the room is put in by Bazaar.Fit. From far off its goods are a picture on the wall.
                mb.Quad(
                    Plaster,
                    new Vector3(xc + half, y0, back),
                    new Vector3(xc - half, y0, back),
                    new Vector3(xc - half, y1, back),
                    new Vector3(xc + half, y1, back)
                );
                if (!detail)
                {
                    mb.Picture(
                        Goods,
                        new Vector3(xc + 1.2f, y0 + 0.4f, back + 0.3f),
                        new Vector3(xc - 1.2f, y0 + 0.4f, back + 0.3f),
                        new Vector3(xc - 1.2f, y0 + 2.3f, back + 0.3f),
                        new Vector3(xc + 1.2f, y0 + 2.3f, back + 0.3f),
                        new Rect(0f, 0f, 1f, 1f)
                    );
                }
            }
            // Boards over the awning, where they are read from the road: one for each shop.
            float ya = y1 - 0.62f,
                za = hd + 2.1f,
                by = y1 + 0.16f,
                bz = hd + 0.36f;
            int boards = bays;
            float full = W / boards - 0.3f;
            float tall = Mathf.Min(1.05f, full / 4f);
            float wide = tall * 4f;
            for (int k = 0; k < boards; k++)
            {
                int t = site.Trades[k];
                float x = (k + 0.5f - boards * 0.5f) * W / boards;
                mb.Picture(
                    Board,
                    new Vector3(x + wide * 0.5f, by, bz),
                    new Vector3(x - wide * 0.5f, by, bz),
                    new Vector3(x - wide * 0.5f, by + tall, bz),
                    new Vector3(x + wide * 0.5f, by + tall, bz),
                    new Rect(t % 4 * 0.25f, 1f - (t / 4 + 1) * 0.125f, 0.25f, 0.125f)
                );
                if (detail)
                {
                    mb.Box(Wood, new Vector3(x, by + tall * 0.5f, bz - 0.045f), new Vector3(wide + 0.06f, tall + 0.06f, 0.07f));
                }
            }
            for (int f = 1; f < storeys; f++)
            {
                float low = y1 + 0.18f + (f - 1) * (upperH + 0.18f);
                float high = low + upperH;
                float back = f == 1 ? 0f : 0f;
                Wall(mb, Plaster, new Vector3(hw, low, hd - back), new Vector3(-hw, low, hd - back), upperH);
                Wall(mb, Plaster, new Vector3(-hw, low, -hd), new Vector3(hw, low, -hd), upperH);
                Wall(mb, Plaster, new Vector3(hw, low, -hd), new Vector3(hw, low, hd), upperH);
                Wall(mb, Plaster, new Vector3(-hw, low, hd), new Vector3(-hw, low, -hd), upperH);
                mb.Box(Concrete, new Vector3(0, high + 0.09f, 0.1f), new Vector3(W + 0.6f, 0.18f, D + 0.8f));
                if (!detail)
                {
                    continue;
                }

                for (int i = 0; i < bays; i++)
                {
                    float xc = -hw + (i + 0.5f) * bw;
                    float wy = low + (f == 1 ? 1.95f : 1.5f);
                    float wh = f == 1 ? 1.1f : 1.3f;
                    mb.Box(Trim, new Vector3(xc, wy, hd + 0.02f), new Vector3(1.5f, wh + 0.2f, 0.06f));
                    mb.Box(Glass, new Vector3(xc, wy, hd + 0.04f), new Vector3(1.28f, wh, 0.06f));
                    mb.Box(Concrete, new Vector3(xc, wy + wh * 0.5f + 0.2f, hd + 0.28f), new Vector3(1.9f, 0.08f, 0.5f));
                }
                foreach (float x in new[] { -hw + 0.12f, hw - 0.12f })
                {
                    mb.Box(Trim, new Vector3(x, (low + high) * 0.5f, hd + 0.05f), new Vector3(0.26f, upperH, 0.12f));
                }
            }
            if (storeys > 1 || rnd.Next(3) == 0)
            {
                float top = storeys > 1 ? y1 + 0.18f + (storeys - 1) * (upperH + 0.18f) : y1 + 0.18f;
                if (storeys > 1)
                {
                    foreach (
                        (Vector3 c, Vector3 size) in new[]
                        {
                            (new Vector3(0, top + 0.35f, hd + 0.4f), new Vector3(W + 0.5f, 0.7f, 0.12f)),
                            (new Vector3(hw + 0.2f, top + 0.35f, 0), new Vector3(0.12f, 0.7f, D + 0.7f)),
                            (new Vector3(-hw - 0.2f, top + 0.35f, 0), new Vector3(0.12f, 0.7f, D + 0.7f)),
                        }
                    )
                    {
                        mb.Box(Trim, c, size);
                    }
                }
            }
            Vector3 a = new(hw + 0.2f, ya - 0.5f, za);
            Vector3 b = new(-hw - 0.2f, ya - 0.5f, za);
            Vector3 c0 = new(-hw - 0.2f, ya, hd);
            Vector3 d = new(hw + 0.2f, ya, hd);
            Vector3 dn = Vector3.down * 0.03f;
            mb.Quad(Iron, a, b, c0, d);
            if (!detail)
            {
                return;
            }

            mb.Quad(Iron, b + dn, a + dn, d + dn, c0 + dn);
            for (int i = 0; i <= bays; i++)
            {
                mb.Box(Trim, new Vector3(-hw + i * bw, y0 + wallH / 2, hd - 0.05f), new Vector3(0.3f, wallH, 0.3f));
            }

            for (int i = 0; i <= bays; i++)
            {
                mb.Box(
                    Iron,
                    new Vector3(-hw + i * bw, (y0 + ya - 0.5f) / 2 - 0.3f, za - 0.12f),
                    new Vector3(0.07f, ya - 0.5f - y0 + 0.6f, 0.07f)
                );
            }
        }
    }
}
