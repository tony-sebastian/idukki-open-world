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
    public static partial class BuildingFactory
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
            MixPaints();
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
            _tiles = MaterialLibrary.Pbr("M_Roof_ClayTiles", "ClayRoofTiles", 1.6f, Surfaces.ClayTiles);
            _wood = MaterialLibrary.Pbr("M_Wood_Door", "WoodDoor", 1.1f, Surfaces.Wood);
            _glass = MaterialLibrary.Save(
                new Material(MaterialLibrary.Load<Shader>("Assets/_Project/Art/Shaders/IdukkiWindow.shader"))
                {
                    name = "M_Window_Dark",
                    enableInstancing = true,
                },
                "M_Window_Dark"
            );
            Weather();
            FarHouse.Begin(_tiles, _glass);
        }

        static readonly Color s_black = new Color(0.10f, 0.10f, 0.085f);
        static readonly Color s_rust = new Color(0.26f, 0.12f, 0.055f);

        static void MixPaints()
        {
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
            static Color C(float r, float g, float b) => Surfaces.OldPaint(new Color(r, g, b));
            _plaster = new Material[paints.Length];
            _trim = new Material[paints.Length];
            for (int i = 0; i < paints.Length; i++)
            {
                _plaster[i] = MaterialLibrary.Weathered(
                    "M_Plaster_Tint" + i,
                    "PaintedPlaster",
                    2.5f,
                    paints[i].wall,
                    new Wear(0.85f, 0.55f + 0.1f * (i % 4), 0.55f + 0.1f * (i % 5), 0.6f, s_black, 0.86f),
                    0.7f
                );
                _trim[i] = MaterialLibrary.Weathered(
                    "M_Plaster_Trim" + i,
                    "PaintedPlaster",
                    1.5f,
                    paints[i].trim,
                    new Wear(0.85f, 0.6f, 0.8f, 0.5f, s_black, 0.84f),
                    0.4f
                );
            }
        }

        static void Weather()
        {
            _concrete = MaterialLibrary.Weathered(
                "M_Concrete_Weathered",
                "WornConcrete",
                2.5f,
                Surfaces.Concrete,
                new Wear(0.7f, 0.9f, 1f, 0f, s_black, 0.8f)
            );
            _iron = MaterialLibrary.Weathered(
                "M_Iron_Weathered",
                "CorrugatedIron",
                1.2f,
                Surfaces.Iron,
                new Wear(0f, 0.3f, 1f, 0f, s_rust, 0.85f)
            );
        }

        /// <summary>Each tile keeps its building meshes in a file of its own.</summary>
        public static void NextTile(string tile)
        {
            _meshHost = null;
            _tile = tile;
        }

        static string _tile;

        /// <summary>Walks the roads and proposes building sites: a shop row at the hamlet centre and homesteads along the lanes.</summary>
        public static List<Site> ChooseSites(WorldBuild build, int seed, List<Site> homes) => new SiteChooser(build, seed, homes).Run();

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
                MakeLevel(s, level, go, paint, lods);
            }
            var group = go.AddComponent<LODGroup>();
            group.fadeMode = LODFadeMode.None; // both shapes have the same walls and colours: nothing to go over softly (P-0087)
            group.SetLODs(lods);
            group.RecalculateBounds();
            return go;
        }

        static void MakeLevel(Site s, int level, GameObject go, int paint, LOD[] lods)
        {
            var rnd = new System.Random(s.Seed);
            var mb = new MeshBuilder(Parts);
            bool detail = level == 0;
            Shape(s, rnd, mb, detail);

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
            Keep(mesh);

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
            FitTheShops(s, level, go, shown);

            lods[level] = new LOD(level == 0 ? 0.075f : 0.006f, shown.ToArray());
        }

        static void FitTheShops(Site s, int level, GameObject go, List<Renderer> shown)
        {
            if (level == 0 && s.Shop)
            {
                for (int u = 0; u < s.Trades.Length; u++)
                {
                    if ((s.Open >> u & 1) != 0)
                    {
                        shown.Add(
                            Bazaar.Fit(go.transform, s.Trades[u], ShopFront(s, u), (s.Seed * 31 + u * 47 & 0x7fffffff) % 100, s.Storeys > 1)
                        );
                    }
                }
            }
        }

        static void Keep(Mesh mesh)
        {
            if (_meshHost == null)
            {
                AssetDatabase.CreateAsset(mesh, $"{_gen}/Tiles/{_tile}_Buildings.asset");
                _meshHost = mesh;
            }
            else
            {
                AssetDatabase.AddObjectToAsset(mesh, _meshHost);
            }
        }

        static void Shape(Site s, System.Random rnd, MeshBuilder mb, bool detail)
        {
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

        static void House(MeshBuilder mb, float W, float D, System.Random rnd, bool detail) => new HouseShape(mb, W, D, rnd, detail).Run();

        /// <summary>The newer kind of house: concrete, two floors, a balcony over the porch, sunshades over the windows, and as many colours as the owner
        /// likes.</summary>
        static void TerraceHouse(MeshBuilder mb, float W, float D, System.Random rnd, bool detail) =>
            new TerraceShape(mb, W, D, rnd, detail).Run();

        const float ShopFloor = 0.3f;

        /// <summary>The middle of the open front of one of a building's shops, on its floor.</summary>
        public static Vector3 ShopFront(Site s, int unit)
        {
            float w = s.Width / s.Trades.Length;
            return new Vector3(-s.Width * 0.5f + (unit + 0.5f) * w, ShopFloor, s.Depth * 0.5f);
        }

        /// <summary>A shop row: shutters and a painted name board below, in a town one or two floors with windows above.</summary>
        static void Shop(MeshBuilder mb, Site site, int storeys, System.Random rnd, bool detail) =>
            new ShopShape(mb, site, storeys, rnd, detail).Run();
    }
}
