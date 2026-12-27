using System.Collections.Generic;
using Idukki.Editor.Art;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Builds the playable region scene from WorldData: detailed terrain from real elevation, rivers that only run downhill,
    /// roads joined at their junctions, forest placed from satellite land cover, buildings, sky and lighting, a wide backdrop
    /// of the surrounding hills, and the player vehicle. Deterministic: same data in, same scene out. Output: Assets/_Project/Generated.
    /// This class is only the order of the steps; each step is a class of its own and they share one <see cref="WorldBuild"/>.
    /// Menu: Idukki > World > Import Perinjamkutty.   Batch: -executeMethod Idukki.Editor.World.WorldImporter.ImportPerinjamkutty (needs a graphics device).
    /// </summary>
    public static class WorldImporter
    {
        const float HazeMetres = 3600f;

        [MenuItem("Idukki/World/Import Perinjamkutty")]
        public static void ImportPerinjamkutty()
        {
            try
            {
                Import("perinjamkutty", "highrange", "Perinjamkutty");
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (System.Exception e)
            {
                Debug.LogError("IDUKKI_FAIL " + e);
                if (!Application.isBatchMode) throw;
                EditorApplication.Exit(3);
            }
        }

        public static void Import(string region, string backdropRegion, string sceneName)
        {
            AssetImportRules.EnsureAll();
            WorldData data = WorldData.Load(region);
            WorldData backdrop = WorldData.Load(backdropRegion);

            if (AssetDatabase.IsValidFolder(WorldBuild.Gen)) AssetDatabase.DeleteAsset(WorldBuild.Gen);
            AssetDatabase.CreateFolder("Assets/_Project", "Generated");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            MaterialLibrary.Begin(WorldBuild.Gen);
            Light sun = SkyAndLighting.Apply(WorldBuild.Gen);
            List<VegetationFactory.Prototype> vegetation = VegetationFactory.Build(WorldBuild.Gen, sun);
            BuildingFactory.Begin(WorldBuild.Gen);

            // Arithmetic first: where everything goes and at what height. Nothing is put in the scene yet.
            var build = new WorldBuild(data, sceneName);
            GroundShaper.AddFineRelief(build);
            RoadPlanner.Plan(build);
            GroundShaper.Shape(build);
            WorldFingerprint.Log(build);

            // Then the scene. The order matters: it is the order of the objects in the scene and of the meshes in their asset file.
            Terrain terrain = TerrainBuilder.Create(build);
            RoadAndWaterBuilder.Create(build);
            ScenePopulator.PlaceBuildingsAndNames(build);
            int plants = VegetationPlanter.PlantTrees(build, vegetation);
            VegetationPlanter.PlantGrass(build);
            terrain.Flush();
            BackdropBuilder.Create(build, backdrop);
            Vector3 spawn = ScenePopulator.PlacePlayerAndVehicles(build);
            SkyAndLighting.EnableHaze(HazeMetres);
            TerrainBuilder.RequireAllowedLayerCount();

            build.Meshes.Save();
            AssetDatabase.SaveAssets();
            string scenePath = "Assets/_Project/Scenes/" + sceneName + ".unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
            Debug.Log($"IDUKKI_IMPORT_OK {region}: {data.sizeX:0}x{data.sizeZ:0} m, {build.Strips.Count} road meshes, {build.Junctions.Count} junctions, "
                + $"{build.Sites.Count} buildings, {plants} plants, spawn {spawn}");
        }
    }
}
