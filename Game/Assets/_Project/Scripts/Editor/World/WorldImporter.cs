using System.Collections.Generic;
using System.Linq;
using Idukki.Editor.Art;
using Idukki.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Builds the world from WorldData/kunnimanikkavu: the roads and rivers of all of it planned together, then one scene for every two-kilometre square, and
    /// the main scene with the player, the far hills and everything that is always there. Deterministic: same data in, same scenes out.
    /// Output: Assets/_Project/Generated and Scenes/Idukki.unity. This class is only the order of the steps; each step is a class of its own.
    /// Menu: Idukki > World.   Batch: -executeMethod Idukki.Editor.World.WorldImporter.ImportWorld (needs a graphics device); ImportNear builds only the
    /// squares round the start, which is enough to work on almost anything.
    /// </summary>
    public static class WorldImporter
    {
        const float HazeMetres = 3600f;

        /// <summary>The folder under WorldData the game is built from.</summary>
        public const string Region = "kunnimanikkavu";
        public const string MainScene = "Assets/_Project/Scenes/Idukki.unity";

        [MenuItem("Idukki/World/Import the Whole World")]
        public static void ImportWorld() => Run(null);

        [MenuItem("Idukki/World/Import round the Start Only")]
        public static void ImportNear() => Run(1);

        static void Run(int? squaresRoundStart)
        {
            try
            {
                Import(Region, squaresRoundStart);
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(0);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError("IDUKKI_FAIL " + e);
                if (!Application.isBatchMode)
                {
                    throw;
                }

                EditorApplication.Exit(3);
            }
        }

        /// <summary>
        /// For the build machine: uses the world that lies there if nothing it depends on has changed (<see cref="WorldSignature"/>), and builds it anew
        /// otherwise, or whenever
        /// IDUKKI_REBUILD is set. Either way the build list names every square.
        /// </summary>
        public static void ImportIfChanged()
        {
            try
            {
                string now = null;
                string why = "asked for";
                string parts = "";
                bool good = false;
                try
                {
                    now = WorldSignature.Compute(out parts);
                    good = WorldSignature.StillGood(now, out why);
                }
                catch (System.Exception e)
                {
                    why = "the check itself failed: " + e;
                }
                bool asked = !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("IDUKKI_REBUILD"));
                Debug.Log($"IDUKKI_WORLD_CHECK {parts}: {(good && !asked ? "used again, " : "built anew, ")}{(asked ? "asked for" : why)}");
                if (!good || asked)
                {
                    Import(Region, null);
                }
                else
                {
                    EditorBuildSettings.scenes = System.Array.ConvertAll(WorldSignature.Scenes(), s => new EditorBuildSettingsScene(
                        s,
                        true
                    ));
                    AssetDatabase.SaveAssets();
                    Debug.Log($"IDUKKI_WORLD_REUSED {EditorBuildSettings.scenes.Length} scenes");
                }
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(0);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError("IDUKKI_FAIL " + e);
                if (!Application.isBatchMode)
                {
                    throw;
                }

                EditorApplication.Exit(3);
            }
        }

        /// <summary>The whole world, for another step to follow in the same run.</summary>
        public static void ImportAll() => Import(Region, null);

        static void Import(string region, int? squaresRoundStart)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            StepClock.Begin();
            WorldFingerprint.Lines.Clear();
            string Took()
            {
                string t = $"{clock.Elapsed.TotalSeconds:0} s";
                return t;
            }
            // taken before anything is touched, as the next build machine will find it
            string signature = squaresRoundStart == null ? WorldSignature.Compute(out _) : null;
            AssetImportRules.EnsureAll();
            if (AssetDatabase.IsValidFolder(WorldBuild.Gen))
            {
                AssetDatabase.DeleteAsset(WorldBuild.Gen);
            }

            AssetDatabase.CreateFolder("Assets/_Project", "Generated");
            foreach (string folder in new[] { "Tiles", "Vehicles", "Map" })
            {
                AssetDatabase.CreateFolder(WorldBuild.Gen, folder);
            }

            // What all squares share: sky and sun, plants, vehicles, people.
            Scene main = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            MaterialLibrary.Begin(WorldBuild.Gen);
            Light sun = SkyAndLighting.Apply(WorldBuild.Gen);
            List<VegetationFactory.Prototype> vegetation = VegetationFactory.Build(WorldBuild.Gen);
            BuildingFactory.Begin(WorldBuild.Gen);
            VehicleFactory.CreateJeep(WorldBuild.Gen);
            VehicleFactory.CreateAuto(WorldBuild.Gen);
            GameObject human = CharacterFactory.CreateHuman(WorldBuild.Gen, out CharacterFactory.Gait gait);
            EditorSceneManager.SaveScene(main, MainScene);
            Debug.Log("IDUKKI_SHARED ready at " + Took());

            OffRoadTrail.Forget();
            var plan = new WorldPlan(WorldRegion.Load(region));
            WorldRegion world = plan.Region;
            Debug.Log(
                $"IDUKKI_PLAN {plan.Roads.Count} roads, {plan.Waters.Count} waters, {plan.Crossings.Count} crossings, "
                    + $"{plan.Junctions.Count} junctions at {Took()}"
            );
            Vector2 middle = plan.Start;
            int sx = Mathf.FloorToInt(middle.x / world.tile);
            int sz = Mathf.FloorToInt(middle.y / world.tile);
            var exists = new bool[world.tilesX * world.tilesZ];
            var far = new GameObject[exists.Length];
            var scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(MainScene, true) };
            int plants = 0;
            int buildings = 0;
            int made = 0;
            string[] also = (System.Environment.GetEnvironmentVariable("IDUKKI_SQUARES") ?? "").Split(' '); // with ImportNear: more squares to build, "4,1 6,5"
            for (int tz = 0; tz < world.tilesZ; tz++)
            {
                for (int tx = 0; tx < world.tilesX; tx++)
                {
                    if (
                        squaresRoundStart is { } n
                        && Mathf.Max(Mathf.Abs(tx - sx), Mathf.Abs(tz - sz)) > n
                        && System.Array.IndexOf(also, $"{tx},{tz}") < 0
                    )
                    {
                        continue;
                    }

                    if (!world.Has(tx, tz))
                    {
                        continue;
                    }

                    (int p, int b) = BuildTile(plan, tx, tz, vegetation, human, gait.Walk);
                    plants += p;
                    buildings += b;
                    made++;
                    exists[tz * world.tilesX + tx] = true;
                    scenes.Add(new EditorBuildSettingsScene(TileScene(tx, tz), true));
                    SceneManager.SetActiveScene(main);
                    Debug.Log($"IDUKKI_TILE {tx},{tz}: {p} plants, {b} buildings, at {Took()}");
                    if (made % 4 == 0)
                    {
                        AssetDatabase.SaveAssets();
                        EditorUtility.UnloadUnusedAssetsImmediate();
                        System.GC.Collect();
                    }
                }
            }

            StepClock.Lap("between squares");
            SceneManager.SetActiveScene(main);
            BackdropBuilder.Create(plan);
            WorldEdge.Create(plan);
            Transform hills = new GameObject("Far Squares").transform;
            for (int tz = 0; tz < world.tilesZ; tz++)
            {
                for (int tx = 0; tx < world.tilesX; tx++)
                {
                    far[tz * world.tilesX + tx] = BackdropBuilder.StandIn(plan, tx, tz, hills);
                    BackdropBuilder.Town(plan, tx, tz, far[tz * world.tilesX + tx]);
                }
            }

            Vector3 spawn = ScenePopulator.FillWorld(plan, human, gait, exists, far);
            SkyAndLighting.EnableHaze(HazeMetres);
            TerrainBuilder.RequireAllowedLayerCount();
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(main, MainScene);
            EditorBuildSettings.scenes = scenes.ToArray();
            System.IO.File.WriteAllLines(WorldFingerprint.File, WorldFingerprint.Lines);
            if (signature != null)
            {
                WorldSignature.Write(signature, scenes.Select(s => s.path));
            }

            StepClock.Lap("main scene");
            Debug.Log("IDUKKI_CLOCK " + StepClock.Report());
            Debug.Log(
                $"IDUKKI_IMPORT_OK {region}: {made} of {exists.Length} squares, {plan.Junctions.Count} junctions, {buildings} buildings, "
                    + $"{plants} plants, spawn {spawn}, {Took()}"
            );
        }

        public static string TileScene(int tx, int tz) => $"{WorldBuild.Gen}/Tiles/{WorldStreamer.SceneOf(tx, tz)}.unity";

        static (int plants, int buildings) BuildTile(
            WorldPlan plan,
            int tx,
            int tz,
            List<VegetationFactory.Prototype> vegetation,
            GameObject human,
            float walkClipSpeed
        )
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            // Arithmetic first: where everything goes and at what height. Nothing is put in the scene yet.
            StepClock.Lap("between squares");
            WorldBuild build = plan.Window(tx, tz);
            StepClock.Lap("window");
            GroundShaper.Shape(build);
            OffRoadTrail trail = OffRoadTrail.Lay(build);
            WorldFingerprint.Log(build);
            StepClock.Lap("trail");

            // Then the scene, in the metres of the window; at the end all of it is put where it belongs in the world.
            Terrain terrain = TerrainBuilder.Create(build);
            StepClock.Lap("terrain");
            RoadAndWaterBuilder.Create(build);
            StepClock.Lap("roads and water");
            trail?.Create(build);
            Waterfall.Create(build);
            HillPlaces.Create(build);
            {
                List<Boulders.Boulder> stones = Boulders.InTheWater(build);
                Boulders.InTheGorge(build, stones);
                Boulders.Create(build, stones, "River Boulders");
            }
            StepClock.Lap("boulders");
            RoadSigns.Create(build);
            StepClock.Lap("signs");
            Roadside.Create(build);
            StepClock.Lap("roadside");
            ScenePopulator.FillTile(build, human, walkClipSpeed);
            StepClock.Lap("houses, people, vehicles");
            int plants = VegetationPlanter.PlantTrees(build, vegetation);
            StepClock.Lap("trees");
            VegetationPlanter.PlantGrass(build);
            terrain.Flush();
            StepClock.Lap("grass");
            Texture2D map = MapBaker.Bake(build, WorldBuild.BedHalf);
            StepClock.Lap("map picture");
            GameObject[] all = scene.GetRootGameObjects();
            var root = new GameObject("Square " + tx + " " + tz);
            foreach (GameObject go in all)
            {
                go.transform.SetParent(root.transform, true);
            }

            Vector3 offset = plan.ToScene(build.Shift);
            root.transform.position = offset;
            foreach (var person in root.GetComponentsInChildren<Idukki.People.Person>(true))
            {
                person.MoveBeat(offset);
            }

            root.AddComponent<WorldTile>()
                .Configure(tx, tz, new Vector2(offset.x + build.Core.x, offset.z + build.Core.y), build.Core.width, map);
            build.Meshes.Save();
            Art.MeshPacker.Release(root);
            StepClock.Lap("placing");
            EditorSceneManager.SaveScene(scene, TileScene(tx, tz));
            int buildings = build.Sites.Count;
            plan.Houses[(tx, tz)] = build
                .Sites.FindAll(s => s.Landmark == null)
                .ConvertAll(s =>
                {
                    s.P += build.Shift;
                    return s;
                });
            EditorSceneManager.CloseScene(scene, true);
            StepClock.Lap("saving the scene");
            return (plants, buildings);
        }
    }
}
