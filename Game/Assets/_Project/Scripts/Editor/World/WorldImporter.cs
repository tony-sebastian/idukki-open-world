using System.Collections.Generic;
using Idukki.Planning;
using OpenWorld.World;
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
    public static partial class WorldImporter
    {
        const float HazeMetres = 3600f;

        /// <summary>The folder under WorldData the game is built from.</summary>
        public const string Region = "kunnimanikkavu";
        public const string MainScene = "Assets/_Project/Scenes/Idukki.unity";

        [MenuItem("OpenWorld/World/Import the Whole World")]
        public static void ImportWorld() => Run(null);

        [MenuItem("OpenWorld/World/Import round the Start Only")]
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

        static void Import(string region, int? squaresRoundStart) => new Importing(region, squaresRoundStart).Run();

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
            WorldBuild build = WorldBuild.Of(plan, tx, tz);
            StepClock.Lap("window");
            GroundShaper.Shape(build);
            Waterfall.Shape(build);
            HillPlaces.Shape(build);
            StepClock.Lap("ground: Waterfall and hill places");
            Track trail = Track.Lay(build);
            WorldFingerprint.Log(build);
            StepClock.Lap("trail");

            // Then the scene, in the metres of the window; at the end all of it is put where it belongs in the world.
            Terrain terrain = TerrainBuilder.Create(build);
            StepClock.Lap("terrain");
            BuildRoadsAndStones(build, trail);
            ScenePopulator.FillTile(build, human, walkClipSpeed);
            StepClock.Lap("houses, people, vehicles");
            int plants = VegetationPlanter.PlantTrees(build, vegetation);
            StepClock.Lap("trees");
            VegetationPlanter.PlantGrass(build);
            terrain.Flush();
            StepClock.Lap("grass");
            FarForestBaker.Plant(WorldBuild.Gen, build.SceneName, terrain);
            StepClock.Lap("far forest");
            Texture2D map = MapBaker.Bake(build, WorldBuild.BedHalf);
            StepClock.Lap("map picture");
            GameObject[] all = scene.GetRootGameObjects();
            PutTogether(plan, tx, tz, build, map, all);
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

        static void PutTogether(WorldPlan plan, int tx, int tz, WorldBuild build, Texture2D map, GameObject[] all)
        {
            var root = new GameObject("Square " + tx + " " + tz);
            foreach (GameObject go in all)
            {
                go.transform.SetParent(root.transform, true);
            }

            Vector3 offset = plan.ToScene(build.Shift);
            root.transform.position = offset;
            foreach (var person in root.GetComponentsInChildren<OpenWorld.People.Person>(true))
            {
                person.MoveBeat(offset);
            }

            root.AddComponent<WorldTile>()
                .Configure(tx, tz, new Vector2(offset.x + build.Core.x, offset.z + build.Core.y), build.Core.width, map);
            build.Meshes.Save();
            Art.MeshPacker.Release(root);
            StepClock.Lap("placing");
        }

        static void BuildRoadsAndStones(WorldBuild build, Track trail)
        {
            RoadAndWaterBuilder.Create(build);
            StepClock.Lap("roads and water");
            if (trail != null)
            {
                new OffRoadTrail(trail).Create(build);
            }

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
        }
    }
}
