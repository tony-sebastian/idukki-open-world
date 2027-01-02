using System.Collections;
using System.Linq;
using Idukki.Player;
using Idukki.UI;
using NUnit.Framework;
using OpenWorld.Player;
using OpenWorld.Vehicles;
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
            bool first = !_loaded;
            if (first)
            {
                yield return StartTheGame();
            }

            Time.captureFramerate = FramesPerSecond;
            _keys = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
            _health = Object.FindAnyObjectByType<PlayerHealth>();
            _player = Object.FindAnyObjectByType<PlayerSession>();
            _menu = Object.FindAnyObjectByType<PauseMenu>();
            if (first)
            {
                yield return null;
                yield return FromHisRoomToTheRoad();
            }

            AQuietWorld();
            _vehicle = _jeep;
            Assert.IsNotNull(_vehicle, "vehicle");
            Assert.IsNotNull(_health, "player health");
            Assert.IsNotNull(_menu, "pause menu");
            Assert.IsNotNull(_player, "player");
            Hold();
            _menu.Show(PauseMenu.Page.Closed);
            yield return first ? RememberTheStart() : BackToTheStart();
        }

        static IEnumerator StartTheGame()
        {
            OurOwnInput();
            Idukki.Core.SaveGame.FilePath = System.IO.Path.Combine(Application.temporaryCachePath, "test-save.json");
            System.IO.File.Delete(Idukki.Core.SaveGame.FilePath); // never the player's own game
            yield return SceneManager.LoadSceneAsync(0, LoadSceneMode.Single);
            // one level, whatever the machine: Auto steps down on a slow one, and the lowest level has fewer vehicles on the road
            OpenWorld.Rendering.QualityLevels.Instance.Choose((int)OpenWorld.Rendering.QualityLevels.Level.Medium);
            // Without a graphics card the pictures lie in the main memory, twice; half their size leaves room on an 8 GB machine.
            if (SystemInfo.graphicsDeviceName.Contains("llvmpipe") && SystemInfo.systemMemorySize < 9000)
            {
                QualitySettings.globalTextureMipmapLimit = 1;
            }
        }

        static void OurOwnInput()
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
        }

        IEnumerator FromHisRoomToTheRoad()
        {
            _jeep = Object.FindObjectsByType<VehicleController>().First(v => v.name.Contains("Jeep"));
            Transform road = GameObject.Find("Road Start").transform;
            var world = OpenWorld.World.WorldStreamer.Instance;
            world.ReachOverride = 300f;
            while (!world.Ready)
            {
                yield return null;
            }

            yield return HeComesOutOfHisHouse();
            _player.GetInto(_jeep);
            _jeep.Teleport(road.position, road.rotation);
        }

        // Nobody else on the road, a fine forenoon, and nothing drawn: only the tests that are about these have them.
        static void AQuietWorld()
        {
            Idukki.Life.Traffic.Instance.On = false;
            Idukki.Life.Passersby.Instance.On = false;
            OpenWorld.World.Weather.Instance.Set(OpenWorld.World.Weather.Kind.Clear, true, true);
            OpenWorld.World.Daylight.Instance.Hold(9.6f);
            Camera view = Camera.main;
            if (view)
            {
                view.cullingMask = 0;
                view.clearFlags = CameraClearFlags.SolidColor;
            }
        }

        IEnumerator RememberTheStart()
        {
            Idukki.Life.Law law = Idukki.Life.Law.Instance;
            _policeAsBuilt = law && law.enabled;
            if (law)
            {
                law.enabled = true;
            }

            _loaded = true;
            yield return Seconds(2f);
            _startPosition = _vehicle.transform.position;
            _startRotation = _vehicle.transform.rotation;
            _auto = TheAutoAtTheStart();
            if (_auto)
            {
                _autoPosition = _auto.transform.position;
                _autoRotation = _auto.transform.rotation;
            }
        }

        static VehicleController TheAutoAtTheStart() =>
            VehicleController.All.LastOrDefault(v => v && v != _jeep && v.name.Contains("start"));

        // Every test starts the same way: in the jeep at the start, with the auto back where it was parked.
        IEnumerator BackToTheStart()
        {
            _vehicle.GetComponent<VehicleDamage>().Repair();
            _player.GetInto(_vehicle);
            _health.Restore();
            ParkTheAuto();
            _vehicle.Teleport(_startPosition + Vector3.up * 0.15f, _startRotation);
            // A test far away may have ended while this square was on its way out; people and the auto would vanish in the middle of the next one. So wait
            // until the squares have come to rest.
            yield return Settled();
            _vehicle.Teleport(_startPosition + Vector3.up * 0.15f, _startRotation);
            yield return Seconds(1.5f);
            if (!_auto)
            {
                _auto = TheAutoAtTheStart(); // a test far away had its square unloaded: it is back, with another auto
                ParkTheAuto();
                yield return Seconds(0.5f);
            }
        }

        static void ParkTheAuto()
        {
            if (_auto)
            {
                _auto.Teleport(_autoPosition + Vector3.up * 0.05f, _autoRotation);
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

            while (OpenWorld.World.WorldStreamer.Instance && !OpenWorld.World.WorldStreamer.Instance.Ready)
            {
                yield return null; // the world waits for the square he was put in, and so do the tests
            }
        }

        /// <summary>Waits until every square wanted where he now is has come and every other has gone.</summary>
        static IEnumerator Settled()
        {
            var world = OpenWorld.World.WorldStreamer.Instance;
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

        /// <summary>Waits for it, at most so many seconds.</summary>
        static IEnumerator Until(System.Func<bool> so, float atMost)
        {
            for (int i = 0; i < Mathf.CeilToInt(atMost * FramesPerSecond) && !so(); i++)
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

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    }
}
