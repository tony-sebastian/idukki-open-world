using Idukki.Editor.Art;
using Idukki.Planning;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    /// <summary>Import step: the wider hills around the detailed area, at low detail and without collision, so every view ends in real ridgelines.</summary>
    public static partial class BackdropBuilder
    {
        const float Drop = 1.5f; // lowered slightly so it never fights the detailed terrain
        const float SinkMetres = 30f;
        const float SinkOver = 90f; // the part hidden under the detailed terrain is sunk, easing in from its edge
        const int PaintResolution = 1024;

        /// <summary>The hills round the world, reaching seven kilometres past its edge.</summary>
        public static void Create(WorldPlan plan)
        {
            WorldRegion world = plan.Region;
            (float[,] heights, byte[,] cover) = world.ReadFar();
            int res = world.farRes;
            float sizeX = world.SizeX + 2f * world.around;
            float sizeZ = world.SizeZ + 2f * world.around;
            for (int z = 0; z < res; z++) // sunk where the squares of the world lie over it
            {
                for (int x = 0; x < res; x++)
                {
                    float wx = x * sizeX / (res - 1) - world.around;
                    float wz = z * sizeZ / (res - 1) - world.around;
                    float inside = Mathf.Min(Mathf.Min(wx, world.SizeX - wx), Mathf.Min(wz, world.SizeZ - wz));
                    if (inside <= 0f)
                    {
                        continue;
                    }
                    // Under the lowest ground near it: a gorge narrower than a step of this sheet would otherwise be filled by it.
                    float low = heights[z, x];
                    float cell = sizeX / (res - 1);
                    if (inside > cell * 1.5f)
                    {
                        for (int dz = -3; dz <= 3; dz++)
                        {
                            for (int dx = -3; dx <= 3; dx++)
                            {
                                low = Mathf.Min(low, world.Ground(wx + dx * cell * 0.4f, wz + dz * cell * 0.4f));
                            }
                        }
                    }

                    heights[z, x] = Mathf.Max(0f, low - SinkMetres * Mathf.SmoothStep(0f, 1f, inside / SinkOver));
                }
            }

            Vector3 at = plan.ToScene(new Vector2(-world.around, -world.around), -Drop);
            Sheet(
                "Backdrop Terrain",
                "Terrain_Backdrop",
                heights,
                new Vector3(sizeX, world.maxHeight - world.minHeight, sizeZ),
                PaintResolution,
                (x, z) => cover[Mathf.Clamp((int)(z * res), 0, res - 1), Mathf.Clamp((int)(x * res), 0, res - 1)],
                at,
                7f,
                null
            );
        }

        /// <summary>The plain stand-in for a square of the world while the square itself is not loaded.</summary>
        public static GameObject StandIn(WorldPlan plan, int tx, int tz, Transform parent)
        {
            const int Res = 65;
            WorldRegion world = plan.Region;
            float tile = world.tile;
            float step = tile / (Res - 1);
            float low = float.MaxValue;
            float high = float.MinValue;
            var h = new float[Res, Res];
            for (int z = 0; z < Res; z++)
            {
                for (int x = 0; x < Res; x++)
                {
                    float v = h[z, x] = world.Smooth(tx * tile + x * step, tz * tile + z * step);
                    low = Mathf.Min(low, v);
                    high = Mathf.Max(high, v);
                }
            }

            low -= 1f;
            for (int z = 0; z < Res; z++)
            {
                for (int x = 0; x < Res; x++)
                {
                    h[z, x] -= low;
                }
            }

            return Sheet(
                $"Far {tx} {tz}",
                $"Tiles/Terrain_Far_{tx}_{tz}",
                h,
                new Vector3(tile, high - low + 1f, tile),
                64,
                (x, z) => world.Cover((tx + x) * tile, (tz + z) * tile),
                plan.ToScene(new Vector2(tx * tile, tz * tile), low - Drop),
                5f,
                parent
            );
        }

        /// <summary>The houses of a square as one plain shape, shown with its stand-in: from a hilltop the towns are there, a few thousand triangles for
        /// hundreds of houses. Outline first: every house keeps its size, its floors and its roof.</summary>
        public static void Town(WorldPlan plan, int tx, int tz, GameObject standIn) => new FarTown(plan, tx, tz, standIn).Run();

        static GameObject Sheet(
            string name,
            string asset,
            float[,] heights,
            Vector3 size,
            int paint,
            System.Func<float, float, byte> cover,
            Vector3 at,
            float pixelError,
            Transform parent
        )
        {
            TerrainData data = TerrainBuilder.CreateData(asset, heights, size, paint);
            data.terrainLayers = new[]
            {
                CanopyLayer(),
                TerrainBuilder.Layer("TL_Backdrop_Grass", "GrassGround", 14f, new Color(0.66f, 0.80f, 0.56f)),
                TerrainBuilder.Layer("TL_Backdrop_Rock", "RockFace", 30f, new Color(0.78f, 0.76f, 0.72f)),
            };
            Paint(data, cover);
            GameObject go = Terrain.CreateTerrainGameObject(data);
            go.name = name;
            go.isStatic = true;
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            Object.DestroyImmediate(go.GetComponent<TerrainCollider>());
            var terrain = go.GetComponent<Terrain>();
            terrain.materialTemplate = TerrainBuilder.LayeredMaterial("M_Terrain_Backdrop");
            terrain.drawInstanced = true;
            terrain.heightmapPixelError = pixelError;
            terrain.basemapDistance = 2000;
            terrain.shadowCastingMode = ShadowCastingMode.Off;
            terrain.groupingID = 7;
            return go;
        }

        static TerrainLayer CanopyLayer()
        {
            var made = AssetDatabase.LoadAssetAtPath<TerrainLayer>(WorldBuild.Gen + "/TL_Canopy_Aerial.terrainlayer");
            if (made)
            {
                return made;
            }

            var layer = new TerrainLayer
            {
                diffuseTexture = MaterialLibrary.Load<Texture2D>("Assets/_Project/Art/Environment/T_Canopy_Aerial_Albedo.png"),
                normalMapTexture = MaterialLibrary.Load<Texture2D>("Assets/_Project/Art/Environment/T_Canopy_Aerial_Normal.png"),
                tileSize = new Vector2(85, 85),
                normalScale = 1.4f,
                smoothness = 0.05f,
            };
            AssetDatabase.CreateAsset(layer, WorldBuild.Gen + "/TL_Canopy_Aerial.terrainlayer");
            return layer;
        }

        /// <summary>Rock on the steepest ground, otherwise canopy where satellites see trees and grass where they do not.</summary>
        static void Paint(TerrainData data, System.Func<float, float, byte> cover)
        {
            int n = data.alphamapResolution;
            var weights = new float[n, n, 3];
            for (int z = 0; z < n; z++)
            {
                for (int x = 0; x < n; x++)
                {
                    float steepness = data.GetSteepness(x / (n - 1f), z / (n - 1f));
                    float rock = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(44f, 58f, steepness));
                    float trees = cover((x + 0.5f) / n, (z + 0.5f) / n) == LandCoverClass.Trees ? 1f : 0.1f;
                    weights[z, x, 0] = (1 - rock) * trees;
                    weights[z, x, 1] = (1 - rock) * (1 - trees);
                    weights[z, x, 2] = rock;
                }
            }

            data.SetAlphamaps(0, 0, weights);
            EditorUtility.SetDirty(data);
        }
    }
}
