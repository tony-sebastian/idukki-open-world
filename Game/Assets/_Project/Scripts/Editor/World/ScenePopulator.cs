using System.Linq;
using System.Collections.Generic;
using Idukki.Audio;
using Idukki.Cameras;
using Idukki.DevTools;
using Idukki.Editor.Audio;
using Idukki.Editor.UI;
using Idukki.Nature;
using Idukki.People;
using Idukki.Player;
using Idukki.UI;
using Idukki.Vehicles;
using Idukki.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Idukki.Editor.World
{
    /// <summary>Import step: buildings and place names, then the player at the wheel, the cameras, vehicles, people, screens and sound.</summary>
    public static class ScenePopulator
    {
        const string Gen = WorldBuild.Gen;
        public const string RoadStart = "Road Start";

        public static void PlaceBuildingsAndNames(WorldBuild build)
        {
            Transform buildings = new GameObject("Buildings (procedural placement)").transform;
            foreach (BuildingFactory.Site site in build.Sites) if (!site.Home.HasValue) BuildingFactory.Create(site, buildings);
            Transform homes = new GameObject("Homes").transform;
            foreach (BuildingFactory.Site site in build.Sites) if (site.Home.HasValue) HomeFactory.Create(site, homes, Gen);

            Transform places = new GameObject("Places").transform;
            foreach (Place place in build.Data.places)
            {
                bool onTheMap = place.x >= 0 && place.z >= 0 && place.x <= build.Data.sizeX && place.z <= build.Data.sizeZ;
                if (!onTheMap) continue;
                var go = new GameObject(place.name);
                go.transform.SetParent(places, false);
                go.transform.position = new Vector3(place.x, build.Ground.Sample(new Vector2(place.x, place.z)), place.z);
                var marker = go.AddComponent<WorldPlace>();
                marker.DisplayName = place.name;
                marker.Kind = place.kind;
            }
        }

        /// <summary>Returns where the player starts.</summary>
        public static Vector3 PlacePlayerAndVehicles(WorldBuild build)
        {
            (Vector3 start, Vector3 direction) = FindStart(build.Roads, build.Hamlet);
            var jeep = (GameObject)PrefabUtility.InstantiatePrefab(VehicleFactory.CreateJeep(Gen));
            // The stretch of road by the hamlet that the standard pictures and the driving tests use; his jeep stands in the yard of his house.
            new GameObject(RoadStart).transform.SetPositionAndRotation(start + Vector3.up * 0.75f, Quaternion.LookRotation(direction, Vector3.up));
            House home = Object.FindObjectsByType<House>(FindObjectsSortMode.None).FirstOrDefault(h => h.Price == 0);
            if (home) jeep.transform.SetPositionAndRotation(home.Parking.position, home.Parking.rotation);
            else jeep.transform.SetPositionAndRotation(start + Vector3.up * 0.75f, Quaternion.LookRotation(direction, Vector3.up));
            AutoStands.Create(build, start, direction);

            GameObject camera = CreateCamera(jeep.transform);
            var follow = camera.GetComponent<FollowCamera>();
            Texture2D map = MapBaker.Bake(Gen + "/Map/T_Map.png", build.Ground, build.LandCover, build.Roads, build.Waters, build.Sites, WorldBuild.BedHalf);

            PlayerSession session = CreatePlayer(jeep.GetComponent<VehicleController>(), camera, follow);
            GameObject human = CharacterFactory.CreateHuman(Gen, out CharacterFactory.Gait gait);
            CreatePlayerBody(human, gait, jeep, session, camera);

            // Everybody else, and the means of speaking to them.
            PeopleFactory.Populate(Gen, human, gait.Walk, build.Sites);
            TrafficFactory.Create(build, Gen, human);
            session.gameObject.AddComponent<Talk>();
            session.gameObject.AddComponent<HomeLife>();
            CreateScreens(build, session, map);
            CreateSoundAndBirds();
            return home ? home.Outside.position : start;
        }

        /// <summary>Start on the widest road, a short walk from the hamlet centre, facing it.</summary>
        static (Vector3 position, Vector3 direction) FindStart(List<Run> roads, Vector2 hamlet)
        {
            const float WalkFromHamlet = 170f;
            float best = float.MaxValue;
            Vector3 position = new Vector3(hamlet.x, 0, hamlet.y), direction = Vector3.forward;
            foreach (Run road in roads)
                for (int i = 3; i < road.Count - 3; i++)
                {
                    if (!road.Inside[i] || road.Way.bridge) continue;
                    float distance = Vector2.Distance(road.P[i], hamlet);
                    float score = Mathf.Abs(distance - WalkFromHamlet) - road.Way.width * 60f + Mathf.Abs(road.H[i + 3] - road.H[i - 3]) / Mathf.Max(1f, Vector2.Distance(road.P[i + 3], road.P[i - 3])) * 900f;       // on the level, if there is any
                    if (score >= best + 60f) continue;
                    score += Wander(road, i, hamlet) * 25f; if (score >= best) continue;
                    best = score;
                    position = new Vector3(road.P[i].x, road.H[i], road.P[i].y);
                    Vector2 along = (road.P[i + 2] - road.P[i - 2]).normalized;
                    if (Vector2.Dot(along, hamlet - road.P[i]) < 0) along = -along;
                    direction = new Vector3(along.x, 0, along.y);
                }
            return (position, direction);
        }

        /// <summary>How far, in metres, the road strays sideways from a straight line in the 80 m ahead: the tests drive it with the wheel straight.</summary>
        static float Wander(Run road, int from, Vector2 towards)
        {
            Vector2 along = (road.P[from + 2] - road.P[from - 2]).normalized; int step = Vector2.Dot(along, towards - road.P[from]) < 0 ? -1 : 1; along *= step; float most = 0f, gone = 0f;
            for (int i = from; gone < 80f; i += step)
            {
                if (i + step < 1 || i + step >= road.Count - 1) return 12f;
                gone += Vector2.Distance(road.P[i], road.P[i + step]); Vector2 off = road.P[i + step] - road.P[from]; most = Mathf.Max(most, Mathf.Abs(along.x * off.y - along.y * off.x));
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
            onFoot.Configure(walker);
            onFoot.enabled = false;
            player.AddComponent<AudioSource>().outputAudioMixerGroup = AudioAssets.Group("SFX");
            player.AddComponent<FootstepAudio>().Configure(walker);
            var session = player.AddComponent<PlayerSession>();
            session.Configure(jeep, follow, onFoot);
            return session;
        }

        /// <summary>The body everyone sees: seated at the wheel to begin with (posed here so that edit-mode previews show a driver).</summary>
        static void CreatePlayerBody(GameObject human, CharacterFactory.Gait gait, GameObject jeep, PlayerSession session, GameObject camera)
        {
            var person = (GameObject)PrefabUtility.InstantiatePrefab(human);
            person.name = "Player Body";
            Vector3 seat = jeep.transform.TransformPoint(jeep.GetComponent<VehicleCabin>().BodySeat);
            person.transform.SetPositionAndRotation(seat, jeep.transform.rotation);
            CharacterFactory.Pose(person, "Drive");
            person.AddComponent<PlayerBody>().Configure(session, session.GetComponent<PlayerWalker>(), camera.GetComponent<FollowCamera>(),
                camera.GetComponent<OnFootCamera>(), gait.Walk, gait.Run);
        }

        static void CreateScreens(WorldBuild build, PlayerSession session, Texture2D map)
        {
            var mapSize = new Vector2(build.Data.sizeX, build.Data.sizeZ);
            UiAssets.AddScreen<Hud>("HUD", "Assets/_Project/UI/Hud/Hud.uxml", 0).Configure(session, session.GetComponent<PlayerHealth>(), map, mapSize, build.Data.minHeight);
            UiAssets.AddScreen<WorldMap>("Map", "Assets/_Project/UI/Map/WorldMap.uxml", 5).Configure(map, mapSize);
            new GameObject("Map Names").AddComponent<MapNames>().Configure(MapBaker.Names(build));
            UiAssets.AddScreen<PauseMenu>("Menu", "Assets/_Project/UI/Menu/PauseMenu.uxml", 10);
        }

        static void CreateSoundAndBirds()
        {
            new GameObject("Game Audio").AddComponent<GameAudio>().Configure(AudioAssets.Mixer(), AudioAssets.Group("UI"));
            new GameObject("Effect Sounds").AddComponent<EffectSounds>().Configure(AudioAssets.Effects(), AudioAssets.Group("SFX"));
            new GameObject("Nature Sound").AddComponent<NatureSound>().Configure(AudioAssets.Group("Ambience"), NatureAssets.Bank());
            new GameObject("Bird Life").AddComponent<BirdLife>().Configure(BirdFactory.CreateAll(Gen));
        }
    }
}
