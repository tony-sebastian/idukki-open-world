using System.Collections.Generic;
using System.Linq;
using Idukki.Editor.Art;
using Idukki.Planning;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Idukki.Editor.World
{
    public static partial class WorldImporter
    {
        sealed class Importing
        {
            readonly string _region;
            readonly int? _squaresRoundStart;
            System.Diagnostics.Stopwatch _clock;
            string _signature;
            Scene _main;
            List<VegetationFactory.Prototype> _vegetation;
            CharacterFactory.Gait _gait;
            GameObject _human; // the player
            GameObject _villager; // whose body the men of the village have
            WorldPlan _plan;
            WorldRegion _world;
            int _sx;
            int _sz;
            bool[] _exists;
            GameObject[] _far;
            List<EditorBuildSettingsScene> _scenes;
            int _plants;
            int _buildings;
            int _made;
            string[] _also;
            Vector3 _spawn;

            public Importing(string region, int? squaresRoundStart)
            {
                _region = region;
                _squaresRoundStart = squaresRoundStart;
            }

            public void Run()
            {
                MakeShared();
                PlanTheWorld();
                BuildSquares();
                BuildMainScene();
                SayWhatWasMade();
            }

            void MakeShared()
            {
                _clock = System.Diagnostics.Stopwatch.StartNew();
                StepClock.Begin();
                WorldFingerprint.Lines.Clear();
                // taken before anything is touched, as the next build machine will find it
                _signature = _squaresRoundStart == null ? WorldSignature.Compute(out _) : null;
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
                _main = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                MaterialLibrary.Begin(WorldBuild.Gen);
                Light sun = SkyAndLighting.Apply(WorldBuild.Gen);
                _vegetation = VegetationFactory.Build(WorldBuild.Gen);
                FarForestBaker.Begin(WorldBuild.Gen, _vegetation);
                BuildingFactory.Begin(WorldBuild.Gen);
                VehicleFactory.CreateJeep(WorldBuild.Gen);
                VehicleFactory.CreateAuto(WorldBuild.Gen);
                _human = CharacterFactory.CreateHuman(WorldBuild.Gen, Cast.Player, out _gait);
                _villager = Cast.Village == Cast.Player ? _human : CharacterFactory.CreateHuman(WorldBuild.Gen, Cast.Village, out _);
                EditorSceneManager.SaveScene(_main, MainScene);
                Debug.Log("IDUKKI_SHARED ready at " + Took());
            }

            void PlanTheWorld()
            {
                Told.To = Debug.Log;
                OffRoadTrail.Forget();
                _plan = new WorldPlan(WorldRegion.Load(_region), RoadSigns.Lettering());
                _world = _plan.Region;
                Debug.Log(
                    $"IDUKKI_PLAN {_plan.Roads.Count} roads, {_plan.Waters.Count} waters, {_plan.Crossings.Count} crossings, "
                        + $"{_plan.Junctions.Count} junctions at {Took()}"
                );
                Vector2 middle = _plan.Start;
                _sx = Mathf.FloorToInt(middle.x / _world.tile);
                _sz = Mathf.FloorToInt(middle.y / _world.tile);
                _exists = new bool[_world.tilesX * _world.tilesZ];
                _far = new GameObject[_exists.Length];
                _scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(MainScene, true) };
                _plants = 0;
                _buildings = 0;
                _made = 0;
                _also = (System.Environment.GetEnvironmentVariable("IDUKKI_SQUARES") ?? "").Split(' '); // with ImportNear: more squares to build, "4,1 6,5"
            }

            void BuildSquares()
            {
                for (int tz = 0; tz < _world.tilesZ; tz++)
                {
                    for (int tx = 0; tx < _world.tilesX; tx++)
                    {
                        if (
                            _squaresRoundStart is { } n
                            && Mathf.Max(Mathf.Abs(tx - _sx), Mathf.Abs(tz - _sz)) > n
                            && System.Array.IndexOf(_also, $"{tx},{tz}") < 0
                        )
                        {
                            continue;
                        }

                        if (!_world.Has(tx, tz))
                        {
                            continue;
                        }

                        (int p, int b) = BuildTile(_plan, tx, tz, _vegetation, _villager, _gait.Walk);
                        _plants += p;
                        _buildings += b;
                        _made++;
                        _exists[tz * _world.tilesX + tx] = true;
                        _scenes.Add(new EditorBuildSettingsScene(TileScene(tx, tz), true));
                        SceneManager.SetActiveScene(_main);
                        Debug.Log($"IDUKKI_TILE {tx},{tz}: {p} plants, {b} buildings, at {Took()}");
                        if (_made % 4 == 0)
                        {
                            AssetDatabase.SaveAssets();
                            EditorUtility.UnloadUnusedAssetsImmediate();
                            System.GC.Collect();
                        }
                    }
                }
            }

            void BuildMainScene()
            {
                StepClock.Lap("between squares");
                SceneManager.SetActiveScene(_main);
                BackdropBuilder.Create(_plan);
                WorldEdge.Create(_plan);
                Transform hills = new GameObject("Far Squares").transform;
                for (int tz = 0; tz < _world.tilesZ; tz++)
                {
                    for (int tx = 0; tx < _world.tilesX; tx++)
                    {
                        _far[tz * _world.tilesX + tx] = BackdropBuilder.StandIn(_plan, tx, tz, hills);
                        BackdropBuilder.Town(_plan, tx, tz, _far[tz * _world.tilesX + tx]);
                    }
                }

                _spawn = ScenePopulator.FillWorld(_plan, _human, _gait, _exists, _far);
                SkyAndLighting.EnableHaze(HazeMetres);
                TerrainBuilder.RequireAllowedLayerCount();
                AssetDatabase.SaveAssets();
                EditorSceneManager.SaveScene(_main, MainScene);
            }

            void SayWhatWasMade()
            {
                EditorBuildSettings.scenes = _scenes.ToArray();
                System.IO.File.WriteAllLines(WorldFingerprint.File, WorldFingerprint.Lines);
                if (_signature != null)
                {
                    WorldSignature.Write(_signature, _scenes.Select(s => s.path));
                }

                StepClock.Lap("main scene");
                Debug.Log("IDUKKI_CLOCK " + StepClock.Report());
                Debug.Log(
                    $"IDUKKI_IMPORT_OK {_region}: {_made} of {_exists.Length} squares, {_plan.Junctions.Count} junctions, {_buildings} buildings, "
                        + $"{_plants} plants, spawn {_spawn}, {Took()}"
                );
            }

            string Took()
            {
                string t = $"{_clock.Elapsed.TotalSeconds:0} s";
                return t;
            }
        }
    }
}
