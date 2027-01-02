using System.Collections.Generic;
using System.Linq;
using Idukki.Planning;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>Import step: puts trees, undergrowth and grass on the terrain, where <see cref="Planting"/> says.</summary>
    public static class VegetationPlanter
    {
        const int GrassCells = 1024;

        /// <summary>Returns how many.</summary>
        public static int PlantTrees(WorldBuild build, List<VegetationFactory.Prototype> vegetation)
        {
            var index = new Dictionary<string, int>();
            var prototypes = new List<TreePrototype>();
            foreach (VegetationFactory.Prototype kind in vegetation)
            {
                index[kind.Name] = prototypes.Count;
                prototypes.Add(new TreePrototype { prefab = kind.Prefab });
                if (!kind.SolidPrefab)
                {
                    continue;
                }

                index[kind.Name + "_Solid"] = prototypes.Count;
                prototypes.Add(new TreePrototype { prefab = kind.SolidPrefab });
            }

            build.Terrain.treePrototypes = prototypes.ToArray();
            Rect core = build.Core;
            TreeInstance[] trees = Planting
                .Trees(build)
                .Select(p => new TreeInstance
                {
                    position = new Vector3((p.At.x - core.x) / core.width, 0, (p.At.y - core.y) / core.height),
                    prototypeIndex = index[p.Kind],
                    widthScale = p.Wide,
                    heightScale = p.Tall,
                    rotation = p.Turned,
                    color = Color.white,
                    lightmapColor = Color.white,
                })
                .ToArray();
            build.Terrain.SetTreeInstances(trees, true);
            return trees.Length;
        }

        public static void PlantGrass(WorldBuild build)
        {
            TerrainData terrain = build.Terrain;
            DescribeGrass(terrain, GrassCells);
            int[][,] grown = Planting.Grass(build, GrassCells);
            for (int k = 0; k < grown.Length; k++)
            {
                terrain.SetDetailLayer(0, 0, k, grown[k]);
            }

            EditorUtility.SetDirty(terrain);
        }

        static void DescribeGrass(TerrainData terrain, int cells)
        {
            terrain.SetDetailResolution(cells, 32);
            terrain.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
            var kinds = new DetailPrototype[Planting.Grasses.Length];
            for (int k = 0; k < kinds.Length; k++)
            {
                var (name, small, large, lies) = Planting.Grasses[k];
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
