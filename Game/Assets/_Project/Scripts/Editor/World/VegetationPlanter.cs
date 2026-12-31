using System;
using System.Collections.Generic;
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
            const float TreeCell = 7.5f;
            const float ShrubCell = 3.6f;
            HeightField ground = build.Ground;
            var planter = new TreeList(build, vegetation);
            Field[] fields = build.Plan.Region.fields ?? System.Array.Empty<Field>();
            bool InField(Vector2 p)
            {
                foreach (Field f in fields)
                {
                    if (f.Has(p + build.Shift, 1.5f))
                    {
                        return true;
                    }
                }

                return false;
            }

            // Behind two houses of three a holding of his own: pepper on its trees, or cardamom.
            var gardens = new List<(BuildingFactory.Site site, bool pepper)>();
            foreach (BuildingFactory.Site s in build.Sites)
            {
                if (!s.Shop && s.Landmark == null && !s.Home.HasValue && Mathf.Abs(s.Seed) % 3 != 2)
                {
                    gardens.Add((s, Mathf.Abs(s.Seed) % 3 == 0));
                }
            }

            bool InGarden(Vector2 p, float beyond)
            {
                foreach (var (s, _) in gardens)
                {
                    if ((s.P - p).sqrMagnitude > 40f * 40f)
                    {
                        continue;
                    }

                    Vector3 q = Quaternion.Euler(0f, -s.Yaw, 0f) * new Vector3(p.x - s.P.x, 0f, p.y - s.P.y);
                    if (
                        Mathf.Abs(q.x) < GardenHalf + beyond
                        && q.z < -s.Depth * 0.5f - 4f + beyond
                        && q.z > -s.Depth * 0.5f - 4f - GardenLong - beyond
                    )
                    {
                        return true;
                    }
                }
                return false;
            }

            for (float z = build.Core.yMin - TreeCell * 0.5f; z < build.Core.yMax + TreeCell; z += TreeCell)
            {
                for (float x = build.Core.xMin - TreeCell * 0.5f; x < build.Core.xMax + TreeCell; x += TreeCell)
                {
                    float px = x + (planter.Chance() - 0.5f) * TreeCell * 0.9f;
                    float pz = z + (planter.Chance() - 0.5f) * TreeCell * 0.9f;
                    var p = new Vector2(px, pz);
                    byte cover = build.CoverAt(p);
                    float density =
                        cover == LandCoverClass.Trees ? 0.62f
                        : cover == LandCoverClass.BuiltUp ? 0.16f
                        : 0.08f;
                    if (planter.Chance() > density)
                    {
                        continue;
                    }

                    float house = build.HouseNear.Distance(p);
                    if (
                        planter.OnRoad(p, 2.4f)
                        || build.SignNear.Distance(p) < 5f
                        || build.WaterNear.Distance(p) < 5.5f
                        || house < 11f
                        || ground.SlopeDegrees(p) > 56f
                    )
                    {
                        continue;
                    }

                    if (
                        build.Hidden is { } hidden && Vector2.Distance(p, hidden) < HiddenPlantation.Clearing
                        || InField(p)
                        || InGarden(p, 2f)
                    )
                    {
                        continue;
                    }

                    string kind = Kind(build, planter, p, house, cover, ground.Sample(p) + build.Plan.Region.minHeight);
                    bool solid = build.RoadNear.Distance(p) < 16f; // only trees a vehicle can reach need a collider
                    planter.Add(
                        solid && !kind.StartsWith("Plant", StringComparison.Ordinal) && !kind.StartsWith("Shrub", StringComparison.Ordinal)
                            ? kind + "_Solid"
                            : kind,
                        p,
                        0.80f,
                        1.30f
                    );
                }
            }

            for (float z = build.Core.yMin - ShrubCell * 0.5f; z < build.Core.yMax + ShrubCell; z += ShrubCell)
            {
                for (float x = build.Core.xMin - ShrubCell * 0.5f; x < build.Core.xMax + ShrubCell; x += ShrubCell)
                {
                    float px = x + (planter.Chance() - 0.5f) * ShrubCell;
                    float pz = z + (planter.Chance() - 0.5f) * ShrubCell;
                    var p = new Vector2(px, pz);
                    if (build.RoadNear.Distance(p) > 34f || planter.Chance() > 0.55f || InField(p) || InGarden(p, 1f))
                    {
                        continue;
                    }

                    if (
                        planter.OnRoad(p, 1.3f)
                        || build.SignNear.Distance(p) < 3f
                        || build.WaterNear.Distance(p) < 4f
                        || build.HouseNear.Distance(p) < 9f
                        || ground.SlopeDegrees(p) > 50f
                    )
                    {
                        continue;
                    }
                    // Under the trees coffee in some holdings, cardamom in the others.
                    planter.Add(
                        TerrainBuilder.Noise(p.x + build.Shift.x + 700f, p.y + build.Shift.y + 700f, 90f, 41f) > 0.60f
                            ? "Shrub_Coffee_A"
                            : "Shrub_Cardamom_A",
                        p,
                        0.65f,
                        1.15f
                    );
                }
            }

            foreach (Field f in fields)
            {
                PlantField(build, planter, f);
            }

            foreach (var garden in gardens)
            {
                KitchenGarden(build, planter, garden.site, garden.pepper);
            }

            TeaGardens(build, planter);
            if (build.Hidden is { } spot)
            {
                HiddenPlantation.Plant(build, spot, (kind, p) => planter.Add(kind, p, 0.75f, 1.2f), planter.Chance);
            }
            // Gardens: crotons by the wall, a bougainvillea at one corner, bananas behind the kitchen.
            foreach (BuildingFactory.Site site in build.Sites)
            {
                if (site.Shop || site.Landmark != null)
                {
                    continue;
                }

                var turn = Quaternion.Euler(0f, site.Yaw, 0f);
                float w = site.Width * 0.5f;
                float d = site.Depth * 0.5f;
                if (site.Home.HasValue)
                {
                    continue;
                }

                void Put(string kind, float x, float z, float small, float large)
                {
                    Vector3 o = turn * new Vector3(x + (planter.Chance() - 0.5f) * 0.8f, 0f, z + (planter.Chance() - 0.5f) * 0.8f);
                    var p = new Vector2(site.P.x + o.x, site.P.y + o.z);
                    if (!planter.OnRoad(p, 1.4f) && build.WaterNear.Distance(p) > 3f && build.SignNear.Distance(p) > 4f)
                    {
                        planter.Add(kind, p, small, large);
                    }
                }
                float side = planter.Chance() < 0.5f ? 1f : -1f;
                for (int i = 0; i < 5; i++)
                {
                    if (planter.Chance() < 0.7f)
                    {
                        Put("Shrub_Croton_A", side * (w + 1.0f), d + 2.2f - i * 1.3f, 0.8f, 1.3f);
                    }
                }

                if (planter.Chance() < 0.55f)
                {
                    Put("Shrub_Bougainvillea_A", -side * (w + 1.9f), d + 1.6f, 0.8f, 1.25f);
                }

                if (planter.Chance() < 0.6f)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        Put("Plant_Banana_A", side * (w * 0.6f - i * 2.4f), -d - 3.2f, 0.75f, 1.15f);
                    }
                }
            }
            return planter.Finish();
        }

        /// <summary>
        /// Which tree stands at a point: only kinds that grow in Idukki, and each where it does. Round the houses coconut (not in the cold), arecanut,
        /// jackfruit, mango, banana, cocoa and murikku with pepper;
        /// along roads the trees planted for their flowers; on the cardamom hills karuna, red cedar, jackfruit, silver oak with pepper, anjili and fishtail
        /// palm; bamboo by the water; eucalyptus in blocks high up;
        /// rubber and teak in blocks low down.
        /// </summary>
        static string Kind(WorldBuild build, TreeList planter, Vector2 p, float house, byte cover, float height)
        {
            float pick = planter.Chance();
            float special = planter.Chance();
            float road = build.RoadNear.Distance(p);
            float x = p.x + build.Shift.x + 700f;
            float z = p.y + build.Shift.y + 700f;
            float block = TerrainBuilder.Noise(x, z, 210f, 17f);
            bool high = height > 850f;
            string One(params (float share, string kind)[] of)
            {
                float sum = 0f;
                foreach (var o in of)
                {
                    sum += o.share;
                }

                float at = pick * sum;
                foreach (var o in of)
                {
                    at -= o.share;
                    if (at <= 0f)
                    {
                        return o.kind;
                    }
                }
                return of[^1].kind;
            }
            if ((house < 45f || road < 20f) && special > 0.90f)
            {
                return high
                    ? One((0.45f, "Tree_Jacaranda_A"), (0.25f, "Tree_Gulmohar_A"), (0.15f, "Tree_Konna_A"), (0.15f, "Tree_TulipTree_A"))
                    : One((0.60f, "Tree_Gulmohar_A"), (0.25f, "Tree_Konna_A"), (0.15f, "Tree_TulipTree_A"));
            }

            if (house < 45f && special < 0.80f)
            {
                return One(
                    (height < 950f ? 0.24f : 0.05f, "Tree_Coconut_A"),
                    (0.16f, "Tree_Arecanut_A"),
                    (0.15f, "Tree_Jackfruit_A"),
                    (0.10f, "Tree_Mango_A"),
                    (0.15f, "Plant_Banana_A"),
                    (height < 800f ? 0.08f : 0.01f, "Shrub_Cocoa_A"),
                    (0.12f, "Tree_Murikku_A")
                );
            }

            if (build.WaterNear.Distance(p) < 26f && special < 0.45f)
            {
                return "Tree_Bamboo_A";
            }

            if (cover == LandCoverClass.Trees && block > 0.66f)
            {
                if (height > 900f)
                {
                    return "Tree_Eucalyptus_A";
                }

                if (height < 520f)
                {
                    return "Tree_Rubber_A";
                }
            }
            if (cover == LandCoverClass.Trees && block < 0.27f && height < 620f)
            {
                return "Tree_Teak_A";
            }

            return One(
                (0.22f, "Tree_Karuna_A"),
                (0.17f, "Tree_RedCedar_A"),
                (0.15f, "Tree_Jackfruit_A"),
                (0.10f, "Tree_SilverOak_A"),
                (0.14f, "Tree_Anjili_A"),
                (0.08f, "Tree_Murikku_A"),
                (0.05f, "Tree_Mango_A"),
                (0.04f, "Tree_Fishtail_A"),
                (0.02f, "Tree_TulipTree_A")
            );
        }

        const float GardenHalf = 8f;
        const float GardenLong = 15f;

        // A plant may stand here: on no road, in no water, in nobody's yard.
        static bool Free(WorldBuild build, TreeList planter, Vector2 p, float house) =>
            !planter.OnRoad(p, 1.8f)
            && build.WaterNear.Distance(p) > 4f
            && build.SignNear.Distance(p) > 3f
            && build.HouseNear.Distance(p) > house
            && build.Ground.SlopeDegrees(p) < 40f;

        /// <summary>The holding behind a house: pepper climbing its murikku trees in rows of three metres, or cardamom clumps two metres apart with a tree or
        /// two for shade.</summary>
        static void KitchenGarden(WorldBuild build, TreeList planter, BuildingFactory.Site site, bool pepper)
        {
            Quaternion turn = Quaternion.Euler(0f, site.Yaw, 0f);
            float each = pepper ? 3.1f : 2.0f;
            float back = -site.Depth * 0.5f - 5f;
            for (float z = 0f; z < GardenLong; z += each)
            {
                for (float x = -GardenHalf; x <= GardenHalf; x += each)
                {
                    Vector3 o = turn * new Vector3(x + (planter.Chance() - 0.5f) * 0.5f, 0f, back - z + (planter.Chance() - 0.5f) * 0.5f);
                    var p = new Vector2(site.P.x + o.x, site.P.y + o.z);
                    bool gap = planter.Chance() < 0.08f;
                    if (gap || !Free(build, planter, p, 5.5f))
                    {
                        continue;
                    }

                    if (pepper)
                    {
                        planter.Add("Tree_Murikku_A", p, 0.55f, 0.75f);
                    }
                    else
                    {
                        planter.Add(planter.Chance() < 0.035f ? "Tree_Karuna_A" : "Shrub_Cardamom_A", p, 0.75f, 1.15f);
                    }
                }
            }
        }

        /// <summary>An estate: cardamom in rows under tall shade trees, or a pepper garden, every tree with its vine.</summary>
        static void PlantField(WorldBuild build, TreeList planter, Field field)
        {
            Vector2 middle = build.Local(new Vector2(field.x, field.z));
            float far = field.halfLong + 2f;
            if (middle.x < -far || middle.y < -far || middle.x > build.Ground.SizeX + far || middle.y > build.Ground.SizeZ + far)
            {
                return;
            }

            bool pepper = field.kind == "pepper";
            float row = pepper ? 3.0f : 2.1f;
            float along = pepper ? 3.0f : 1.8f;
            float a = field.turn * Mathf.Deg2Rad;
            var u = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            var v = new Vector2(-u.y, u.x);
            int n = 0;
            for (float y = -field.halfWide; y <= field.halfWide; y += row)
            {
                for (float x = -field.halfLong; x <= field.halfLong; x += along)
                {
                    Vector2 p = middle + u * (x + (planter.Chance() - 0.5f) * 0.35f) + v * (y + (planter.Chance() - 0.5f) * 0.3f);
                    bool gap = planter.Chance() < 0.04f;
                    if (gap || !field.Has(p + build.Shift) || Mathf.Repeat(x + field.halfLong, 27f) < 2.4f || !Free(build, planter, p, 9f))
                    {
                        continue; // a path every so often, for those who pick
                    }

                    planter.Add(pepper ? "Tree_Murikku_A" : "Shrub_Cardamom_A", p, pepper ? 0.65f : 0.85f, pepper ? 0.9f : 1.25f);
                    if (build.Owns(p))
                    {
                        n++;
                    }
                }
            }

            if (!pepper)
            {
                for (float y = -field.halfWide; y <= field.halfWide; y += 9.5f)
                {
                    for (float x = -field.halfLong; x <= field.halfLong; x += 9.5f)
                    {
                        Vector2 p = middle + u * (x + (planter.Chance() - 0.5f) * 5f) + v * (y + (planter.Chance() - 0.5f) * 5f);
                        float which = planter.Chance();
                        if (!field.Has(p + build.Shift) || !Free(build, planter, p, 10f))
                        {
                            continue;
                        }

                        planter.Add(
                            which < 0.4f ? "Tree_Karuna_A"
                                : which < 0.7f ? "Tree_RedCedar_A"
                                : which < 0.85f ? "Tree_Jackfruit_A"
                                : "Tree_Anjili_A",
                            p,
                            0.95f,
                            1.3f
                        );
                    }
                }
            }

            if (n > 0)
            {
                Debug.Log($"IDUKKI_FIELD {field.name}: {n} plants of {field.kind}");
            }
        }

        /// <summary>Tea: clipped hedges in blocks on open slopes high up, along the slope.</summary>
        static void TeaGardens(WorldBuild build, TreeList planter)
        {
            const float Cell = 4.3f;
            HeightField ground = build.Ground;
            for (float z = build.Core.yMin; z < build.Core.yMax; z += Cell)
            {
                for (float x = build.Core.xMin; x < build.Core.xMax; x += Cell)
                {
                    var p = new Vector2(x + (planter.Chance() - 0.5f) * 0.5f, z + (planter.Chance() - 0.5f) * 0.4f);
                    if (
                        TerrainBuilder.Noise(p.x + build.Shift.x + 700f, p.y + build.Shift.y + 700f, 260f, 63f) < 0.70f
                        || ground.Sample(p) + build.Plan.Region.minHeight < 960f
                        || build.CoverAt(p) is LandCoverClass.Trees or LandCoverClass.BuiltUp
                    )
                    {
                        continue;
                    }

                    if (
                        planter.OnRoad(p, 3f)
                        || build.SignNear.Distance(p) < 5f
                        || build.WaterNear.Distance(p) < 6f
                        || build.HouseNear.Distance(p) < 13f
                        || ground.SlopeDegrees(p) > 34f
                    )
                    {
                        continue;
                    }

                    planter.Add("Shrub_Tea_A", p, 0.96f, 1.04f, 0f);
                }
            }
        }

        /// <summary>
        /// Grass as clumps of leaning cards (Tools/blender/make_grass.py), so that bare ground is not what the player looks at up close, from the side or from
        /// above. Thick on sunlit verges and
        /// open land; tall guinea grass in stands; ferns under the trees, on cut banks and by the water; none on roads, yards, water or very steep ground.
        /// </summary>
        public static void PlantGrass(WorldBuild build)
        {
            const int Cells = 1024;
            const int Seed = 977;
            const float Thinnest = 0.20f; // grass grows in patches; a lone tuft on bare ground looks planted
            TerrainData terrain = build.Terrain;
            DescribeGrass(terrain, Cells);
            HeightField ground = build.Ground;
            var random = new System.Random(Seed);
            var grown = new int[GrassKinds.Length][,];
            for (int k = 0; k < grown.Length; k++)
            {
                grown[k] = new int[Cells, Cells];
            }

            for (int z = 0; z < Cells; z++)
            {
                for (int x = 0; x < Cells; x++)
                {
                    float wx = build.Core.x + (x + 0.5f) * build.Core.width / Cells;
                    float wz = build.Core.y + (z + 0.5f) * build.Core.height / Cells;
                    float nx = wx + build.Shift.x + 700f;
                    float nz = wz + build.Shift.y + 700f;
                    int hx = Mathf.Min(ground.Res - 1, (int)(wx / ground.Cx + 0.5f));
                    int hz = Mathf.Min(ground.Res - 1, (int)(wz / ground.Cz + 0.5f));
                    if (
                        build.Road.Covers(hz, hx, 0.9f)
                        || build.Pad.Covers(hz, hx, 1.2f)
                        || build.Water.Covers(hz, hx, 3.6f)
                        || build.Plan.Region.Lakes.Inside(wx + build.Shift.x, wz + build.Shift.y) > 0
                    )
                    {
                        continue;
                    }

                    float slope = ground.SlopeDegrees(hx, hz);
                    if (slope > 50f)
                    {
                        continue;
                    }

                    float verge = 0f;
                    if (build.Road.Reaches(hz, hx))
                    {
                        float flat = build.Road.Flat[hz, hx];
                        verge = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(flat + 2f, flat + 10f, build.Road.Distance[hz, hx]));
                    }
                    float open = WorldBuild.Openness(build.CoverAt(new Vector2(wx, wz)));
                    float patches = Mathf.SmoothStep(0.48f, 0.68f, TerrainBuilder.Noise(nx, nz, 31f, 5f)) * 0.8f;
                    float thickness =
                        Mathf.Clamp01(Mathf.Max(open * 0.85f, verge * 0.9f) + patches)
                        * Mathf.Lerp(0.55f, 1f, TerrainBuilder.Noise(nx, nz, 3.1f, 88f));
                    float chance = (float)random.NextDouble();
                    float other = (float)random.NextDouble();
                    void Grow(int kind, float clumps)
                    {
                        int whole = (int)clumps;
                        grown[kind][z, x] = Mathf.Min(14, whole + (chance < clumps - whole ? 1 : 0));
                    }

                    // Ferns want shade and damp: under trees, more on banks and near the water.
                    float damp = Mathf.Max(
                            Mathf.InverseLerp(26f, 5f, build.WaterNear.Distance(new Vector2(wx, wz))),
                            Mathf.InverseLerp(20f, 40f, slope) * 0.8f
                        ),
                        fern = (1f - open) * Mathf.SmoothStep(0.50f, 0.72f, TerrainBuilder.Noise(nx, nz, 17f, 61f)) * 0.5f + damp * 0.35f;
                    if (other < fern)
                    {
                        Grow(3, 1.5f);
                    }

                    if (thickness < Thinnest || slope > 46f)
                    {
                        continue; // Tall, thick grass in stands: on open slopes, back from the road on its verges, and along the water.
                    }

                    float bank = Mathf.InverseLerp(20f, 6f, build.WaterNear.Distance(new Vector2(wx, wz)));
                    float tall =
                        Mathf.SmoothStep(0.50f, 0.64f, TerrainBuilder.Noise(nx, nz, 23f, 29f))
                        * Mathf.Max(open, Mathf.Max(verge * 0.75f, bank * 0.9f));
                    if (tall > 0.25f)
                    {
                        Grow(2, Mathf.Max(thickness, bank * 0.8f) * tall * 7f);
                    }

                    if (TerrainBuilder.Noise(nx, nz, 12f, 47f) > 0.52f)
                    {
                        Grow(1, thickness * 8.5f * (1f - 0.7f * tall));
                    }
                    else
                    {
                        Grow(0, thickness * 10f * (1f - 0.7f * tall));
                    }
                }
            }

            for (int k = 0; k < grown.Length; k++)
            {
                terrain.SetDetailLayer(0, 0, k, grown[k]);
            }

            EditorUtility.SetDirty(terrain);
        }

        static readonly (string name, float small, float large, float lies)[] GrassKinds =
        {
            ("Meadow", 0.75f, 1.25f, 0.8f),
            ("Verge", 0.70f, 1.25f, 0.7f),
            ("Guinea", 0.75f, 1.35f, 0.3f),
            ("Fern", 0.65f, 1.25f, 0.6f),
        };

        static void DescribeGrass(TerrainData terrain, int cells)
        {
            terrain.SetDetailResolution(cells, 32);
            terrain.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
            var kinds = new DetailPrototype[GrassKinds.Length];
            for (int k = 0; k < kinds.Length; k++)
            {
                var (name, small, large, lies) = GrassKinds[k];
                kinds[k] = new DetailPrototype
                {
                    usePrototypeMesh = true,
                    prototype = VegetationFactory.Grass(name),
                    renderMode = DetailRenderMode.VertexLit,
                    useInstancing = true,
                    minWidth = small,
                    maxWidth = large,
                    minHeight = small,
                    maxHeight = large,
                    noiseSpread = 0.35f,
                    noiseSeed = 7 + k,
                    alignToGround = lies,
                    positionJitter = 1f,
                    healthyColor = Color.white,
                    dryColor = Color.white,
                };
            }
            terrain.detailPrototypes = kinds;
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
                _build = build;
                _random = new System.Random(Seed + build.TileX * 131 + build.TileZ * 7919);
                var prototypes = new List<TreePrototype>();
                foreach (VegetationFactory.Prototype kind in vegetation)
                {
                    _index[kind.Name] = prototypes.Count;
                    prototypes.Add(new TreePrototype { prefab = kind.Prefab });
                    if (!kind.SolidPrefab)
                    {
                        continue;
                    }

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

            public void Add(string kind, Vector2 p, float smallest, float largest, float? turned = null)
            {
                float scale = Mathf.Lerp(smallest, largest, Chance());
                if (!_build.Owns(p))
                {
                    return;
                }

                Rect core = _build.Core;
                _trees.Add(
                    new TreeInstance
                    {
                        position = new Vector3((p.x - core.x) / core.width, 0, (p.y - core.y) / core.height),
                        prototypeIndex = _index[kind],
                        widthScale = scale * Mathf.Lerp(0.9f, 1.1f, Chance()),
                        heightScale = scale,
                        rotation = turned ?? Chance() * Mathf.PI * 2f,
                        color = Color.white,
                        lightmapColor = Color.white,
                    }
                );
            }

            public int Finish()
            {
                _build.Terrain.SetTreeInstances(_trees.ToArray(), true);
                return _trees.Count;
            }
        }
    }
}
