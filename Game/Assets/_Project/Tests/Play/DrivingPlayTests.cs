using System.Collections;
using System.Linq;
using Idukki.Player;
using Idukki.UI;
using Idukki.Vehicles;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Idukki.Tests.Play
{
    /// <summary>
    /// Play tests: the real scene, running, driven through the real keyboard path. They prove the game can be played: the jeep sits on
    /// the road, drives, steers, stops; Esc pauses; a fall hurts. The world is not drawn (the camera sees no layers) and time advances
    /// a fixed 1/50 s per frame, so the tests run the same on any machine however slow.
    /// </summary>
    public sealed partial class DrivingPlayTests
    {
        const int FramesPerSecond = 50;
        static bool _loaded;
        static Vector3 _startPosition;
        static Vector3 _autoPosition;
        static Quaternion _startRotation;
        static Quaternion _autoRotation;
        static VehicleController _jeep;
        static VehicleController _auto;

        // The Input System's own test harness: without it the editor gives the game no input unless its window has the keyboard's
        // attention, which a build machine never has. One harness for the whole class, set up before the scene creates its controls.
        static InputTestFixture _input;
        static int _inputUpdates;
        VehicleController _vehicle;
        PlayerHealth _health;
        PlayerSession _player;
        PauseMenu _menu;
        Keyboard _keys;

        [UnitySetUp]
        public IEnumerator Prepare()
        {
            if (!_loaded)
            {
                _input = new InputTestFixture();
                _input.Setup();
                InputSystem.onAfterUpdate += CountInputUpdate;
                // The harness switches on an experimental value cache and a self-check for it. The game ships with neither, so test it as shipped.
                InputSystem.settings.SetInternalFeatureFlag("USE_READ_VALUE_CACHING", false);
                InputSystem.settings.SetInternalFeatureFlag("PARANOID_READ_VALUE_CACHING_CHECKS", false);
                // On a build machine the editor window never has the keyboard's attention; without these two the input would be
                // handed to the editor instead of the game.
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings
                    .EditorInputBehaviorInPlayMode
                    .AllDeviceInputAlwaysGoesToGameView;
#endif
                Idukki.Core.SaveGame.FilePath = System.IO.Path.Combine(Application.temporaryCachePath, "test-save.json");
                System.IO.File.Delete(Idukki.Core.SaveGame.FilePath); // never the player's own game
                yield return SceneManager.LoadSceneAsync(0, LoadSceneMode.Single);
                // one level, whatever the machine: Auto steps down on a slow one, and the lowest level has fewer vehicles on the road
                Idukki.Rendering.QualityLevels.Instance.Choose((int)Idukki.Rendering.QualityLevels.Level.Medium);
            }
            Time.captureFramerate = FramesPerSecond;
            // Without a graphics card the pictures lie in the main memory, twice; half their size leaves room on an 8 GB machine.
            if (SystemInfo.graphicsDeviceName.Contains("llvmpipe") && SystemInfo.systemMemorySize < 9000)
            {
                QualitySettings.globalTextureMipmapLimit = 1;
            }

            _keys = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
            _health = Object.FindAnyObjectByType<PlayerHealth>();
            _player = Object.FindAnyObjectByType<PlayerSession>();
            if (!_loaded)
            {
                yield return null;
                _jeep = Object.FindObjectsByType<VehicleController>().First(v => v.name.Contains("Jeep"));
                Transform road = GameObject.Find("Road Start").transform;
                var world = Idukki.World.WorldStreamer.Instance;
                world.ReachOverride = 300f;
                while (!world.Ready)
                {
                    yield return null;
                }

                yield return HeComesOutOfHisHouse();
                _player.GetInto(_jeep);
                _jeep.Teleport(road.position, road.rotation);
            }
            Idukki.World.Traffic.Instance.On = false; // only its own test has other people on the road
            Idukki.World.Passersby.Instance.On = false;
            Idukki.World.Weather.Instance.Set(Idukki.World.Weather.Kind.Clear, true, true);
            Idukki.World.Daylight.Instance.Hold(9.6f); // and the same fine forenoon for all
            _vehicle = _jeep;
            _menu = Object.FindAnyObjectByType<PauseMenu>();
            Assert.IsNotNull(_vehicle, "vehicle");
            Assert.IsNotNull(_health, "player health");
            Assert.IsNotNull(_menu, "pause menu");
            Assert.IsNotNull(_player, "player");
            Camera view = Camera.main;
            if (view)
            {
                view.cullingMask = 0;
                view.clearFlags = CameraClearFlags.SolidColor;
            }

            Hold();
            _menu.Show(PauseMenu.Page.Closed);
            if (!_loaded)
            {
                Idukki.World.Law law = Idukki.World.Law.Instance;
                _policeAsBuilt = law && law.enabled;
                if (law)
                {
                    law.enabled = true;
                }

                _loaded = true;
                yield return Seconds(2f);
                _startPosition = _vehicle.transform.position;
                _startRotation = _vehicle.transform.rotation;
                foreach (VehicleController v in VehicleController.All)
                {
                    if (v != _jeep && v.name.Contains("start"))
                    {
                        _auto = v;
                        _autoPosition = v.transform.position;
                        _autoRotation = v.transform.rotation;
                    }
                }
            }
            else
            {
                // Every test starts the same way: in the jeep at the start, with the auto back where it was parked.
                _vehicle.GetComponent<VehicleDamage>().Repair();
                _player.GetInto(_vehicle);
                _health.Restore();
                if (_auto)
                {
                    _auto.Teleport(_autoPosition + Vector3.up * 0.05f, _autoRotation);
                }

                _vehicle.Teleport(_startPosition + Vector3.up * 0.15f, _startRotation);
                // A test far away may have ended while this square was on its way out; people and the auto would vanish in the middle of the next one. So wait
                // until the squares have come to rest.
                yield return Settled();
                _vehicle.Teleport(_startPosition + Vector3.up * 0.15f, _startRotation);
                yield return Seconds(1.5f);
                if (!_auto)
                {
                    _auto = VehicleController.All.FirstOrDefault(v => v && v != _jeep && v.name.Contains("start"));
                    if (_auto)
                    {
                        _auto.Teleport(_autoPosition + Vector3.up * 0.05f, _autoRotation);
                        yield return Seconds(0.5f);
                    }
                } // a test far away had its square unloaded: it is back, with another auto
            }
        }

        [TearDown]
        public void LetGo()
        {
            Hold();
            if (Mouse.current != null)
            {
                InputSystem.QueueStateEvent(Mouse.current, new MouseState());
            }

            Object.Destroy(_tank); // one that failed half way leaves its river behind for the next
            Object.Destroy(_tankFloor);
            Time.timeScale = 1f;
            if (_jeep)
            {
                _jeep.gameObject.SetActive(true);
            }
        }

        [OneTimeTearDown]
        public void RestoreInput()
        {
            Time.captureFramerate = 0;
            InputSystem.onAfterUpdate -= CountInputUpdate;
            if (_input != null)
            {
                _input.TearDown();
                _input = null;
            }
            _loaded = false;
        }

        static void CountInputUpdate() => _inputUpdates++;

        void Hold(params Key[] keys) => InputSystem.QueueStateEvent(_keys, new KeyboardState(keys));

        void Press(params Key[] keys) => Hold(keys); // let go again with Hold()

        // One frame. Under the test harness nothing pumps input by itself, so it is pumped here, once, at the end of the frame;
        // if something else already did, it is left alone (two pumps in a frame would swallow "pressed this frame").
        static IEnumerator Frame()
        {
            int before = _inputUpdates;
            yield return null;
            if (_inputUpdates == before)
            {
                InputSystem.Update();
            }

            while (Idukki.World.WorldStreamer.Instance && !Idukki.World.WorldStreamer.Instance.Ready)
            {
                yield return null; // the world waits for the square he was put in, and so do the tests
            }
        }

        /// <summary>Waits until every square wanted where he now is has come and every other has gone.</summary>
        static IEnumerator Settled()
        {
            var world = Idukki.World.WorldStreamer.Instance;
            float until = Time.realtimeSinceStartup + 120f;
            for (int quiet = 0; quiet < 10 && Time.realtimeSinceStartup < until; )
            {
                yield return Frame();
                quiet = world.Settled ? quiet + 1 : 0;
            }
            Assert.IsTrue(world.Settled, "the squares of the world round him have come to rest");
        }

        static IEnumerator Seconds(float seconds)
        {
            for (int i = 0; i < Mathf.CeilToInt(seconds * FramesPerSecond); i++)
            {
                yield return Frame();
            }
        }

        IEnumerator Tap(Key key)
        {
            Hold(key);
            yield return Frame();
            yield return Frame();
            Hold();
            yield return Frame();
            yield return Frame();
        }

        static string _start = "not run";

        // Only possible once, before anything else has happened: what a player sees when the game starts. Judged by the test below.
        IEnumerator HeComesOutOfHisHouse()
        {
            for (int i = 0; i < 40; i++)
            {
                yield return Frame(); // he stands once the ground under him is there
            }

            var house = Idukki.World.House.All.First(h => h.Price == 0);
            var walker = _player.GetComponent<PlayerWalker>();
            _start = "";
            float open = 0f;
            HeStandsInHisRoom(house, walker);
            yield return Tap(Key.E);
            yield return Seconds(1f);
            walker.WalkTo(house.Outside.position);
            for (int i = 0; i < 6 * FramesPerSecond && walker.WalkingByHimself; i++)
            {
                yield return Frame();
                open = Mathf.Max(open, house.DoorOpen);
            }
            Vector3 left = _player.transform.position - house.Outside.position;
            if (new Vector2(left.x, left.z).magnitude > 0.5f || Mathf.Abs(left.y) > 0.3f)
            {
                _start += $"he ends up {left} from the veranda; ";
            }

            if (open < 0.95f)
            {
                _start += $"the door opened only {open:0.00}; ";
            }

            float jeep = Vector3.Distance(_jeep.transform.position, _player.transform.position);
            if (jeep > 14f)
            {
                _start += $"his jeep is {jeep:0} m away; ";
            }

            if (_jeep.transform.up.y < 0.97f)
            {
                _start += "his jeep does not stand level; ";
            }

            yield return HeWalksOutThroughTheGateway(house, walker);
        }

        void HeStandsInHisRoom(Idukki.World.House house, PlayerWalker walker)
        {
            if (_player.Current != PlayerSession.Mode.OnFoot)
            {
                _start += "he does not start on foot; ";
            }

            if (Vector3.Distance(_player.transform.position, house.Inside.position) > 0.6f)
            {
                _start += "he does not start inside his door; ";
            }

            if (walker.WalkingByHimself || house.DoorOpen > 0f)
            {
                _start += "he is not left to open the door himself; ";
            }

            if (_player.GetComponent<HomeLife>().Offer != "Open the door")
            {
                _start += "the door is not offered to him; ";
            }
        }

        // Down the steps and out through the gateway on foot.
        IEnumerator HeWalksOutThroughTheGateway(Idukki.World.House house, PlayerWalker walker)
        {
            walker.WalkTo(house.transform.TransformPoint(new Vector3(-1.7f, 0f, 7.5f)));
            while (walker.WalkingByHimself)
            {
                yield return Frame();
            }

            walker.WalkTo(house.transform.TransformPoint(new Vector3(0f, 0f, 10.5f)));
            while (walker.WalkingByHimself)
            {
                yield return Frame();
            }

            Vector3 yard = house.transform.InverseTransformPoint(_player.transform.position);
            if (yard.z < 9.5f || Mathf.Abs(yard.y) > 0.35f)
            {
                _start += $"he cannot walk down into the yard, he is at {yard}; ";
            }
        }

        [UnityTest]
        public IEnumerator TheGameStartsInHisRoomAndHeOpensTheDoorHimself()
        {
            yield return null;
            Assert.IsEmpty(_start);
        }

        [UnityTest]
        public IEnumerator HeDrivesOutOfTheYardOntoTheRoad()
        {
            var house = Idukki.World.House.All.First(h => h.Price == 0);
            _vehicle.Teleport(house.Parking.position, house.Parking.rotation);
            yield return Seconds(1f);
            Hold(Key.W);
            for (int i = 0; i < 6 * FramesPerSecond && house.transform.InverseTransformPoint(_vehicle.transform.position).z < 14.5f; i++)
            {
                yield return Frame();
            }

            Hold(Key.Space);
            yield return Seconds(1.5f);
            Hold();
            Vector3 at = house.transform.InverseTransformPoint(_vehicle.transform.position);
            Assert.Greater(at.z, 12.5f, "through the gateway");
            Assert.Greater(_vehicle.transform.up.y, 0.9f, "upright");
            Assert.AreEqual(PlayerHealth.Max, _health.Current, 0.5f, "without hitting anything");
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    }
}
