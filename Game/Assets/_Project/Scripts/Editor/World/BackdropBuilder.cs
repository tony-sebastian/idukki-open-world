using Idukki.Editor.Art;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    /// <summary>Import step: the wider hills around the detailed area, at low detail and without collision, so every view ends in real ridgelines.</summary>
    public static class BackdropBuilder
    {
        const float Drop = 1.5f;                            // lowered slightly so it never fights the detailed terrain
        const float SinkMetres = 30f, SinkOver = 45f;       // the part hidden under the detailed terrain is sunk, easing in from its edge
        const int PaintResolution = 1024;

        public static void Create(WorldBuild build, WorldData far)
        {
            WorldData near = build.Data;
            float metresPerDegreeEast = near.sizeX / (float)(near.bbox.east - near.bbox.west);
            float metresPerDegreeNorth = near.sizeZ / (float)(near.bbox.north - near.bbox.south);
            float originX = (float)(far.bbox.west - near.bbox.west) * metresPerDegreeEast;
            float originZ = (float)(far.bbox.south - near.bbox.south) * metresPerDegreeNorth;

            float[,] heights = far.ReadHeights();
            SinkUnder(heights, near, far, originX, originZ);
            var size = new Vector3(far.sizeX, far.maxHeight - far.minHeight, far.sizeZ);
            TerrainData data = TerrainBuilder.CreateData("Terrain_" + build.SceneName + "_Backdrop", heights, size, PaintResolution);
            data.terrainLayers = new[]
            {
                CanopyLayer(),
                TerrainBuilder.Layer("TL_Backdrop_Grass", "GrassGround", 14f, new Color(0.66f, 0.80f, 0.56f)),
                TerrainBuilder.Layer("TL_Backdrop_Rock", "RockFace", 30f, new Color(0.78f, 0.76f, 0.72f)),
            };
            Paint(data, far.ReadLandCover());

            GameObject go = Terrain.CreateTerrainGameObject(data);
            go.name = "Backdrop Terrain";
            go.isStatic = true;
            go.transform.position = new Vector3(originX, far.minHeight - near.minHeight - Drop, originZ);
            Object.DestroyImmediate(go.GetComponent<TerrainCollider>());
            var terrain = go.GetComponent<Terrain>();
            terrain.materialTemplate = TerrainBuilder.LayeredMaterial("M_Terrain_" + build.SceneName + "_Backdrop");
            terrain.drawInstanced = true;
            terrain.heightmapPixelError = 7;
            terrain.basemapDistance = 2000;
            terrain.shadowCastingMode = ShadowCastingMode.Off;
        }

        static void SinkUnder(float[,] heights, WorldData near, WorldData far, float originX, float originZ)
        {
            int res = far.res;
            for (int z = 0; z < res; z++)
                for (int x = 0; x < res; x++)
                {
                    float wx = originX + x * far.sizeX / (res - 1), wz = originZ + z * far.sizeZ / (res - 1);
                    float inside = Mathf.Min(Mathf.Min(wx, near.sizeX - wx), Mathf.Min(wz, near.sizeZ - wz));
                    if (inside > 0) heights[z, x] = Mathf.Max(0f, heights[z, x] - SinkMetres * Mathf.SmoothStep(0f, 1f, inside / SinkOver));
                }
        }

        static TerrainLayer CanopyLayer()
        {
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
        static void Paint(TerrainData data, byte[,] landCover)
        {
            int n = data.alphamapResolution;
            var weights = new float[n, n, 3];
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                {
                    float steepness = data.GetSteepness(x / (n - 1f), z / (n - 1f));
                    float rock = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(44f, 58f, steepness));
                    float trees = WorldBuild.CoverAt(landCover, x, z, n) == LandCoverClass.Trees ? 1f : 0.1f;
                    weights[z, x, 0] = (1 - rock) * trees;
                    weights[z, x, 1] = (1 - rock) * (1 - trees);
                    weights[z, x, 2] = rock;
                }
            data.SetAlphamaps(0, 0, weights);
            EditorUtility.SetDirty(data);
        }
    }
}
