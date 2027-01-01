using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>Import step: trees, undergrowth and grass on the terrain, placed from satellite land cover and kept off roads, water and yards.</summary>
    public static partial class VegetationPlanter
    {
        /// <summary>Forest: closed canopy on tree-cover cells, coconut palms near homes, cardamom undergrowth along the roads. Returns how many.</summary>
        public static int PlantTrees(WorldBuild build, List<VegetationFactory.Prototype> vegetation) =>
            new TreePlanting(build, vegetation).Run();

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

            ShadeTheRows(build, planter, field, middle, pepper, u, v);

            if (n > 0)
            {
                Debug.Log($"IDUKKI_FIELD {field.name}: {n} plants of {field.kind}");
            }
        }

        static void ShadeTheRows(WorldBuild build, TreeList planter, Field field, Vector2 middle, bool pepper, Vector2 u, Vector2 v)
        {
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
        public static void PlantGrass(WorldBuild build) => new GrassPlanting(build).Run();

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
                    useDensityScaling = true, // or the levels' share of grass says nothing to it (P-0098)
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
    }
}
