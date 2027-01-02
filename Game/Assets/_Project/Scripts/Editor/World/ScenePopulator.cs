using System.Collections.Generic;
using System.Linq;
using Idukki.Audio;
using Idukki.DevTools;
using Idukki.Editor.Art;
using Idukki.Editor.Audio;
using Idukki.Editor.UI;
using Idukki.Nature;
using Idukki.Planning;
using Idukki.Player;
using Idukki.UI;
using Idukki.World;
using OpenWorld.Audio;
using OpenWorld.Cameras;
using OpenWorld.Core;
using OpenWorld.Player;
using OpenWorld.Vehicles;
using OpenWorld.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Idukki.Editor.World
{
    /// <summary>Import step: buildings and place names, then the player at the wheel, the cameras, vehicles, people, screens and sound.</summary>
    public static partial class ScenePopulator
    {
        const string Gen = WorldBuild.Gen;
        public const string RoadStart = "Road Start";

        /// <summary>What stands in one square of the world: its buildings, auto stands and people.</summary>
        public static void FillTile(WorldBuild build, GameObject human, float walkClipSpeed)
        {
            ShopTrades.Assign(build);
            Transform buildings = new GameObject("Buildings").transform;
            BuildingFactory.NextTile(build.SceneName);
            foreach (Site site in build.Sites)
            {
                if (site.Home.HasValue)
                {
                    build.Plan.Homes.Add((site, build.Plan.ToScene(build.Shift)));
                }
                else
                {
                    BuildingFactory.Create(site, buildings);
                }
            }

            // Where the game begins: a level, straight stretch of the main road by the first village.
            Vector2 hamlet = build.Local(build.Plan.Start);
            Vector3? start = null;
            Vector3 direction = Vector3.forward;
            if (build.Owns(hamlet))
            {
                (Vector3 at, Vector3 way) = FindStart(build, hamlet);
                start = at;
                direction = way;
                build.Plan.RoadStart = (at + build.Plan.ToScene(build.Shift), way);
            }
            AutoStands.Create(build, start, direction);
            PeopleFactory.Populate(Gen, human, walkClipSpeed, build.Sites);
            ElectricLines.Create(build);
            FestivalGround.Create(build, walkClipSpeed);
            HiddenPlantation.Build(build);
        }

        /// <summary>The scene that is always there: the player, his houses and jeep, the screens, traffic and sound. Returns where the player starts.</summary>
        public static Vector3 FillWorld(WorldPlan plan, GameObject human, CharacterFactory.Gait gait, bool[] exists, GameObject[] farAway)
        {
            WorldRegion world = plan.Region;
            new GameObject("World Streamer")
                .AddComponent<WorldStreamer>()
                .Configure(-plan.Origin, world.tile, world.tilesX, world.tilesZ, exists, farAway);
            SetHomesAndPlaces(plan, world);

            if (plan.RoadStart is not { } road)
            {
                throw new System.InvalidOperationException("No start: the square of the first village was not built.");
            }
            // The stretch of road by the hamlet that the standard pictures and the driving tests use; his jeep stands in the yard of his house.
            Vector3 start = road.at;
            new GameObject(RoadStart).transform.SetPositionAndRotation(
                start + Vector3.up * 0.75f,
                Quaternion.LookRotation(road.direction, Vector3.up)
            );
            var jeep = (GameObject)
                PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Gen + "/Vehicles/PF_Vehicle_Jeep_A.prefab"));
            House home = Object.FindObjectsByType<House>().FirstOrDefault(h => h.Price == 0);
            if (!home)
            {
                throw new System.InvalidOperationException("The player has no house.");
            }

            jeep.transform.SetPositionAndRotation(home.Parking.position, home.Parking.rotation);
            var motorcycle = (GameObject)PrefabUtility.InstantiatePrefab(MotorcycleFactory.Create(Gen));
            motorcycle.transform.SetPositionAndRotation(
                home.transform.TransformPoint(new Vector3(0.5f, 0.5f, 7.3f)), // in his yard, between the door and the jeep (the owner, 2027-01-01)
                home.transform.rotation * Quaternion.Euler(0f, 24f, 0f)
            );

            GameObject camera = CreateCamera(jeep.transform);
            var follow = camera.GetComponent<FollowCamera>();
            Texture2D map = MapBaker.BakeWorld(plan, WorldBuild.BedHalf);

            PlayerSession session = CreatePlayer(jeep.GetComponent<VehicleController>(), camera, follow);
            CreatePlayerBody(human, gait, jeep, session, camera);
            TrafficFactory.Create(plan, Gen);
            session.gameObject.AddComponent<Talk>();
            session.gameObject.AddComponent<HomeLife>();
            session.gameObject.AddComponent<FareWork>();
            session.gameObject.AddComponent<GoodsWork>().Configure(Bazaar.Sacks(WorldBuild.Gen));
            CreateScreens(plan, session, map);
            CreateSoundAndBirds();
            new LakeSurfaces(world.Lakes, plan, Gen).Run();
            DamBuilder.Create(plan, WorldBuild.Gen);
            return home.Outside.position;
        }

        static void SetHomesAndPlaces(WorldPlan plan, WorldRegion world)
        {
            Transform homes = new GameObject("Homes").transform;
            BuildingFactory.NextTile("World");
            foreach ((Site site, Vector3 offset) in plan.Homes)
            {
                HomeFactory.Create(site, homes).transform.position += offset;
            }

            Transform places = new GameObject("Places").transform;
            foreach (Place place in world.places)
            {
                if (!WorldRegion.IsPlaceName(place) || place.x < 0f || place.z < 0f || place.x > world.SizeX || place.z > world.SizeZ)
                {
                    continue;
                }

                var go = new GameObject(place.name);
                go.transform.SetParent(places, false);
                go.transform.position = plan.ToScene(new Vector2(place.x, place.z), world.Smooth(place.x, place.z));
                var marker = go.AddComponent<WorldPlace>();
                marker.DisplayName = place.name;
                marker.Kind = place.kind;
            }
        }

        /// <summary>Start on the widest road, a short walk from the hamlet centre, facing it.</summary>
        static (Vector3 position, Vector3 direction) FindStart(WorldBuild build, Vector2 hamlet)
        {
            List<Run> roads = build.Roads;
            const float WalkFromHamlet = 170f;
            float best = float.MaxValue;
            Vector3 position = new Vector3(hamlet.x, 0, hamlet.y);
            Vector3 direction = Vector3.forward;
            foreach (Run road in roads)
            {
                for (int i = 3; i < road.Count - 3; i++)
                {
                    if (!build.Owns(road.P[i]) || road.Way.bridge)
                    {
                        continue;
                    }

                    float distance = Vector2.Distance(road.P[i], hamlet);
                    float score =
                        Mathf.Abs(distance - WalkFromHamlet)
                        - road.Way.width * 60f
                        // on the level, if there is any
                        + Mathf.Abs(road.H[i + 3] - road.H[i - 3]) / Mathf.Max(1f, Vector2.Distance(road.P[i + 3], road.P[i - 3])) * 900f;
                    if (score >= best + 60f)
                    {
                        continue;
                    }

                    score += Wander(road, i, hamlet) * 25f;
                    if (score >= best)
                    {
                        continue;
                    }

                    best = score;
                    position = new Vector3(road.P[i].x, road.H[i], road.P[i].y);
                    Vector2 along = (road.P[i + 2] - road.P[i - 2]).normalized;
                    if (Vector2.Dot(along, hamlet - road.P[i]) < 0)
                    {
                        along = -along;
                    }

                    direction = new Vector3(along.x, 0, along.y);
                }
            }

            return (position, direction);
        }

        /// <summary>How far, in metres, the road strays sideways from a straight line in the 80 m ahead: the tests drive it with the wheel straight.</summary>
        static float Wander(Run road, int from, Vector2 towards)
        {
            Vector2 along = (road.P[from + 2] - road.P[from - 2]).normalized;
            int step = Vector2.Dot(along, towards - road.P[from]) < 0 ? -1 : 1;
            along *= step;
            float most = 0f;
            float gone = 0f;
            for (int i = from; gone < 80f; i += step)
            {
                if (i + step < 1 || i + step >= road.Count - 1)
                {
                    return 12f;
                }

                gone += Vector2.Distance(road.P[i], road.P[i + step]);
                Vector2 off = road.P[i + step] - road.P[from];
                most = Mathf.Max(most, Mathf.Abs(along.x * off.y - along.y * off.x));
            }
            return Mathf.Min(12f, most);
        }

        static GameObject CreateCamera(Transform jeep)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = go.AddComponent<Camera>();
            camera.farClipPlane = 14000f;
            camera.nearClipPlane = 0.3f;
            camera.fieldOfView = 58f;
            var settings = go.AddComponent<UniversalAdditionalCameraData>();
            settings.renderPostProcessing = true;
            settings.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            settings.antialiasingQuality = AntialiasingQuality.High;
            go.AddComponent<AudioListener>();
            go.transform.position = jeep.position - jeep.forward * 7.5f + Vector3.up * 2.8f;
            go.transform.LookAt(jeep.position + Vector3.up);
            var follow = go.AddComponent<FollowCamera>();
            follow.SetTarget(jeep);
            WaterScene.SetUp(go);
            go.AddComponent<GodMode>().Configure(follow, jeep.GetComponent<VehicleController>());
            return go;
        }

        /// <summary>The player: a person who starts at the wheel and can get out and walk.</summary>
        static PlayerSession CreatePlayer(VehicleController jeep, GameObject camera, FollowCamera follow)
        {
            var player = new GameObject("Player");
            var body = player.AddComponent<CharacterController>();
            body.height = 1.75f;
            body.radius = 0.26f;
            body.center = new Vector3(0f, 0.875f, 0f);
            body.stepOffset = 0.32f;
            body.slopeLimit = 46f;
            body.skinWidth = 0.03f;
            body.enabled = false;
            var walker = player.AddComponent<PlayerWalker>();
            player.AddComponent<PlayerHealth>();
            var onFoot = camera.AddComponent<OnFootCamera>();
            onFoot.Configure(walker.transform);
            onFoot.enabled = false;
            player.AddComponent<AudioSource>().outputAudioMixerGroup = AudioAssets.Group("SFX");
            player.AddComponent<FootstepAudio>().Configure(walker);
            var session = player.AddComponent<PlayerSession>();
            session.Configure(jeep, follow, onFoot);
            player.AddComponent<Idukki.Combat.Fists>();
            return session;
        }

        static void CreateScreens(WorldPlan plan, PlayerSession session, Texture2D map)
        {
            var mapSize = new Vector2(plan.Region.SizeX, plan.Region.SizeZ);
            UiAssets
                .AddScreen<Hud>("HUD", "Assets/_Project/UI/Hud/Hud.uxml", 0)
                .Configure(session, session.GetComponent<PlayerHealth>(), map, mapSize, plan.Region.minHeight);
            UiAssets.AddScreen<WorldMap>("Map", "Assets/_Project/UI/Map/WorldMap.uxml", 5).Configure(map, mapSize);
            new GameObject("Map Names").AddComponent<MapNames>().Configure(MapBaker.Names(plan));
            UiAssets.AddScreen<DressShop>("Dress Shop", "Assets/_Project/UI/Shop/DressShop.uxml", 6);
            UiAssets
                .AddScreen<PauseMenu>("Menu", "Assets/_Project/UI/Menu/PauseMenu.uxml", 10)
                .Configure(MaterialLibrary.Load<TextAsset>("Assets/_Project/UI/Menu/Credits.txt"));
            UiAssets.AddScreen<StartCurtain>("Start", "Assets/_Project/UI/Start/Start.uxml", 100); // over everything else
        }

        static void CreateSoundAndBirds()
        {
            new GameObject("Game Audio").AddComponent<GameAudio>().Configure(AudioAssets.Mixer(), AudioAssets.Group("UI"));
            new GameObject("Effect Sounds").AddComponent<EffectSounds>().Configure(AudioAssets.Effects(), AudioAssets.Group("SFX"));
            AudioClip Water(string kind) => MaterialLibrary.Load<AudioClip>($"Assets/_Project/Audio/Nature/AMB_Water_{kind}.ogg");
            new GameObject("Water Sound")
                .AddComponent<WaterSound>()
                .Configure(AudioAssets.Group("Ambience"), Water("Brook"), Water("River"), Water("Falls"));
            new GameObject("Nature Sound").AddComponent<NatureSound>().Configure(AudioAssets.Group("Ambience"), NatureAssets.Bank());
            AudioClip Rain(string kind) => MaterialLibrary.Load<AudioClip>($"Assets/_Project/Audio/Nature/AMB_Rain_{kind}.ogg");
            new GameObject("Weather")
                .AddComponent<Weather>()
                .Configure(
                    MaterialLibrary.Save(new Material(Shader.Find("OpenWorld/Rain")) { name = "M_FX_Rain" }, "M_FX_Rain"),
                    AudioAssets.Group("Ambience"),
                    Rain("Light"),
                    Rain("Heavy"),
                    Rain("Roof")
                );
            // The hour, and the lamps of the evening. The probe draws nothing but the sky: a small picture of it for everything that mirrors.
            SetTheClock();
            Color boards = BuildingFactory.Boards.GetColor("_EmissionColor");
            new GameObject("Night Lights")
                .AddComponent<NightLights>()
                .Configure(new[]
                    {
                        new NightLights.Glowing
                        {
                            Material = BuildingFactory.Boards,
                            Day = boards,
                            Full = new Color(1.15f, 1.12f, 1.0f),
                        },
                        new NightLights.Glowing
                        {
                            Material = Bazaar.Things,
                            Day = Color.black,
                            Full = new Color(0.42f, 0.39f, 0.32f),
                        },
                        new NightLights.Glowing
                        {
                            Material = StreetLamps.Glass(),
                            Day = Color.black,
                            Full = new Color(9f, 7.4f, 5.2f),
                        },
                    }.Concat(ShopLamps.Evening()).Concat(BusFactory.Evening()).ToArray());
            AnimalFactory.Create(Gen);
            new GameObject("Bird Life").AddComponent<BirdLife>().Configure(BirdFactory.CreateAll(Gen));
        }

        static void SetTheClock()
        {
            var clock = new GameObject("Daylight");
            clock.transform.position = new Vector3(0f, 9000f, 0f);
            var probe = clock.AddComponent<ReflectionProbe>();
            probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
            probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.IndividualFaces;
            probe.cullingMask = 0;
            probe.clearFlags = UnityEngine.Rendering.ReflectionProbeClearFlags.Skybox;
            probe.resolution = 128;
            probe.hdr = true;
            probe.size = Vector3.one;
            probe.importance = 0;
            clock.AddComponent<Daylight>().Configure(probe);
        }
    }
}
