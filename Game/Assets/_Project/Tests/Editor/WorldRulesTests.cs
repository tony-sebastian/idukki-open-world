using System.Linq;
using Idukki.Editor.Build;
using NUnit.Framework;
using OpenWorld.Vehicles;
using OpenWorld.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Idukki.Tests
{
    /// <summary>
    /// The rules the generated world must obey (project skill, "The world must obey physics"), checked on squares the importer wrote: the one the
    /// game starts in and some that differ from it most (a town, a bazaar in the hills). Run the world importer first; without the start square
    /// these tests fail, because a build would fail too. The others are skipped when only the squares round the start were imported.
    /// </summary>
    [TestFixture("Kunnimanikkavu")]
    [TestFixture("Elathottam")]
    [TestFixture("Vadakkumala")]
    [TestFixture("Mazhavilchattam")]
    public sealed partial class WorldRulesTests
    {
        readonly string _place;
        bool Start => _place == "Kunnimanikkavu";
        Terrain _terrain;

        public WorldRulesTests(string place) => _place = place;

        // How much there must be for a test to mean anything: the town's square, and the others, which have one road through forest. (The map was made small on
        // 2026-12-31: docs/briefs/small-map.md.)
        int Enough(int inTheTown, int elsewhere) => Start ? inTheTown : elsewhere;

        // Elathottam and Vadakkumala lie on one road each, where no other meets it.
        int Junctions => _place is "Kunnimanikkavu" or "Mazhavilchattam" ? 1 : 0;

        [OneTimeSetUp]
        public void OpenGeneratedScene()
        {
            Assert.IsNotEmpty(EditorBuildSettings.scenes, "No scene in the build list: run Idukki > World > Import first.");
            EditorSceneManager.OpenScene(Idukki.Editor.World.WorldImporter.MainScene);
            Vector3 at;
            if (Start)
            {
                at = GameObject.Find("Road Start").transform.position;
            }
            else
            {
                var there = Object.FindObjectsByType<WorldPlace>().FirstOrDefault(w => w.DisplayName == _place);
                Assert.IsNotNull(there, _place + " is on the map");
                at = there.transform.position;
            }
            Idukki.Editor.World.WorldScenes.Around(at, 0f);
            if (Object.FindAnyObjectByType<WorldTile>() == null)
            {
                Assert.IsFalse(Start, "the start square was not imported");
                Assert.Ignore(_place + " was not imported (only the squares round the start)");
            }
            _terrain = Object.FindObjectsByType<Terrain>().First(t => t.name == "Terrain");
        }

        // The strip along the square's edge is shared with a neighbour that is not open here; WholeWorldTests looks at it.
        bool AtTheSeam(Vector3 p)
        {
            Vector3 at = p - _terrain.transform.position;
            float size = _terrain.terrainData.size.x;
            return at.x < 3f || at.z < 3f || at.x > size - 3f || at.z > size - 3f;
        }

        // A junction near the edge is built by one square and reaches up to 60 m into the next. What a test does not find here it looks for once more
        // with the squares next to that point open too, one point after another: all eight round a town at once do not fit into 8 GB.
        void WithTheNeighbours(System.Collections.Generic.IEnumerable<Vector3> points, System.Action<Vector3> look)
        {
            Vector3 middle = _terrain.transform.position + _terrain.terrainData.size * 0.5f;
            try
            {
                foreach (Vector3 p in points)
                {
                    Idukki.Editor.World.WorldScenes.Around(p, 70f);
                    Physics.SyncTransforms();
                    look(p);
                }
            }
            finally
            {
                Idukki.Editor.World.WorldScenes.Around(middle, 0f);
                Resources.UnloadUnusedAssets();
                Physics.SyncTransforms();
                if (!_terrain)
                {
                    _terrain = Object.FindObjectsByType<Terrain>().First(t => t.name == "Terrain");
                }
            }
        }

        static bool OfARoad(Collider c)
        {
            for (Transform t = c.transform; t; t = t.parent)
            {
                if (t.name == "Roads")
                {
                    return true;
                }
            }

            return false;
        }

        float GroundAt(Vector3 p) => _terrain.SampleHeight(p) + _terrain.transform.position.y;

        static Vector3[] WorldVertices(MeshFilter mf) => mf.sharedMesh.vertices.Select(v => mf.transform.TransformPoint(v)).ToArray();

        [Test]
        public void WaterNeverFlowsUphill()
        {
            foreach (MeshFilter mf in GameObject.Find("Water").GetComponentsInChildren<MeshFilter>())
            {
                Vector3[] v = WorldVertices(mf); // a ribbon: vertex pairs from the high end to the low end
                for (int i = 2; i < v.Length; i += 2)
                {
                    Assert.LessOrEqual(v[i].y, v[i - 2].y + 0.002f, $"{mf.name} rises at vertex {i}");
                }
            }
        }

        [Test]
        public void WaterSurfaceIsLevelAcrossItsWidth()
        {
            foreach (MeshFilter mf in GameObject.Find("Water").GetComponentsInChildren<MeshFilter>())
            {
                Vector3[] v = WorldVertices(mf);
                for (int i = 0; i < v.Length; i += Idukki.Editor.World.Rivers.Across)
                {
                    for (int k = 1; k < Idukki.Editor.World.Rivers.Across; k++)
                    {
                        Assert.AreEqual(v[i].y, v[i + k].y, 0.002f, $"{mf.name} tilts sideways at vertex {i}");
                    }
                }
            }
        }

        [Test]
        public void BuildingsStandOnLevelGround()
        {
            Transform root = GameObject.Find("Buildings").transform;
            Assert.Greater(root.childCount, Enough(60, 2));
            foreach (Transform b in root)
            {
                float min = float.MaxValue;
                float max = float.MinValue;
                foreach (
                    Vector3 o in new[]
                    {
                        new Vector3(2.5f, 0, 2.5f),
                        new Vector3(-2.5f, 0, 2.5f),
                        new Vector3(2.5f, 0, -2.5f),
                        new Vector3(-2.5f, 0, -2.5f),
                    }
                )
                {
                    float g = GroundAt(b.position + o);
                    min = Mathf.Min(min, g);
                    max = Mathf.Max(max, g);
                }
                Assert.Less(max - min, 0.6f, $"{b.name} at {b.position} stands on a slope");
            }
        }

        [Test]
        public void TheTestStretchIsOnARoad()
        {
            Transform jeep = GameObject.Find("Road Start").transform;
            if (!Start)
            {
                Assert.Ignore("only in the start square");
            }

            Transform roads = GameObject.Find("Roads").transform;
            Physics.SyncTransforms();
            RaycastHit[] hits = Physics.RaycastAll(jeep.position + Vector3.up * 5f, Vector3.down, 30f);
            Assert.IsTrue(hits.Any(h => h.collider.transform.IsChildOf(roads)), "There is no road under the jeep's starting point.");
        }

        [Test]
        public void TerrainsStayWithinTheGroundLayerLimit()
        {
            foreach (Terrain t in Object.FindObjectsByType<Terrain>())
            {
                Assert.LessOrEqual(t.terrainData.terrainLayers.Length, ShaderStripping.MaxTerrainLayers, t.name);
            }
        }

        /// <summary>Walls, guard stones and drains stand beside the tar of every road, not on it, and in no house.</summary>
        [Test]
        public void NothingBesideTheRoadStandsOnIt()
        {
            GameObject side = GameObject.Find("Roadside");
            if (!side)
            {
                Assert.Ignore("nothing stands beside the roads of this square");
            }

            Transform roads = GameObject.Find("Roads").transform;
            Physics.SyncTransforms();
            int points = 0;
            int on = 0;
            string where = "";
            foreach (MeshFilter mf in side.GetComponentsInChildren<MeshFilter>())
            {
                bool drain = mf.name == "Covered Drain";
                Vector3[] v = WorldVertices(mf);
                for (int i = 0; i < v.Length; i += 7)
                {
                    points++;
                    foreach (RaycastHit hit in Physics.RaycastAll(v[i] + Vector3.up * 4f, Vector3.down, 7f))
                    {
                        if (hit.collider.transform.IsChildOf(roads) && Mathf.Abs(hit.point.y - v[i].y) < 3f)
                        {
                            on++;
                            if (where.Length < 600)
                            {
                                where += $" {mf.name} at {v[i]};";
                            }

                            break;
                        }
                    }
                }
            }
            Assert.Greater(points, 50);
            Assert.Less(on, points / 400f + 1f, $"{on} of {points} points stand on tar:{where}");
        }

        [Test]
        public void TheSunRisesInTheEastStandsHighAtNoonAndSetsInTheWest()
        {
            Assert.Less(Mathf.Abs(Daylight.Elevation(6.5f)), 6f, "sunrise");
            Assert.Greater(Daylight.SunAt(7f).x, 0.8f, "in the east");
            Assert.Less(Daylight.SunAt(17.5f).x, -0.8f, "in the west");
            Assert.That(Daylight.Elevation(Daylight.SolarNoon), Is.InRange(60f, 80f), "high at noon");
            Assert.Less(Daylight.SunAt(12.35f).z, 0f, "from the south in winter");
            Assert.Less(Daylight.Elevation(0f), -40f);
            var noon = new Daylight.Look
            {
                Sun = Color.white,
                Sky = new Color(.9f, .9f, .95f),
                Horizon = new Color(.7f, .7f, .72f),
                Ground = new Color(.4f, .38f, .26f),
                Haze = new Color(.46f, .5f, .6f),
                Strength = 1f,
                Shadow = 0.92f,
                Thick = 1f,
            };
            float last = -1f;
            for (float h = 4.8f; h <= 11f; h += 0.1f)
            {
                float now = Daylight.LookAt(h, noon).Sky.grayscale;
                Assert.GreaterOrEqual(now, last - 1e-4f, "the morning only gets lighter, at " + h);
                last = now;
            }
            for (float h = 0f; h < 24f; h += 0.25f)
            {
                Daylight.Look l = Daylight.LookAt(h, noon);
                Assert.Greater(l.Sky.grayscale, 0.03f, "never quite black, at " + h);
                if (Daylight.Elevation(h) < -9f && Daylight.Elevation(h) > -80f && h is > 20f or < 4f)
                {
                    Assert.Greater(l.Strength, 0.05f, "the moon is up, at " + h);
                }
            }
        }

        [Test]
        public void TheSceneHasWhatTheGameNeeds()
        {
            Assert.IsNotNull(Camera.main, "main camera");
            Assert.IsNotNull(Object.FindAnyObjectByType<VehicleController>(), "vehicle");
            Assert.IsNotNull(Object.FindAnyObjectByType<EnvironmentLighting>(), "sky light");
            Assert.IsNotNull(RenderSettings.sun, "sun");
            var hud = Object.FindAnyObjectByType<Idukki.UI.Hud>();
            Assert.IsNotNull(hud, "HUD");
            Assert.IsNotNull(hud.Map, "minimap picture");
            Assert.IsNotNull(Object.FindAnyObjectByType<Idukki.UI.PauseMenu>(), "pause menu");
            Assert.IsNotNull(Object.FindAnyObjectByType<OpenWorld.Player.PlayerHealth>(), "player health");
            Assert.IsNotNull(Object.FindAnyObjectByType<Idukki.Player.PlayerSession>(), "player");
            Assert.IsNotNull(Object.FindAnyObjectByType<OpenWorld.Audio.GameAudio>(), "game audio");
            var voice = Object.FindAnyObjectByType<OpenWorld.Vehicles.VehicleAudio>();
            Assert.IsNotNull(voice, "vehicle sound");
            Assert.IsNotNull(voice.GetComponent<AudioSource>().outputAudioMixerGroup, "vehicle sound is routed to a mixer group");
            foreach (var v in Object.FindObjectsByType<OpenWorld.Vehicles.VehicleAudio>())
            {
                Assert.IsNotNull(v.Bank, v.transform.root.name + " has its recorded sounds");
            }

            foreach (var doc in Object.FindObjectsByType<UnityEngine.UIElements.UIDocument>())
            {
                Assert.IsNotNull(doc.panelSettings, doc.name + " panel");
                Assert.IsNotNull(doc.visualTreeAsset, doc.name + " layout");
            }
        }
    }
}
