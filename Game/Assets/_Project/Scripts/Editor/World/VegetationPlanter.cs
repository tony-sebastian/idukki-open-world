using System.Collections.Generic;
using Idukki.Editor.Art;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>Import step: trees, undergrowth and grass on the terrain, placed from satellite land cover and kept off roads, water and yards.</summary>
    public static class VegetationPlanter
    {
        /// <summary>Forest: closed canopy on tree-cover cells, coconut palms near homes, cardamom undergrowth along the roads. Returns how many.</summary>
        public static int PlantTrees(WorldBuild build, List<VegetationFactory.Prototype> vegetation)
        {
            const float TreeCell = 7.5f, ShrubCell = 3.6f;
            HeightField ground = build.Ground;
            var planter = new TreeList(build, vegetation);

            for (float z = build.Core.yMin - TreeCell * 0.5f; z < build.Core.yMax + TreeCell; z += TreeCell)
                for (float x = build.Core.xMin - TreeCell * 0.5f; x < build.Core.xMax + TreeCell; x += TreeCell)
                {
                    float px = x + (planter.Chance() - 0.5f) * TreeCell * 0.9f, pz = z + (planter.Chance() - 0.5f) * TreeCell * 0.9f;
                    var p = new Vector2(px, pz);
                    byte cover = build.CoverAt(p);
                    float density = cover == LandCoverClass.Trees ? 0.66f : cover == LandCoverClass.BuiltUp ? 0.16f : 0.08f;
                    if (planter.Chance() > density) continue;
                    float house = build.HouseNear.Distance(p);
                    if (planter.OnRoad(p, 2.4f) || build.SignNear.Distance(p) < 5f || build.WaterNear.Distance(p) < 5.5f || house < 11f || ground.SlopeDegrees(p) > 56f) continue;

                    // Coconut, banana and flowering trees where people live; along the roads the trees that were planted for their flowers; in the forest here and
                    // there a tulip tree or a konna alight among the greens. Jacaranda and silver oak belong to the cooler heights.
                    float pick = planter.Chance(), special = planter.Chance(), road = build.RoadNear.Distance(p), height = ground.Sample(p) + build.Plan.Region.minHeight; bool high = height > 850f; string flowering = high && pick < 0.45f ? "Tree_Jacaranda_A" : pick < 0.62f ? "Tree_Gulmohar_A" : pick < 0.82f ? "Tree_Konna_A" : "Tree_TulipTree_A";
                    string kind = house < 45f && special < 0.26f ? "Tree_Coconut_A" : house < 38f && special < 0.40f ? "Plant_Banana_A" : (house < 45f || road < 20f) && special > 0.86f ? flowering : special > 0.985f ? (pick < 0.6f ? "Tree_TulipTree_A" : "Tree_Konna_A") : special > 0.93f ? "Tree_Copper_A" : high && special > 0.80f ? "Tree_SilverOak_A"
                        : pick < 0.52f ? "Tree_Broadleaf_A" : pick < 0.80f ? "Tree_Broadleaf_B" : "Tree_Broadleaf_C";
                    bool solid = build.RoadNear.Distance(p) < 16f;           // only trees a vehicle can reach need a collider
                    planter.Add(solid && kind != "Plant_Banana_A" ? kind + "_Solid" : kind, p, 0.80f, 1.30f);
                }

            for (float z = build.Core.yMin - ShrubCell * 0.5f; z < build.Core.yMax + ShrubCell; z += ShrubCell)
                for (float x = build.Core.xMin - ShrubCell * 0.5f; x < build.Core.xMax + ShrubCell; x += ShrubCell)
                {
                    float px = x + (planter.Chance() - 0.5f) * ShrubCell, pz = z + (planter.Chance() - 0.5f) * ShrubCell;
                    var p = new Vector2(px, pz);
                    if (build.RoadNear.Distance(p) > 34f || planter.Chance() > 0.55f) continue;
                    if (planter.OnRoad(p, 1.3f) || build.SignNear.Distance(p) < 3f || build.WaterNear.Distance(p) < 4f || build.HouseNear.Distance(p) < 9f || ground.SlopeDegrees(p) > 50f) continue;
                    planter.Add("Shrub_Cardamom_A", p, 0.65f, 1.15f);
                }
            // Gardens: crotons by the wall, a bougainvillea at one corner, bananas behind the kitchen.
            foreach (BuildingFactory.Site site in build.Sites)
            {
                if (site.Shop) continue; var turn = Quaternion.Euler(0f, site.Yaw, 0f); float w = site.Width * 0.5f, d = site.Depth * 0.5f; if (site.Home.HasValue) continue;
                void Put(string kind, float x, float z, float small, float large) { Vector3 o = turn * new Vector3(x + (planter.Chance() - 0.5f) * 0.8f, 0f, z + (planter.Chance() - 0.5f) * 0.8f); var p = new Vector2(site.P.x + o.x, site.P.y + o.z); if (!planter.OnRoad(p, 1.4f) && build.WaterNear.Distance(p) > 3f && build.SignNear.Distance(p) > 4f) planter.Add(kind, p, small, large); }
                float side = planter.Chance() < 0.5f ? 1f : -1f; for (int i = 0; i < 5; i++) if (planter.Chance() < 0.7f) Put("Shrub_Croton_A", side * (w + 1.0f), d + 2.2f - i * 1.3f, 0.8f, 1.3f); if (planter.Chance() < 0.55f) Put("Shrub_Bougainvillea_A", -side * (w + 1.9f), d + 1.6f, 0.8f, 1.25f); if (planter.Chance() < 0.6f) for (int i = 0; i < 3; i++) Put("Plant_Banana_A", side * (w * 0.6f - i * 2.4f), -d - 3.2f, 0.75f, 1.15f);
            }
            return planter.Finish();
        }

        /// <summary>
        /// Grass tufts as terrain details, so bare ground texture is not what the player looks at up close.
        /// Thick on sunlit verges and open land, in patches under the trees, none on roads, yards, water, laterite cuts or very steep ground.
        /// </summary>
        public static void PlantGrass(WorldBuild build)
        {
            const int Cells = 1024;
            const int Seed = 977;
            const float Thinnest = 0.22f;                    // grass grows in patches; a lone tuft on bare ground looks planted
            const float BladesPerCell = 13f;                 // metre-wide strips of blades per 2 m cell
            TerrainData terrain = build.Terrain;
            DescribeGrass(terrain, Cells);

            HeightField ground = build.Ground;
            var grass = new int[Cells, Cells];
            var random = new System.Random(Seed);
            for (int z = 0; z < Cells; z++)
                for (int x = 0; x < Cells; x++)
                {
                    float wx = build.Core.x + (x + 0.5f) * build.Core.width / Cells, wz = build.Core.y + (z + 0.5f) * build.Core.height / Cells, nx = wx + build.Shift.x + 700f, nz = wz + build.Shift.y + 700f;
                    int hx = Mathf.Min(ground.Res - 1, (int)(wx / ground.Cx + 0.5f)), hz = Mathf.Min(ground.Res - 1, (int)(wz / ground.Cz + 0.5f));
                    if (build.Road.Covers(hz, hx, 0.9f) || build.Pad.Covers(hz, hx, 1.2f) || build.Water.Covers(hz, hx, 3.6f) || build.Plan.Region.Lakes.Inside(wx + build.Shift.x, wz + build.Shift.y) > 0) continue;
                    if (ground.SlopeDegrees(hx, hz) > 46f) continue;

                    float verge = 0f;
                    if (build.Road.Reaches(hz, hx))
                    {
                        float flat = build.Road.Flat[hz, hx];
                        verge = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(flat + 2f, flat + 10f, build.Road.Distance[hz, hx]));
                    }
                    float open = WorldBuild.Openness(build.CoverAt(new Vector2(wx, wz)));
                    float patches = Mathf.SmoothStep(0.56f, 0.74f, TerrainBuilder.Noise(nx, nz, 31f, 5f)) * 0.75f;
                    float thickness = Mathf.Clamp01(Mathf.Max(open * 0.85f, verge * 0.9f) + patches) * Mathf.Lerp(0.55f, 1f, TerrainBuilder.Noise(nx, nz, 3.1f, 88f));
                    if (thickness < Thinnest) continue;

                    float blades = thickness * BladesPerCell;
                    int whole = (int)blades;
                    grass[z, x] = Mathf.Min(16, whole + (random.NextDouble() < blades - whole ? 1 : 0));
                }
            terrain.SetDetailLayer(0, 0, 0, grass);
            EditorUtility.SetDirty(terrain);
        }

        static void DescribeGrass(TerrainData terrain, int cells)
        {
            terrain.SetDetailResolution(cells, 32);
            terrain.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
            terrain.detailPrototypes = new[]
            {
                new DetailPrototype
                {
                    usePrototypeMesh = false,
                    prototypeTexture = MaterialLibrary.Load<Texture2D>("Assets/_Project/Art/Vegetation/Textures/T_Grass_Strip_Albedo.png"),
                    renderMode = DetailRenderMode.Grass,
                    minWidth = 1.0f,
                    maxWidth = 1.7f,
                    minHeight = 0.24f,
                    maxHeight = 0.58f,
                    healthyColor = new Color(0.86f, 0.94f, 0.72f),
                    dryColor = new Color(0.80f, 0.82f, 0.56f),
                    noiseSpread = 0.35f,
                    alignToGround = 0f,
                    useInstancing = false,
                },
            };
            terrain.wavingGrassStrength = 0.35f;
            terrain.wavingGrassSpeed = 0.35f;
            terrain.wavingGrassAmount = 0.22f;
            terrain.wavingGrassTint = new Color(0.72f, 0.72f, 0.72f);
        }

        /// <summary>
        /// The trees being planted. All chance comes from one seeded sequence, so the same world grows the same forest: adding, removing or
        /// reordering a <see cref="Chance"/> moves every plant after it.
        /// </summary>
        sealed class TreeList
        {
            const int Seed = 4711;
            readonly WorldBuild _build;
            readonly System.Random _random;
            readonly Dictionary<string, int> _index = new Dictionary<string, int>();
            readonly List<TreeInstance> _trees = new List<TreeInstance>();

            public TreeList(WorldBuild build, List<VegetationFactory.Prototype> vegetation)
            {
                _build = build; _random = new System.Random(Seed + build.TileX * 131 + build.TileZ * 7919);
                var prototypes = new List<TreePrototype>();
                foreach (VegetationFactory.Prototype kind in vegetation)
                {
                    _index[kind.Name] = prototypes.Count;
                    prototypes.Add(new TreePrototype { prefab = kind.Prefab });
                    if (!kind.SolidPrefab) continue;
                    _index[kind.Name + "_Solid"] = prototypes.Count;
                    prototypes.Add(new TreePrototype { prefab = kind.SolidPrefab });
                }
                build.Terrain.treePrototypes = prototypes.ToArray();
            }

            public float Chance() => (float)_random.NextDouble();

            public bool OnRoad(Vector2 p, float clearance)
            {
                HeightField ground = _build.Ground;
                int x = Mathf.Clamp(Mathf.RoundToInt(p.x / ground.Cx), 0, ground.Res - 1);
                int z = Mathf.Clamp(Mathf.RoundToInt(p.y / ground.Cz), 0, ground.Res - 1);
                return _build.Road.Covers(z, x, clearance);
            }

            public void Add(string kind, Vector2 p, float smallest, float largest)
            {
                float scale = Mathf.Lerp(smallest, largest, Chance()); if (!_build.Owns(p)) return; Rect core = _build.Core;
                _trees.Add(new TreeInstance
                {
                    position = new Vector3((p.x - core.x) / core.width, 0, (p.y - core.y) / core.height),
                    prototypeIndex = _index[kind],
                    widthScale = scale * Mathf.Lerp(0.9f, 1.1f, Chance()),
                    heightScale = scale,
                    rotation = Chance() * Mathf.PI * 2f,
                    color = Color.white,
                    lightmapColor = Color.white,
                });
            }

            public int Finish()
            {
                _build.Terrain.SetTreeInstances(_trees.ToArray(), true);
                return _trees.Count;
            }
        }
    }
}
