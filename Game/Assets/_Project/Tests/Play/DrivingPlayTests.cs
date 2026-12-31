using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Idukki.Core;
using Idukki.Player;
using Idukki.Rules.OnFoot;
using Idukki.UI;
using Idukki.Vehicles;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using StringComparison = System.StringComparison;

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
            for (int i = 0; i < 20 && !_player.GetComponent<PlayerWalker>().WalkingByHimself; i++)
            {
                yield return Frame(); // he sets out once the ground under him is there
            }

            var house = Idukki.World.House.All.First(h => h.Price == 0);
            var walker = _player.GetComponent<PlayerWalker>();
            _start = "";
            float open = 0f;
            if (_player.Current != PlayerSession.Mode.OnFoot)
            {
                _start += "he does not start on foot; ";
            }

            if (Vector3.Distance(_player.transform.position, house.Inside.position) > 0.6f)
            {
                _start += "he does not start inside his door; ";
            }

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
            // Down the steps and out through the gateway on foot, then back.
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

        [UnityTest, Timeout(600000)]
        public IEnumerator OtherVehiclesDriveAboutKeepLeftAndDoNotCrash()
        {
            Transform yard = Idukki.World.House.All.First(h => h.Price == 0).Parking;
            _vehicle.Teleport(yard.position, yard.rotation);
            var traffic = Idukki.World.Traffic.Instance;
            traffic.On = true;
            yield return Seconds(8f);
            Assert.GreaterOrEqual(traffic.Vehicles.Count, 5, "vehicles on the road");
            var gone = new Dictionary<TrafficDriver, float>();
            var was = new Dictionary<TrafficDriver, Vector3>();
            float worst = 0f;
            int samples = 0;
            int off = 0;
            int over = 0;
            int stuck = 0;
            string log = "";
            for (int i = 0; i < 60 * FramesPerSecond; i++)
            {
                yield return Frame();
                if (i % 10 != 0)
                {
                    continue;
                }

                foreach (TrafficDriver t in traffic.Vehicles)
                {
                    if (!t)
                    {
                        continue;
                    }

                    Vector3 at = t.transform.position;
                    if (was.TryGetValue(t, out Vector3 before) && Vector3.Distance(at, before) < 8f)
                    {
                        gone[t] = gone.GetValueOrDefault(t) + Vector3.Distance(at, before);
                    }

                    was[t] = at;
                    samples++;
                    worst = Mathf.Max(worst, t.OffLine);
                    if (t.OffLine > 1.4f)
                    {
                        off++;
                        if (log.Length < 2500 && off % 6 == 1)
                        {
                            log += t.name + " " + t.State + "; ";
                        }
                    }
                    if (t.transform.up.y < 0.6f)
                    {
                        over++;
                    }

                    if (t.StuckFor > 15f)
                    {
                        stuck++;
                        if (log.Length < 1500 && i % 100 == 0)
                        {
                            log += $"{t.name} stuck at {at:0}; ";
                        }
                    }
                }
            }
            traffic.On = false;
            string told = $"{samples} looks, worst {worst:0.0} m off its line, {off} off, {over} overturned, {stuck} stuck; {log}";
            Debug.Log("TRAFFIC " + told + string.Join(" ", gone.Values.Select(g => g.ToString("0", CultureInfo.InvariantCulture))));
            Assert.Greater(gone.Values.Average(), 200f, "they get about: metres in a minute, on average. " + told);
            Assert.Less(over / (float)samples, 0.01f, told);
            Assert.Less(off / (float)samples, 0.08f, told);
            Assert.Less(stuck / (float)samples, 0.1f, told);
        }

        [UnityTest]
        public IEnumerator TheGameStartsWithHimComingOutOfHisHouse()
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

        [UnityTest]
        public IEnumerator HeSleepsAndSavesAtHomeAndBuysTheHouseByTheClub()
        {
            yield return OnFoot();
            var walker = _player.GetComponent<PlayerWalker>();
            var life = _player.GetComponent<HomeLife>();
            var home = Idukki.World.House.All.First(h => h.Price == 0);
            _health.Damage(30f);
            walker.Teleport(home.Bed.position, 90f);
            yield return Seconds(0.4f);
            Assert.AreEqual("Sleep and save", life.Offer);
            yield return Tap(Key.E);
            yield return Seconds(4f);
            Assert.AreEqual(PlayerHealth.Max, _health.Current, 0.01f, "rested");
            Assert.IsTrue(System.IO.File.Exists(Idukki.Core.SaveGame.FilePath), "the game is saved");
            Assert.AreEqual(0f, life.Dark, 0.01f, "awake again");
            var sale = Idukki.World.House.All.Where(h => h.Price > 0).OrderBy(h => h.Price).First();
            Assert.IsFalse(sale.Owned);
            walker.Teleport(sale.Outside.position, 0f);
            yield return Settled();
            sale = Idukki.World.House.All.Where(h => h.Price > 0).OrderBy(h => h.Price).First();
            walker.Teleport(sale.Outside.position, 0f);
            yield return Seconds(0.6f);
            Assert.Less(sale.DoorOpen, 0.01f, "another man's door stays shut");
            StringAssert.Contains("Buy", life.Offer);
            int had = Idukki.Core.SaveGame.Current.Money;
            yield return Tap(Key.E);
            Assert.IsTrue(sale.Owned, "bought");
            Assert.AreEqual(had - sale.Price, Idukki.Core.SaveGame.Current.Money);
            yield return Seconds(1f);
            Assert.Greater(sale.DoorOpen, 0.9f, "and now it opens for him");
            string path = Idukki.Core.SaveGame.FilePath;
            Idukki.Core.SaveGame.FilePath = path;
            Assert.IsTrue(sale.Owned, "still his after loading the game again");
            Assert.AreEqual(home.Name, Idukki.Core.SaveGame.Current.Home);
            System.IO.File.Delete(path);
            Idukki.Core.SaveGame.FilePath = path;
            walker.Teleport(_startPosition + Vector3.up * 0.3f, 0f);
            yield return Seconds(0.3f);
        }

        [UnityTest]
        public IEnumerator TheJeepRestsOnItsWheels()
        {
            yield return Seconds(1f);
            Assert.IsTrue(_vehicle.AllWheelsGrounded, "all four wheels on the ground");
            Assert.Greater(_vehicle.transform.up.y, 0.95f, "upright");
            Assert.Less(_vehicle.SpeedKmh, 1.5f, "standing still");
        }

        [UnityTest]
        public IEnumerator AcceleratingDrivesItForwardThroughTheGears()
        {
            Hold(Key.W);
            yield return Seconds(5f);
            float travelled = Vector3.Distance(_vehicle.transform.position, _startPosition);
            Assert.Greater(_vehicle.SpeedKmh, 22f, "speed after five seconds of full throttle");
            Assert.Less(_vehicle.SpeedKmh, 60f, "a 63 hp jeep is not that quick");
            Assert.Greater(travelled, 12f, "distance covered");
            Assert.GreaterOrEqual(_vehicle.Gear, 2, "changed up");
            Assert.Greater(_vehicle.transform.up.y, 0.8f, "still upright");
            Assert.Greater(
                Vector3.Dot(_vehicle.transform.position - _startPosition, _startRotation * Vector3.forward),
                8f,
                "went forwards, not backwards"
            );
        }

        [UnityTest]
        public IEnumerator TheHandbrakeStopsIt()
        {
            Hold(Key.W);
            yield return Seconds(3.5f);
            Assert.Greater(_vehicle.SpeedKmh, 12f);
            Hold(Key.Space);
            yield return Seconds(5f);
            Assert.Less(_vehicle.SpeedKmh, 2f, "stopped by the handbrake");
        }

        [UnityTest]
        public IEnumerator SteeringRightTurnsRight()
        {
            var wheel = _vehicle.GetComponent<VehicleCabin>().Steering;
            Quaternion wheelBefore = wheel.transform.localRotation;
            Hold(Key.W);
            yield return Seconds(1.5f);
            float before = _vehicle.transform.eulerAngles.y;
            Hold(Key.W, Key.D);
            yield return Seconds(1f);
            float turned = Mathf.DeltaAngle(before, _vehicle.transform.eulerAngles.y);
            Assert.Greater(_vehicle.SteerAngle, 5f, "front wheels turned right");
            Assert.That(turned, Is.InRange(4f, 100f), "one second of right lock turns the vehicle right, and by a believable amount");
            Assert.Greater(Quaternion.Angle(wheelBefore, wheel.transform.localRotation), 20f, "the steering wheel in the cabin turned");
        }

        [UnityTest]
        public IEnumerator TheLargeMapOpensNamesPlacesAndShowsTheWayByRoad()
        {
            WorldMap map = Object.FindAnyObjectByType<WorldMap>();
            Assert.IsNotNull(map, "the map");
            yield return Tap(Key.M);
            yield return Seconds(0.2f);
            Assert.IsTrue(map.Open, "M opens it");
            Assert.AreEqual(0f, Time.timeScale, "the world waits");
            var written = new List<string>();
            map.Root.Query<UnityEngine.UIElements.Label>(className: "mark__name").ForEach(l => written.Add(l.text));
            CollectionAssert.Contains(written, "Kunnimanikkavu");
            CollectionAssert.Contains(written, "Your house");
            Assert.Greater(written.Count, 6, string.Join(", ", written));
            var sale = Idukki.World.House.All.Where(h => h.Price > 0).OrderBy(h => h.Price).First();
            map.Mark(sale.transform.position);
            Assert.Greater(WorldMap.Way.Count, 10, "a way by road");
            float straight = Vector3.Distance(_player.transform.position, sale.transform.position);
            float way = Idukki.World.Route.Length(WorldMap.Way);
            Assert.That(way, Is.InRange(straight * 0.8f, straight * 8f + 200f), "of a sensible length");
            for (int i = 1; i < WorldMap.Way.Count; i++)
            {
                Assert.Less(Vector3.Distance(WorldMap.Way[i - 1], WorldMap.Way[i]), 14f, "without jumps");
            }

            yield return Tap(Key.Escape);
            yield return Seconds(0.2f);
            Assert.IsFalse(map.Open, "Esc closes it");
            Assert.AreEqual(PauseMenu.Page.Closed, _menu.Current, "and nothing else opens");
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsNotNull(WorldMap.Goal);
            _vehicle.Teleport(sale.Parking.position, sale.Parking.rotation);
            yield return Seconds(2.5f);
            Assert.IsNull(WorldMap.Goal, "the mark goes once he is there");
        }

        [UnityTest]
        public IEnumerator EscapePausesTheWorldAndResumesIt()
        {
            yield return Tap(Key.Escape);
            Assert.AreEqual(PauseMenu.Page.Pause, _menu.Current);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsTrue(GameState.MenuOpen);
            Vector3 held = _vehicle.transform.position;
            Hold(Key.W);
            yield return Seconds(1f);
            Hold();
            Assert.Less(Vector3.Distance(held, _vehicle.transform.position), 0.05f, "nothing moves while paused");
            yield return Tap(Key.Escape);
            Assert.AreEqual(PauseMenu.Page.Closed, _menu.Current);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(GameState.MenuOpen);
        }

        // The owner's rule of 2026-12-30: a log sent in must say what the game ran on, what was on the screen and what happened.
        [UnityTest]
        public IEnumerator TheLogSaysWhatTheGameRunsOnWhatIsOnTheScreenAndWhatHappened()
        {
            string path = Idukki.Diagnostics.GameLog.FilePath;
            Assert.IsNotNull(path, "a log file for this run");
            Assert.IsNotNull(Idukki.Diagnostics.Diary.Instance, "and its keeper");
            yield return Tap(Key.Escape);
            yield return Seconds(0.3f);
            Idukki.Diagnostics.Diary.Instance.Everything();
            yield return Tap(Key.Escape);
            yield return Seconds(0.3f);
            string log;
            using (
                var file = new System.IO.FileStream(path, System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.ReadWrite)
            )
            using (var reader = new System.IO.StreamReader(file))
            {
                log = reader.ReadToEnd();
            }

            foreach (
                string said in new[]
                {
                    " start: game ",
                    " start: pc ",
                    " start: graphics ",
                    " screen: ",
                    " graphics: unity quality ",
                    " saved: graphics level ",
                    " pulse: ",
                    " menu: page Pause (was Closed)",
                    " menu: opened",
                    " menu: page Closed (was Pause)",
                    " menu: closed",
                    " ui: report (a menu opened)",
                    " ui: report (F8)",
                    " ui: document ",
                    "Label#speed",
                    "#page-pause",
                    "  hidden: ",
                    "  style sheets: ",
                }
            )
            {
                StringAssert.Contains(said, log, "the log says '" + said.Trim() + "'");
            }

            StringAssert.DoesNotContain("style sheets: NONE", log, "every screen has its styles");
            StringAssert.DoesNotContain("WITH ERRORS", log, "and they were read without errors");
            StringAssert.DoesNotContain("NO PANEL SETTINGS", log);
            StringAssert.DoesNotContain("theme NONE", log, "the panel has its theme");
        }

        [UnityTest]
        public IEnumerator AHardLandingHurts()
        {
            _vehicle.Teleport(_startPosition + Vector3.up * 9f, _startRotation);
            yield return Seconds(4f);
            Assert.Less(_health.Current, 95f, "a nine-metre drop must hurt");
            Assert.Greater(_health.Current, 0f, "but not kill");
        }

        [UnityTest]
        public IEnumerator GettingOutPutsThePlayerOnFootBesideTheVehicle()
        {
            yield return Tap(Key.F);
            yield return Seconds(1f);
            Assert.AreEqual(PlayerSession.Mode.OnFoot, _player.Current);
            Assert.IsNull(_player.Vehicle, "not driving");
            float apart = Vector3.Distance(_player.transform.position, _vehicle.transform.position);
            Assert.That(apart, Is.InRange(0.8f, 3f), "standing beside the vehicle");
            Assert.IsTrue(_player.GetComponent<PlayerWalker>().Grounded, "feet on the ground");
            Vector3 parked = _vehicle.transform.position;
            Hold(Key.W);
            yield return Seconds(1f);
            Hold();
            Assert.Less(Vector3.Distance(parked, _vehicle.transform.position), 0.3f, "the empty vehicle stays where it was left");
        }

        [UnityTest]
        public IEnumerator OnFootThePlayerWalksAndRunsAtAPersonsSpeed()
        {
            yield return Tap(Key.F);
            yield return Seconds(0.5f);
            Assert.AreEqual(PlayerSession.Mode.OnFoot, _player.Current);
            MunduUp();
            Vector3 from = _player.transform.position;
            Hold(Key.W);
            yield return Seconds(3f);
            float walked = Flat(_player.transform.position - from);
            from = _player.transform.position;
            Hold(Key.W, Key.LeftShift);
            yield return Seconds(3f);
            float ran = Flat(_player.transform.position - from);
            Hold();
            Assert.That(walked, Is.InRange(2.5f, 5.5f), "three seconds of walking, in metres");
            Assert.That(ran, Is.InRange(8f, 16f), "three seconds of running, in metres");
            Assert.AreEqual(PlayerHealth.Max, _health.Current, 0.01f, "walking about costs nothing");
        }

        [UnityTest]
        public IEnumerator ThePlayerCanGetBackInAndDriveAway()
        {
            yield return Tap(Key.F);
            yield return Seconds(0.5f);
            Assert.IsTrue(_player.CanGetIn, "the door is within reach");
            yield return Tap(Key.F);
            Assert.AreEqual(PlayerSession.Mode.Driving, _player.Current);
            Hold(Key.W);
            yield return Seconds(4f);
            Assert.Greater(_vehicle.SpeedKmh, 15f, "driving again");
        }

        /// <summary>
        /// A vehicle he has driven goes with him out of its square of the world. When that square is loaded again it must not bring the same vehicle a second
        /// time
        /// (two autos stood inside each other at the start, and on GitHub both blew up and were gone).
        /// </summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator AVehicleHeHasTakenIsThereOnlyOnceWhenHeComesBack()
        {
            Assert.IsNotNull(_auto, "an auto near the start");
            string name = _auto.name;
            int Count() => VehicleController.All.Count(v => v && v.name == name);
            Assert.AreEqual(1, Count());
            _player.GetInto(_auto);
            yield return Seconds(0.5f);
            _player.GetInto(_jeep);
            yield return Seconds(0.5f);
            var world = Idukki.World.WorldStreamer.Instance;
            // Far enough for the start's square to go: the nearest named place more than three kilometres off that has a square.
            var far = Object
                .FindObjectsByType<Idukki.World.WorldPlace>()
                .Where(w => world.Exists(w.transform.position) && Vector3.Distance(w.transform.position, _startPosition) > 3000f)
                .OrderBy(w => Vector3.Distance(w.transform.position, _startPosition))
                .FirstOrDefault();
            Assert.IsNotNull(far, "a place far away");
            // He hangs high over it, held still: what stands at that place (a house, a lake) is nothing to this test.
            Vector3 there = far.transform.position;
            Rigidbody body = _jeep.GetComponent<Rigidbody>();
            _jeep.Teleport(there + Vector3.up * 400f, Quaternion.identity);
            yield return Frame();
            body.isKinematic = true;
            for (int i = 0; i < 6000 && world.IsLoaded(_startPosition); i++)
            {
                yield return Frame();
            }

            Assert.IsFalse(world.IsLoaded(_startPosition), "the start's square has gone");
            yield return Settled();
            body.isKinematic = false;
            _jeep.Teleport(_startPosition + Vector3.up * 0.15f, _startRotation);
            yield return Settled();
            yield return Seconds(1f);
            Assert.IsTrue(_auto, "the auto he drove is still there");
            Assert.AreEqual(1, Count(), $"and it is the only {name}");
        }

        [UnityTest]
        public IEnumerator PeopleWalkTurnToThePlayerAndAnswerWhenSpokenTo()
        {
            Idukki.People.Person walker = null;
            Idukki.People.Person driver = null;
            // The walker nearest the start. He may still be in another square of the world, and going to him can send the start's square away with everybody in
            // it:
            // so the driver by the start is looked for only once the player is back there. (Taking "the first walker" and the driver together broke as soon as
            // another test changed the order the squares were loaded in.)
            foreach (Idukki.People.Person p in Idukki.People.Person.All)
            {
                if (
                    p.Walks
                    && (
                        !walker
                        || (p.transform.position - _startPosition).sqrMagnitude < (walker.transform.position - _startPosition).sqrMagnitude
                    )
                )
                {
                    walker = p;
                }
            }

            Assert.IsNotNull(walker, "somebody walking");
            // The walker is far away and not drawn; go and stand where he can be seen, then watch him cover ground.
            yield return Tap(Key.F);
            Assert.AreEqual(PlayerSession.Mode.OnFoot, _player.Current);
            var feet = _player.GetComponent<PlayerWalker>();
            var talk = _player.GetComponent<Idukki.People.Talk>();
            feet.Teleport(walker.transform.position + walker.transform.right * 9f + Vector3.up * 0.3f, 0f);
            yield return Seconds(1f);
            Vector3 was = walker.transform.position;
            yield return Seconds(7f);
            float covered = Vector3.Distance(was, walker.transform.position);
            Assert.That(covered, Is.InRange(3f, 12f), "he walks his beat at a walking pace");
            Assert.IsFalse(walker.Attending, "and takes no notice of somebody nine metres off");
            // Walk up to the auto driver: he turns, the HUD offers to talk, and he answers.
            feet.Teleport(_startPosition + Vector3.up * 0.3f, 0f);
            yield return Settled();
            foreach (Idukki.People.Person p in Idukki.People.Person.All)
            {
                if (p.Is == Idukki.People.Person.Role.AutoDriver && p.name.Contains("start"))
                {
                    driver = p;
                }
            }

            Assert.IsNotNull(driver, "the driver of the auto near the start");
            Vector3 front = driver.transform.position - driver.transform.right * 1.6f; // ahead of the auto, not inside it
            feet.Teleport(front + Vector3.up * 0.1f, Quaternion.LookRotation(driver.transform.position - front).eulerAngles.y);
            yield return Seconds(2f);
            Assert.IsTrue(driver.Attending, "he notices the player");
            Vector3 toPlayer = (_player.transform.position - driver.transform.position);
            toPlayer.y = 0f;
            Assert.Greater(Vector3.Dot(driver.transform.forward, toPlayer.normalized), 0.8f, "and turns to face him");
            Assert.AreSame(driver, talk.Near, "the player can speak to him");
            var hud = Object.FindAnyObjectByType<Hud>();
            StringAssert.Contains("Talk", hud.Root.Q<UnityEngine.UIElements.Label>("prompt").text);
            yield return Tap(Key.E);
            Assert.IsTrue(talk.Speaking, "he answers");
            Assert.IsNotEmpty(talk.Said);
            Assert.IsNotEmpty(talk.Means);
            string first = talk.Said;
            yield return Frame();
            Assert.AreEqual(
                Idukki.Core.Malayalam.Of(first),
                hud.Root.Q<UnityEngine.UIElements.Label>("said").text,
                "his words are on the screen"
            );
            talk.Speak(driver);
            Assert.AreNotEqual(first, talk.Said, "he does not say the same thing twice running");
            yield return Seconds(5f);
            Assert.IsFalse(talk.Speaking, "the subtitle goes after a few seconds");
        }

        [UnityTest]
        public IEnumerator BirdsAreSeenInTheSkyAndHeardInTheTrees()
        {
            var sky = Idukki.Nature.BirdLife.Instance;
            var song = Object.FindAnyObjectByType<Idukki.Audio.NatureSound>();
            Assert.IsNotNull(sky, "bird life");
            Assert.IsNotNull(song, "bird song");
            yield return Seconds(20f);
            Assert.GreaterOrEqual(sky.InTheAir, 3, "kites circling and at least one party crossing");
            Assert.GreaterOrEqual(song.CallsStarted, 1, "birds have called");
            Assert.IsNotEmpty(song.LastBird);
            Transform flapper = null;
            Vector3 was = Vector3.zero;
            bool soaring = false;
            foreach ((string kind, Transform body, Transform left, Transform right) in sky.Birds())
            {
                // Clear of the ground by 5 m, or by the least its own kind flies at: the kingfisher follows the water at 2.5 to 6 m (BirdFactory), and
                // one cruising at 4.14 m twice failed a build that was sound. A party that has just taken wing is asked for as much as it has climbed.
                float least = Mathf.Min(5f, sky.Kinds.First(k => k.Name == kind).HeightMin) * sky.Climbed(body) - 0.05f;
                Assert.Greater(body.position.y - Idukki.Nature.BirdLife.Ground(body.position), least, kind + " is clear of the ground");
                Assert.Less(Vector3.Distance(body.position, _vehicle.transform.position), 450f, kind + " is within sight");
                Assert.AreEqual(
                    Quaternion.Angle(Quaternion.identity, left.localRotation),
                    Quaternion.Angle(Quaternion.identity, right.localRotation),
                    0.5f,
                    kind + ": both wings do the same"
                );
                if (kind.Contains("kite") || kind.Contains("eagle"))
                {
                    soaring = true;
                }
                else if (!flapper)
                {
                    flapper = right;
                    was = body.position;
                }
            }
            Assert.IsTrue(soaring, "a kite or an eagle is up");
            Assert.IsNotNull(flapper, "a party of smaller birds is crossing");
            // Some kinds glide between bursts of wing-beats, so any of the small birds will do, and there is time for a glide to end.
            var folded = new Dictionary<Transform, Quaternion>();
            var from = new Dictionary<Transform, Vector3>();
            foreach ((string kind, Transform body, Transform _, Transform right) in sky.Birds())
            {
                if (!kind.Contains("kite") && !kind.Contains("eagle"))
                {
                    folded[right] = right.localRotation;
                    from[right] = body.position;
                }
            }

            float beat = 0f;
            float flown = 0f;
            for (int i = 0; i < 400 && beat <= 8f; i++)
            {
                yield return Frame();
                foreach (KeyValuePair<Transform, Quaternion> wing in folded)
                {
                    if (wing.Key)
                    {
                        beat = Mathf.Max(beat, Quaternion.Angle(wing.Value, wing.Key.localRotation));
                        flown = Mathf.Max(flown, Vector3.Distance(from[wing.Key], wing.Key.parent.position));
                    }
                }
            }
            Assert.Greater(beat, 8f, "their wings beat");
            yield return Seconds(0.8f);
            foreach (Transform wing in folded.Keys)
            {
                if (wing)
                {
                    flown = Mathf.Max(flown, Vector3.Distance(from[wing], wing.parent.position));
                }
            }

            Assert.Greater(flown, 1f, "and they fly");
        }

        [UnityTest]
        public IEnumerator ThePlayerCanTakeAnAutoRickshaw()
        {
            VehicleController auto = _auto;
            Assert.IsNotNull(auto, "an auto near the start");
            Assert.IsFalse(auto.Occupied);
            VehicleCabin cabin = auto.GetComponent<VehicleCabin>();
            yield return Seconds(1f);
            Assert.Greater(auto.transform.up.y, 0.97f, "it stands level on its three wheels");
            Assert.Less(auto.SpeedKmh, 1f, "and does not roll away");
            yield return Tap(Key.F);
            Assert.AreEqual(PlayerSession.Mode.OnFoot, _player.Current);
            _player
                .GetComponent<PlayerWalker>()
                .Teleport(
                    auto.transform.TransformPoint(new Vector3(cabin.DoorSide, -0.36f, cabin.SeatPoint.z)),
                    auto.transform.eulerAngles.y
                );
            yield return Seconds(0.3f);
            Assert.AreSame(auto, _player.Nearby, "standing beside the auto");
            Assert.IsTrue(_player.CanGetIn);
            yield return Tap(Key.F);
            Assert.AreSame(auto, _player.Vehicle, "at the auto's handlebar");
            Assert.IsTrue(auto.Occupied);
            Assert.IsFalse(_vehicle.Occupied, "the jeep is left empty");
            var body = Object.FindAnyObjectByType<PlayerBody>();
            var animator = body.GetComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            // It is parked at the edge of the road, where a blind straight run ends in the verge. Give it the jeep's place, and the road to itself.
            _vehicle.gameObject.SetActive(false);
            auto.Teleport(_startPosition + Vector3.up * 0.1f, _startRotation);
            yield return Seconds(1f);
            string log = "";
            Hold(Key.W);
            for (int i = 0; i < 14; i++)
            {
                yield return Seconds(0.5f);
                log += $"{auto.SpeedKmh:0}/{auto.Gear}/{auto.EngineRpm:0}/{auto.transform.position:0.0}/{auto.transform.eulerAngles.y:0} ";
            }
            Assert.That(
                auto.SpeedKmh,
                Is.InRange(18f, 70f),
                $"it pulls away and stays within what an auto can do (gear {auto.Gear}, {auto.EngineRpm:0} rpm, nose "
                    + $"{auto.transform.forward.y:+0.00;-0.00}, throttle {auto.Throttle01:0.0}; km/h, gear, rpm, place, heading every half "
                    + $"second: {log})"
            );
            Assert.Greater(auto.transform.up.y, 0.9f, "upright");
            Assert.Less(
                Vector3.Distance(animator.GetBoneTransform(HumanBodyBones.LeftHand).position, cabin.Steering.GripWorld(true)),
                0.15f,
                "left hand on its grip"
            );
            Assert.Less(
                Vector3.Distance(animator.GetBoneTransform(HumanBodyBones.RightHand).position, cabin.Steering.GripWorld(false)),
                0.15f,
                "right hand on its grip"
            );
            Assert.Less(
                Mathf.Abs(auto.transform.InverseTransformPoint(animator.GetBoneTransform(HumanBodyBones.Hips).position).x),
                0.12f,
                "the driver sits in the middle"
            );
            // Full lock at speed, on a wide level floor: beside the road he would meet the hillside before the auto could tip.
            GameObject floor = Platform(_startPosition + Vector3.up * 60f, new Vector3(260f, 1f, 260f));
            auto.Teleport(_startPosition + new Vector3(0f, 60.6f, -100f), Quaternion.identity);
            yield return Seconds(1f);
            Hold(Key.W);
            yield return Seconds(9f);
            float fast = auto.SpeedKmh;
            float lean = 1f;
            Hold(Key.W, Key.D);
            for (int i = 0; i < 200; i++)
            {
                yield return Frame();
                lean = Mathf.Min(lean, auto.transform.up.y);
            }
            Hold();
            Assert.Greater(fast, 25f, "it was going at a good speed");
            Assert.Greater(lean, 0.95f, $"full lock at {fast:0} km/h does not tip it over");
            Hold(Key.Space);
            yield return Seconds(4f);
            Hold();
            yield return Tap(Key.F);
            Assert.AreEqual(PlayerSession.Mode.OnFoot, _player.Current, "and the driver can step out again");
            Object.Destroy(floor);
            _player.GetComponent<PlayerWalker>().Teleport(_startPosition + Vector3.up * 0.3f, 0f);
        }

        [UnityTest]
        public IEnumerator NobodyGetsOutOfAMovingVehicleOrIntoAFarOne()
        {
            Hold(Key.W);
            yield return Seconds(3f);
            yield return Tap(Key.F);
            Assert.AreEqual(PlayerSession.Mode.Driving, _player.Current, "still at the wheel at speed");
            Hold(Key.Space);
            yield return Seconds(4f);
            Hold();
            yield return Tap(Key.F);
            Assert.AreEqual(PlayerSession.Mode.OnFoot, _player.Current);
            // No other vehicle may stand where he happens to walk to.
            var others = VehicleController
                .All.Where(v => v && v != _jeep && (v.transform.position - _jeep.transform.position).magnitude < 40f)
                .ToArray();
            foreach (var v in others)
            {
                v.gameObject.SetActive(false);
            }

            Hold(Key.S);
            yield return Seconds(4f);
            Hold();
            bool near = _player.CanGetIn;
            Vector3 to = _player.transform.position;
            yield return Tap(Key.F);
            bool got = _player.Current == PlayerSession.Mode.Driving;
            foreach (var v in others)
            {
                if (v)
                {
                    v.gameObject.SetActive(true);
                }
            }

            Assert.IsFalse(near, $"walked away from it, to {to}");
            Assert.IsFalse(got, "too far to get in");
        }

        [UnityTest]
        public IEnumerator AHighFallOnFootHurtsAndALowOneDoesNot()
        {
            yield return Tap(Key.F);
            yield return Seconds(0.5f);
            var walker = _player.GetComponent<PlayerWalker>();
            Vector3 ground = _player.transform.position;
            walker.Teleport(ground + Vector3.up * 1.2f, 0f);
            yield return Seconds(1.5f);
            Assert.AreEqual(PlayerHealth.Max, _health.Current, 0.01f, "a 1.2 m drop");
            walker.Teleport(ground + Vector3.up * 7f, 0f);
            yield return Seconds(2.5f);
            Assert.That(_health.Current, Is.InRange(20f, 80f), "a 7 m drop");
        }

        [UnityTest]
        public IEnumerator ThePlayersBodyKeepsHumanProportionsWhileWalking()
        {
            var body = Object.FindAnyObjectByType<PlayerBody>();
            Assert.IsNotNull(body, "the player's body");
            var animator = body.GetComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            yield return Tap(Key.F);
            yield return Seconds(0.5f);
            Hold(Key.W);
            yield return Seconds(2.5f);
            Vector3 At(HumanBodyBones bone) => animator.GetBoneTransform(bone).position;
            float feet = body.transform.position.y;
            Assert.That(
                Vector3.Distance(At(HumanBodyBones.LeftUpperArm), At(HumanBodyBones.LeftLowerArm)),
                Is.InRange(0.2f, 0.36f),
                "upper arm length"
            );
            Assert.That(
                Vector3.Distance(At(HumanBodyBones.LeftLowerArm), At(HumanBodyBones.LeftHand)),
                Is.InRange(0.18f, 0.33f),
                "forearm length"
            );
            Assert.That(
                Vector3.Distance(At(HumanBodyBones.LeftUpperLeg), At(HumanBodyBones.LeftLowerLeg)),
                Is.InRange(0.33f, 0.52f),
                "thigh length"
            );
            Assert.That(
                Vector3.Distance(At(HumanBodyBones.LeftHand), At(HumanBodyBones.LeftIndexDistal)),
                Is.InRange(0.08f, 0.2f),
                "hand to fingertip"
            );
            Assert.That(At(HumanBodyBones.Head).y - feet, Is.InRange(1.35f, 1.7f), "head above the feet");
            Assert.Less(
                At(HumanBodyBones.LeftHand).y,
                At(HumanBodyBones.LeftUpperArm).y - 0.25f,
                "arms hang by the sides, not out like wings"
            );
            Assert.Less(At(HumanBodyBones.RightHand).y, At(HumanBodyBones.RightUpperArm).y - 0.25f);
            Assert.That(
                Mathf.Min(At(HumanBodyBones.LeftFoot).y, At(HumanBodyBones.RightFoot).y) - feet,
                Is.InRange(-0.05f, 0.25f),
                "a foot on the ground"
            );
            Assert.Greater(animator.GetFloat("Speed"), 0.8f, "the walk animation follows the movement");
            Assert.IsFalse(body.SeatedAtTheWheel);
        }

        // ---- What a person can do on foot.

        IEnumerator OnFoot()
        {
            for (int i = 0; i < 4 && _player.Current == PlayerSession.Mode.Driving; i++)
            {
                yield return Tap(Key.F);
                yield return Seconds(0.5f);
            }
            Assert.AreEqual(PlayerSession.Mode.OnFoot, _player.Current);
            MunduUp();
        }

        /// <summary>Folded up already: he need not do it before he runs.</summary>
        static void MunduUp()
        {
            var worn = Object.FindAnyObjectByType<PlayerBody>().GetComponent<Idukki.People.Mundu>();
            if (worn)
            {
                worn.Wear(true);
            }
        }

        static GameObject Platform(Vector3 at, Vector3 size)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.transform.localScale = size;
            g.transform.position = at - Vector3.up * (size.y * 0.5f);
            Physics.SyncTransforms();
            return g;
        }

        [UnityTest]
        public IEnumerator ThePlayerJumpsClimbsAWallAndVaultsARailing()
        {
            yield return OnFoot();
            var walker = _player.GetComponent<PlayerWalker>();
            Vector3 high = _startPosition + Vector3.up * 60f;
            GameObject floor = Platform(high, new Vector3(30f, 1f, 30f));
            GameObject wall = Platform(high + new Vector3(0f, 1.5f, 4f), new Vector3(4f, 1.5f, 3f));
            GameObject rail = Platform(high + new Vector3(8f, 0.95f, 4f), new Vector3(4f, 0.95f, 0.24f));
            walker.Teleport(high + Vector3.up * 0.1f, 0f);
            yield return Seconds(0.5f);
            float ground = _player.transform.position.y;
            float top = ground;
            Press(Key.Space);
            for (int i = 0; i < 45; i++)
            {
                yield return Frame();
                top = Mathf.Max(top, _player.transform.position.y);
            }
            Assert.That(top - ground, Is.InRange(0.3f, 0.6f), "a standing jump, in metres");
            Hold();
            Assert.AreEqual(Doing.Walking, walker.Now, "back on his feet");
            // Up on a wall as high as his chest.
            walker.Teleport(high + new Vector3(0f, 0.1f, 1.9f), 0f);
            yield return Seconds(0.4f);
            Press(Key.Space);
            yield return Frame();
            yield return Frame();
            Assert.AreEqual(Doing.Climbing, walker.Now, "the jump key climbs when there is something to climb");
            Hold();
            yield return Seconds(1.6f);
            Assert.That(_player.transform.position.y - high.y, Is.InRange(1.4f, 1.65f), "standing on top of the wall");
            Assert.IsTrue(walker.Grounded);
            // Over a railing, and down on the other side.
            walker.Teleport(high + new Vector3(8f, 0.1f, 3.2f), 0f);
            yield return Seconds(0.4f);
            Press(Key.Space);
            yield return Seconds(1.8f);
            Hold();
            Assert.Greater(_player.transform.position.z, high.z + 4.2f, "over the railing");
            Assert.That(_player.transform.position.y - high.y, Is.InRange(-0.1f, 0.2f), "and down on the far side");
            Assert.AreEqual(PlayerHealth.Max, _health.Current, 0.01f);
            Object.Destroy(floor);
            Object.Destroy(wall);
            Object.Destroy(rail);
            walker.Teleport(_startPosition + Vector3.up * 0.3f, 0f);
            yield return Seconds(0.5f);
        }

        [UnityTest]
        public IEnumerator HeFlipsRollsSlidesLeapsAndRunsAlongAWall()
        {
            yield return OnFoot();
            MunduUp();
            var walker = _player.GetComponent<PlayerWalker>();
            Vector3 high = _startPosition + Vector3.up * 60f;
            GameObject floor = Platform(high, new Vector3(60f, 1f, 60f));
            Press();
            walker.Teleport(high + new Vector3(0f, 0.1f, -20f), 0f);
            yield return Seconds(0.4f);
            // A flip: up, a second push in the air, once round, and on his feet unhurt.
            yield return Tap(Key.Space);
            yield return Seconds(0.24f);
            yield return Tap(Key.Space);
            float round = 0f;
            float top = 0f;
            bool flipped = false;
            for (int i = 0; i < 80; i++)
            {
                yield return Frame();
                flipped |= walker.Now == Doing.Flipping;
                round = Mathf.Max(round, Mathf.Abs(walker.Spin));
                top = Mathf.Max(top, _player.transform.position.y - high.y);
            }
            Assert.IsTrue(flipped, "he flips");
            Assert.Greater(round, 300f, "right round");
            Assert.That(top, Is.InRange(0.8f, 1.8f), "higher than a jump, but no superman");
            Assert.AreEqual(Doing.Walking, walker.Now);
            Assert.AreEqual(0f, walker.Spin, 0.01f);
            Assert.AreEqual(PlayerHealth.Max, _health.Current, 0.01f);
            // A roll from standing; a slide at a run, low enough to pass under a beam a metre up.
            walker.Teleport(high + new Vector3(0f, 0.1f, -20f), 0f);
            yield return Seconds(0.3f);
            yield return Tap(Key.LeftCtrl);
            Assert.AreEqual(Doing.Rolling, walker.Now, "rolls");
            yield return Seconds(1.2f);
            GameObject beam = Platform(high + new Vector3(0f, 1.6f, -9f), new Vector3(4f, 0.4f, 0.4f));
            walker.Teleport(high + new Vector3(0f, 0.1f, -16f), 0f);
            yield return Seconds(0.3f);
            Hold(Key.W, Key.LeftShift);
            while (_player.transform.position.z < high.z - 11.4f)
            {
                yield return Frame();
            }

            Hold(Key.W, Key.LeftShift, Key.LeftCtrl);
            yield return Frame();
            yield return Frame();
            Assert.AreEqual(Doing.Sliding, walker.Now, "slides");
            Hold();
            yield return Seconds(1.4f);
            Assert.Greater(_player.transform.position.z, high.z - 8.6f, "under the beam and through");
            Assert.AreEqual(Doing.Walking, walker.Now, "up again");
            // Along a wall: at a run, a jump beside it, and he is carried on by it longer than the jump alone would last.
            GameObject wall = Platform(high + new Vector3(0.95f, 4f, 0f), new Vector3(0.3f, 4f, 40f));
            walker.Teleport(high + new Vector3(0.3f, 0.1f, -16f), 0f);
            yield return Seconds(0.3f);
            Hold(Key.W, Key.LeftShift);
            yield return Seconds(1.2f);
            Hold(Key.W, Key.LeftShift, Key.Space);
            yield return Frame();
            yield return Frame();
            Hold(Key.W, Key.LeftShift);
            bool onWall = false;
            float air = 0f;
            for (int i = 0; i < 90; i++)
            {
                yield return Frame();
                onWall |= walker.Now == Doing.WallRunning;
                if (!walker.Grounded)
                {
                    air += 0.02f;
                }
            }
            Hold();
            Assert.IsTrue(onWall, "runs along the wall");
            Assert.That(air, Is.InRange(0.8f, 1.9f), "a few steps, no more");
            yield return Seconds(0.6f);
            Assert.AreEqual(Doing.Walking, walker.Now);
            Object.Destroy(floor);
            Object.Destroy(wall);
            Object.Destroy(beam);
            walker.Teleport(_startPosition + Vector3.up * 0.3f, 0f);
        }

        /// <summary>Held, the whirl stays open whatever came before it: from rest, or out of a stroke broken into at any moment.</summary>
        [UnityTest]
        public IEnumerator TheWhirlOpensFromEveryStart()
        {
            yield return OnFoot();
            Object.FindAnyObjectByType<PlayerBody>().GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var walker = _player.GetComponent<PlayerWalker>();
            var urumi = Idukki.Combat.Urumi.Instance;
            Mouse mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
            Vector3 high = _startPosition + Vector3.up * 60f;
            GameObject floor = Platform(high, new Vector3(30f, 1f, 30f));
            void Button(bool down) =>
                InputSystem.QueueStateEvent(
                    mouse,
                    down ? new MouseState().WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left) : new MouseState()
                );
            string told = "";
            bool good = true;
            walker.Teleport(high + Vector3.up * 0.1f, 0f);
            yield return Seconds(0.6f);
            if (!urumi.Drawn)
            {
                yield return Tap(Key.Q);
            }

            for (int start = 0; start < 9; start++)
            {
                walker.Teleport(high + Vector3.up * 0.1f, start * 80f);
                yield return Seconds(0.15f + start * 0.13f);
                for (int k = 0; k < start % 3; k++)
                {
                    Button(true);
                    yield return Frame();
                    yield return Frame();
                    Button(false);
                    for (int i = 0; i < 6 + start * 2; i++)
                    {
                        yield return Frame();
                    }
                }
                Button(true);
                float open = 0f;
                int seen = 0;
                for (int i = 0; i < 260; i++)
                {
                    yield return Frame();
                    if (urumi.Striking == 3 && i > 110)
                    {
                        open += urumi.FurthestTip;
                        seen++;
                    }
                }
                Button(false);
                yield return Frame();
                yield return Frame();
                float mean = seen > 0 ? open / seen : 0f;
                told += $"{mean:0.00} ";
                good &= seen > 60 && mean > 1.12f;
            }
            Debug.Log("IDUKKI_WHIRLS " + told);
            yield return Tap(Key.Q);
            Object.Destroy(floor);
            walker.Teleport(_startPosition + Vector3.up * 0.3f, 0f);
            yield return Seconds(0.3f);
            Assert.IsTrue(good, "metres from the hand to the tip, on average, for each start: " + told);
        }

        /// <summary>Put down somewhere facing a given way, his body faces that way at once, whichever way he stood before.</summary>
        [UnityTest]
        public IEnumerator SetDownSomewhereHeFacesTheWayHeIsSetDown()
        {
            yield return OnFoot();
            var walker = _player.GetComponent<PlayerWalker>();
            Transform body = Object.FindAnyObjectByType<PlayerBody>().transform;
            Vector3 at = _startPosition + Vector3.up * 0.2f;
            foreach (float way in new[] { 0f, 170f, -60f })
            {
                walker.Teleport(at, way);
                yield return Seconds(0.2f);
                Assert.Less(
                    Mathf.Abs(Mathf.DeltaAngle(body.eulerAngles.y, way)),
                    2f,
                    $"set down facing {way}, he faces {body.eulerAngles.y:0}"
                );
            }
        }

        [UnityTest]
        public IEnumerator TheUrumiCutsMenAndTakesAHeadButNeverHarmsAChild()
        {
            yield return OnFoot();
            // the test's own camera shows nothing, and an unseen body is not posed
            Object.FindAnyObjectByType<PlayerBody>().GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var walker = _player.GetComponent<PlayerWalker>();
            var urumi = Idukki.Combat.Urumi.Instance;
            Assert.IsNotNull(urumi);
            Mouse mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
            Vector3 high = _startPosition + Vector3.up * 60f;
            GameObject floor = Platform(high, new Vector3(30f, 1f, 30f));
            walker.Teleport(high + Vector3.up * 0.1f, 0f);
            yield return Seconds(0.4f);
            // the player's own model in khaki; the ten others go through the same code
            Idukki.People.Person model = Idukki.People.Person.All.First(p => !p.IsChild && p.Is == Idukki.People.Person.Role.AutoDriver);
            Idukki.People.Person Stand(string name, Vector3 at, bool child)
            {
                var p = Object.Instantiate(model, high + at, Quaternion.Euler(0f, 180f, 0f));
                p.name = name;
                p.GetComponent<Animator>().enabled = true;
                foreach (Renderer r in p.GetComponentsInChildren<Renderer>())
                {
                    r.enabled = true;
                }

                p.Configure(Idukki.People.Person.Role.Bystander, 0, false, Vector3.zero, 1.5f);
                if (child)
                {
                    p.SetChild();
                }

                return p;
            }
            var man = Stand("Man", new Vector3(0.2f, 0f, 1.7f), false);
            var boy = Stand("Child", new Vector3(-0.6f, 0f, 1.5f), true);
            yield return Seconds(0.3f);
            Physics.SyncTransforms();
            IEnumerator Strike()
            {
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left));
                yield return Frame();
                yield return Frame();
                InputSystem.QueueStateEvent(mouse, new MouseState());
                yield return Frame();
            }
            Assert.IsFalse(urumi.Drawn);
            yield return Seconds(0.6f);
            Assert.IsNull(GameObject.Find("Urumi Belt"), "put away, it is not seen on him");
            Look("urumi_away", high + new Vector3(0.9f, 1.35f, -1.1f), high + new Vector3(0f, 1.0f, 0f));
            yield return Strike();
            Assert.AreEqual(-1, urumi.Striking, "nothing to strike with");
            yield return Tap(Key.Q);
            Assert.IsTrue(urumi.Drawn, "drawn");
            yield return Seconds(0.5f);
            var cut = new HashSet<Idukki.People.Person>();
            System.Action<Idukki.People.Person, bool> note = (p, _) => cut.Add(p);
            Idukki.Combat.Urumi.Cut += note;
            yield return Strike();
            Assert.AreEqual(0, urumi.Striking, "the first stroke");
            float reach = 0f;
            for (int i = 0; i < 30; i++)
            {
                yield return Frame();
                reach = Mathf.Max(reach, urumi.FurthestTip);
            }
            Assert.That(reach, Is.InRange(1.3f, 1.85f), "the blade flies out to its length and no further");
            Assert.IsTrue(cut.Contains(man), "the steel reaches him");
            Assert.IsFalse(man.Dead, "wounded, not dead");
            var second = Stand("Second", new Vector3(0.1f, 0f, 1.6f), false);
            var behind = Stand("Behind", new Vector3(0f, 0f, -1.6f), false);
            yield return Frame();
            while (urumi.Striking >= 0)
            {
                yield return Frame();
            }

            yield return Strike();
            Assert.AreEqual(1, urumi.Striking, "the second follows on");
            while (urumi.Striking >= 0)
            {
                yield return Frame();
            }

            Assert.IsFalse(behind.Dead, "the second does not reach behind him");
            Object.Destroy(behind.gameObject);
            // A fresh man, because the first ran for his life as soon as he saw somebody cut.
            Object.Destroy(second.gameObject);
            yield return Frame(); // cut once more he would frighten the one behind, who then ran out of reach on one run in some
            behind = Stand("Fresh", new Vector3(0f, 0f, -1.6f), false);
            yield return Frame();
            Physics.SyncTransforms();
            yield return Strike();
            Assert.AreEqual(2, urumi.Striking, "the third turns all the way round");
            while (urumi.Striking >= 0)
            {
                yield return Frame();
            }

            yield return Frame();
            Assert.IsTrue(behind.Dead, "it reaches behind him");
            Assert.IsNotNull(GameObject.Find("Severed Head"), "and takes the head");
            Assert.Greater(
                GameObject
                    .Find("Severed Head")
                    .GetComponentsInChildren<MeshFilter>()
                    .Where(m => m.name != "Cut")
                    .Sum(m => m.sharedMesh.vertexCount),
                500,
                "a whole head"
            );
            Assert.IsFalse(boy.Dead, "the child is not touched");
            Assert.IsTrue(Idukki.People.Person.All.Contains(boy));
            // Held down, it is kept going in a figure of eight, open and clear of his own body, until the button is let go.
            yield return Seconds(1.6f);
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left));
            float open = 0f;
            int seen = 0;
            for (int i = 0; i < 150; i++)
            {
                yield return Frame();
                if (urumi.Striking == 3 && i > 90)
                {
                    open += urumi.FurthestTip;
                    seen++;
                }
            }
            Assert.Greater(seen, 30, "held, it whirls");
            Assert.Greater(open / seen, 1.05f, "and the blade stays open, though the child stands in its way and it slides off him");
            Look("urumi_whirl", high + new Vector3(1.6f, 1.7f, 3.6f), high + new Vector3(0f, 1.1f, 0f));
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return Frame();
            yield return Frame();
            Assert.AreEqual(-1, urumi.Striking, "let go");
            Assert.IsFalse(boy.Dead, "nor by the whirl");
            Idukki.Combat.Urumi.Cut -= note;
            Assert.IsFalse(cut.Contains(boy));
            yield return Seconds(1.2f);
            {
                Transform hand = Object
                    .FindAnyObjectByType<PlayerBody>()
                    .GetComponent<Animator>()
                    .GetBoneTransform(HumanBodyBones.RightHand);
                yield return ShowMe(
                    "urumi_hand",
                    hand.position + _player.transform.right * 0.55f + _player.transform.forward * 0.35f + Vector3.up * 0.1f,
                    hand.position
                );
            }
            Look("urumi", high + new Vector3(3.2f, 1.9f, 1.2f), high + new Vector3(0f, 0.7f, -0.6f));
            yield return Strike();
            yield return Seconds(0.2f);
            Look("urumi_stroke", high + new Vector3(1.4f, 1.8f, 3.4f), high + new Vector3(0f, 1f, 0f));
            while (urumi.Striking >= 0)
            {
                yield return Frame();
            }

            yield return Tap(Key.Q);
            Assert.IsFalse(urumi.Drawn, "put away");
            foreach (var p in new[] { man, boy, second, behind })
            {
                if (p)
                {
                    Object.Destroy(p.gameObject);
                }
            }

            foreach (
                GameObject g in Object
                    .FindObjectsByType<Transform>()
                    .Where(t => t.name is "Severed Head" or "Blood Stain")
                    .Select(t => t.gameObject)
                    .ToArray()
            )
            {
                Object.Destroy(g);
            }

            Object.Destroy(floor);
            walker.Teleport(_startPosition + Vector3.up * 0.3f, 0f);
        }

        /// <summary>The map shows the important places, says nothing of the plantation and has no way to jump to a place: one marks it and goes there. The
        /// plantation stands in the forest, far from any road.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator TheMapShowsThePlacesJumpsNowhereAndKeepsTheSecret()
        {
            WorldMap map = WorldMap.Instance;
            var go = SetHimDown.Make();
            var names = Object.FindAnyObjectByType<Idukki.World.MapNames>().Entries;
            yield return OnFoot();
            yield return Tap(Key.M);
            yield return Seconds(0.3f);
            var written = new List<string>();
            map.Root.Query<UnityEngine.UIElements.VisualElement>(className: "mark--important")
                .ForEach(m => written.Add(m.Q<UnityEngine.UIElements.Label>().text));
            foreach (string place in new[] { "Kunnimanikkavu", "Mazhavilchattam", "Kattumadam", "Off-road track" })
            {
                CollectionAssert.Contains(written, place);
            }

            Assert.IsFalse(
                map.Root.Query<UnityEngine.UIElements.Label>(className: "mark__name")
                    .ToList()
                    .Any(l => l.text.Contains("plantation", System.StringComparison.CurrentCultureIgnoreCase)),
                "the map keeps the secret"
            );
            Assert.IsNull(map.Root.Q(className: "check"), "no panel to jump from");
            yield return ScreenLook(map.GetComponent<UnityEngine.UIElements.UIDocument>(), "large_map");
            IEnumerator Go(Vector3 at)
            {
                go.Go(at);
                yield return null;
                for (int i = 0; i < 4000 && go.Going; i++)
                {
                    yield return null;
                }

                Assert.IsFalse(go.Going, "he arrives");
                Assert.IsFalse(map.Open);
                yield return Seconds(1.5f);
                Assert.AreEqual(1f, Time.timeScale);
            }
            float Off(Vector3 at) =>
                Vector2.Distance(new Vector2(_player.transform.position.x, _player.transform.position.z), new Vector2(at.x, at.z));
            var secret = names.First(e => e.What == Idukki.World.MapNames.Kind.Hidden);
            var field = new Vector3(secret.At.x, 0f, secret.At.y);
            yield return Go(field);
            Assert.Less(Off(field), 12f);
            Assert.AreEqual(
                Doing.Walking,
                _player.GetComponent<PlayerWalker>().Now,
                $"at {_player.transform.position}, terrain "
                    + $"{Terrain.activeTerrains.Select(t => t.SampleHeight(_player.transform.position) + t.transform.position.y).Max():0.0}"
            );
            float health = _health.Current;
            int plants = 0;
            foreach (Terrain t in Terrain.activeTerrains)
            {
                TerrainData d = t.terrainData;
                foreach (TreeInstance p in d.treeInstances)
                {
                    if (
                        d.treePrototypes[p.prototypeIndex].prefab.name.Contains("Cannabis")
                        && (Vector3.Scale(p.position, d.size) + t.transform.position - _player.transform.position).magnitude < 60f
                    )
                    {
                        plants++;
                    }
                }
            }
            Assert.Greater(plants, 200, "the plants stand there");
            foreach (var roads in Object.FindObjectsByType<Idukki.World.RoadSamples>())
            {
                foreach (Vector3 p in roads.Points)
                {
                    Assert.Greater(Vector2.Distance(new Vector2(p.x, p.z), secret.At), 180f, "no road goes near it");
                }
            }

            Vector3 he = _player.transform.position;
            yield return ShowMe("plantation", he + new Vector3(0f, 2.2f, -3f), he + new Vector3(0f, 1.0f, 8f));
            Transform camp = GameObject.Find("Hidden Plantation").transform;
            yield return ShowMe("plantation_camp", camp.position + new Vector3(3.6f, 1.9f, 4.2f), camp.position + Vector3.up * 0.7f);
            // A house: he stands beside it, not on it. In the jeep: the jeep comes too. Any other spot: just there.
            var house = Idukki.World.House.All.First(h => h.Price == 0);
            yield return Go(house.transform.position);
            Assert.Less(Off(house.transform.position), 22f);
            Assert.Less(_player.transform.position.y - house.Parking.position.y, 2.0f, "not on the roof");
            _player.GetInto(_vehicle);
            Vector3 road = _startPosition;
            yield return Go(road);
            yield return Seconds(1f);
            Assert.AreEqual(PlayerSession.Mode.Driving, _player.Current);
            Assert.Less(Vector3.Distance(_vehicle.transform.position, road), 8f);
            Assert.Greater(_vehicle.transform.up.y, 0.9f);
            Assert.AreEqual(health, _health.Current, 0.5f, "unhurt");
        }

        // A screen of the game as a picture: Builds/Previews/look_[what].png.
        static IEnumerator ScreenLook(UnityEngine.UIElements.UIDocument screen, string what)
        {
            var target = new RenderTexture(1920, 1080, 24);
            var panel = screen.panelSettings;
            RenderTexture had = panel.targetTexture;
            panel.targetTexture = target;
            for (int i = 0; i < 6; i++)
            {
                yield return null;
            }

            RenderTexture.active = target;
            var shot = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            shot.Apply();
            RenderTexture.active = null;
            panel.targetTexture = had;
            string dir = System.IO.Path.Combine("Builds", "Previews");
            System.IO.Directory.CreateDirectory(dir);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "look_" + what + ".png"), shot.EncodeToPNG());
            Object.DestroyImmediate(shot);
            target.Release();
            yield return null;
        }

        /// <summary>Every open shop round the start has somebody in it behind the counter, one can walk up to the counter from the road, and what is sold is
        /// paid for and does him good.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator HeBuysTeaAtAShopAndThereIsSomebodyInEveryOne()
        {
            yield return OnFoot();
            var walker = _player.GetComponent<PlayerWalker>();
            walker.Teleport(_startPosition + Vector3.up * 0.3f, 0f);
            yield return Settled();
            var life = _player.GetComponent<HomeLife>();
            var shops = Idukki.World.Shop.All.OrderBy(s => Vector3.Distance(s.transform.position, _startPosition)).ToArray();
            Assert.GreaterOrEqual(shops.Length, 4, "open shops near the start");
            var said = new List<string>();
            Assert.GreaterOrEqual(
                shops.Take(12).Select(s => s.Trade).Distinct().Count(),
                Mathf.Min(6, shops.Length - 1),
                "they differ: " + string.Join(", ", shops.Take(12).Select(s => s.Trade))
            );
            foreach (var s in shops)
            {
                if (!Idukki.People.Person.All.Any(p => (p.transform.position - s.Keeper.position).sqrMagnitude < 0.6f))
                {
                    said.Add($"nobody in {s.Trade} at {s.transform.position:0}");
                }
            }

            int walked = 0;
            string blocked = "";
            var selling = shops.Where(x => x.Sells.Length > 0).Take(4).ToArray();
            foreach (var s in selling)
            {
                Vector3 road = s.Stand.position - s.Stand.forward * 3.2f;
                walker.Teleport(road + Vector3.up * 1f, s.Stand.eulerAngles.y);
                yield return Seconds(0.8f);
                walker.WalkTo(s.Stand.position);
                yield return Seconds(3.5f);
                Vector3 off = _player.transform.position - s.Stand.position;
                if (new Vector2(off.x, off.z).magnitude < 0.8f && Mathf.Abs(off.y) < 0.4f)
                {
                    walked++;
                }
                else
                {
                    blocked += $"{s.Trade} at {s.transform.position:0}: he is {off} from the counter; ";
                }
            }
            var tea = shops.First(s => s.Trade == "Tea shop");
            _health.Restore();
            _health.Damage(50f);
            walker.Teleport(tea.Stand.position + Vector3.up * 0.1f, tea.Stand.eulerAngles.y);
            yield return Seconds(1.2f);
            yield return ShowMe(
                "tea_shop",
                tea.transform.TransformPoint(new Vector3(-0.9f, 1.75f, 3.6f)),
                tea.transform.TransformPoint(new Vector3(0.2f, 1.05f, -0.8f))
            );
            StringAssert.Contains("Tea", life.Offer);
            int had = Idukki.Core.SaveGame.Current.Money;
            float felt = _health.Current;
            yield return Tap(Key.E);
            Assert.AreEqual(had - tea.Price, Idukki.Core.SaveGame.Current.Money, "paid");
            Assert.Greater(_health.Current, felt + 15f, "and it did him good");
            Assert.AreEqual(tea.Thanks.said, _player.GetComponent<Idukki.People.Talk>().Said);
            Assert.IsEmpty(said, string.Join("; ", said));
            Assert.AreEqual(selling.Length, walked, blocked);
        }

        /// <summary>The graphics level holds for squares of the world that arrive after it was chosen (they did not get it once, and Extra Low drew trees to
        /// five kilometres).</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator TheGraphicsLevelReachesSquaresThatComeLater()
        {
            var levels = Idukki.Rendering.QualityLevels.Instance;
            Assert.IsTrue(levels, "the levels are at work");
            int before = (int)levels.Current;
            int saved = PlayerPrefs.GetInt("Idukki.Quality", -1);
            var world = Idukki.World.WorldStreamer.Instance;
            void All(string when)
            {
                Terrain[] all = Terrain.activeTerrains;
                Assert.IsNotEmpty(all);
                foreach (Terrain t in all)
                {
                    Assert.AreEqual(0f, t.detailObjectDistance, $"grass is off on {t.name}, {when}");
                    Assert.LessOrEqual(t.treeDistance, 1200f, $"trees on {t.name}, {when}");
                }
            }
            try
            {
                levels.Choose(0);
                yield return Seconds(0.2f);
                All("here");
                var far = Object
                    .FindObjectsByType<Idukki.World.WorldPlace>()
                    .Where(w => world.Exists(w.transform.position) && !world.IsLoaded(w.transform.position))
                    .OrderBy(w => Vector3.Distance(w.transform.position, _startPosition))
                    .First();
                Rigidbody body = _jeep.GetComponent<Rigidbody>();
                _jeep.Teleport(far.transform.position + Vector3.up * 400f, Quaternion.identity);
                yield return Frame();
                body.isKinematic = true;
                yield return Settled();
                Assert.IsTrue(world.IsLoaded(far.transform.position));
                yield return Seconds(0.2f);
                All("in another square");
                body.isKinematic = false;
            }
            finally
            {
                levels.Choose(before);
                if (saved < 0)
                {
                    PlayerPrefs.DeleteKey("Idukki.Quality");
                }
            } // the tests after this one count on the level they started with
        }

        /// <summary>He stands; the player turns the mouse. The view goes round to his face and he does not turn away from it. As soon as he walks he goes the
        /// way that is looked.</summary>
        [UnityTest]
        public IEnumerator StandingStillHeLetsTheViewGoRoundToHisFace()
        {
            yield return OnFoot();
            yield return Seconds(0.5f);
            var body = Object.FindAnyObjectByType<PlayerBody>().transform;
            Mouse mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
            float stood = body.eulerAngles.y;
            float view = _player.transform.eulerAngles.y;
            _ = body.position;
            for (int i = 0; i < 400 && Mathf.Abs(Mathf.DeltaAngle(view, _player.transform.eulerAngles.y)) < 172f; i++)
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { delta = new Vector2(14f, 0f) });
                yield return Frame();
                Assert.Less(Mathf.Abs(Mathf.DeltaAngle(stood, body.eulerAngles.y)), 3f, "he stays as he stands");
            }
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return Seconds(1.5f);
            Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(view, _player.transform.eulerAngles.y)), 165f, "the view went round");
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(stood, body.eulerAngles.y)), 3f, "and he still stands as he stood");
            Vector3 eye = Camera.main.transform.position - body.position;
            eye.y = 0f;
            Assert.Greater(Vector3.Dot(eye.normalized, body.forward), 0.9f, "the camera is before him");
            yield return ShowMe("his_face", Camera.main.transform.position, body.position + Vector3.up * 1.45f);
            Hold(Key.W);
            yield return Seconds(1.2f);
            Hold();
            Assert.Less(
                Mathf.Abs(Mathf.DeltaAngle(_player.transform.eulerAngles.y, body.eulerAngles.y)),
                25f,
                "walking, he turns to where he goes"
            );
        }

        [UnityTest]
        public IEnumerator AHardLandingAtARunIsRolledOut()
        {
            yield return OnFoot();
            MunduUp();
            var walker = _player.GetComponent<PlayerWalker>();
            Vector3 high = _startPosition + Vector3.up * 60f;
            GameObject step = Platform(high + Vector3.up * 3.2f, new Vector3(4f, 1f, 8f));
            GameObject floor = Platform(high, new Vector3(20f, 1f, 60f));
            walker.Teleport(high + new Vector3(0f, 3.3f, -2f), 0f);
            yield return Seconds(0.4f);
            Hold(Key.W, Key.LeftShift);
            bool fell = false;
            bool rolled = false;
            for (int i = 0; i < 180; i++)
            {
                yield return Frame();
                fell |= walker.Now == Doing.Falling;
                rolled |= walker.Now == Doing.Rolling;
            }
            Hold();
            Assert.IsTrue(fell, "he fell");
            Assert.IsTrue(rolled, "and rolled as he landed");
            Assert.That(_health.Current, Is.InRange(80f, 99.9f), "a 3 m drop rolled out hurts a little");
            Assert.AreEqual(Doing.Walking, walker.Now, "up and running again");
            _health.Restore();
            Object.Destroy(step);
            Object.Destroy(floor);
            walker.Teleport(_startPosition + Vector3.up * 0.3f, 0f);
            yield return Seconds(0.5f);
        }

        [UnityTest]
        public IEnumerator OverABridgeParapetIsDownIntoTheRiverAndHeSwimsOut()
        {
            yield return OnFoot();
            yield return SetDown(RiverBridge());
            var walker = _player.GetComponent<PlayerWalker>();
            Vector4[] p = Idukki.World.WaterMap.All.Where(m => m.name == "Water").SelectMany(m => m.Points).ToArray();
            Assert.IsNotEmpty(p, "the world knows where its water is");
            // Every river bridge of the map: from the middle of the deck, over the wall on one side.
            int tried = 0;
            foreach (MeshCollider bridge in Object.FindObjectsByType<MeshCollider>())
            {
                if (!bridge.name.StartsWith("Bridge ", StringComparison.Ordinal))
                {
                    continue;
                }

                Vector3 mid = bridge.bounds.center;
                Vector4 nearest = default;
                float best = 1e9f;
                int at = 0;
                for (int i = 0; i < p.Length; i++)
                {
                    float d = (p[i].x - mid.x) * (p[i].x - mid.x) + (p[i].z - mid.z) * (p[i].z - mid.z);
                    if (d < best)
                    {
                        best = d;
                        nearest = p[i];
                        at = i;
                    }
                }
                Vector4 other = p[Mathf.Min(p.Length - 1, at + 1)];
                if ((other - nearest).magnitude > 6f)
                {
                    other = p[at - 1];
                }

                // the river runs across the road: downstream is over the side
                Vector3 flow = new Vector3(other.x - nearest.x, 0f, other.z - nearest.z).normalized;
                if (
                    !Physics.Raycast(
                        new Vector3(nearest.x, bridge.bounds.max.y + 3f, nearest.z),
                        Vector3.down,
                        out RaycastHit deck,
                        8f,
                        ~0,
                        QueryTriggerInteraction.Ignore
                    )
                    || deck.point.y < nearest.y + 1.5f
                )
                {
                    continue;
                }

                tried++;
                walker.Teleport(deck.point + Vector3.up * 0.1f, Quaternion.LookRotation(flow).eulerAngles.y);
                yield return Seconds(0.4f);
                float wall = -1f;
                Hold(Key.W);
                for (int i = 0; i < 240 && walker.Now != Doing.Climbing; i++)
                {
                    yield return Frame();
                    if (walker.FindClimb(flow, out _, out _, out wall))
                    {
                        Press(Key.Space, Key.W);
                    }
                }
                Assert.AreEqual(Doing.Climbing, walker.Now, bridge.name + ": he can get over the wall");
                Assert.That(walker.ClimbHeight, Is.InRange(0.8f, 1.2f), bridge.name + ": the wall is hip high");
                Hold();
                bool swam = false;
                for (int i = 0; i < 240 && !swam; i++)
                {
                    yield return Frame();
                    swam = walker.Now == Doing.Swimming;
                }
                Assert.IsTrue(
                    swam,
                    bridge.name
                        + ": he is in the river, swimming (depth "
                        + walker.WaterDepth.ToString("0.0", CultureInfo.InvariantCulture)
                        + " m)"
                );
                Assert.AreEqual(PlayerHealth.Max, _health.Current, 0.01f, "the water broke his fall");
                yield return Seconds(6f);
                Assert.That(walker.WaterDepth, Is.InRange(1.1f, 1.6f), bridge.name + ": up from the plunge and afloat with his head out");
                Vector3 bank = Quaternion.Euler(0f, 90f, 0f) * flow;
                walker.transform.rotation = Quaternion.LookRotation(bank);
                Hold(Key.W, Key.LeftShift);
                float swimming = 0f;
                for (int i = 0; i < 1500 && walker.WaterDepth > 0.3f; i++)
                {
                    yield return Frame();
                    if (walker.Now == Doing.Swimming)
                    {
                        Idukki.World.WaterMap.Find(walker.transform.position, out Idukki.World.Water w);
                        Vector3 own = walker.Velocity - w.Flow;
                        if (i > 100)
                        {
                            swimming = Mathf.Max(swimming, new Vector2(own.x, own.z).magnitude);
                        }
                    }
                }
                Hold();
                Assert.That(swimming, Is.InRange(1.2f, 2.2f), "swimming speed through the water");
                Physics.Raycast(
                    _player.transform.position + Vector3.up,
                    Vector3.down,
                    out RaycastHit under,
                    3f,
                    ~0,
                    QueryTriggerInteraction.Ignore
                );
                Assert.Less(
                    walker.WaterDepth,
                    0.31f,
                    $"{bridge.name}: he gets out on the bank ({walker.Now} at {_player.transform.position}, bed slopes "
                        + $"{Vector3.Angle(under.normal, Vector3.up):0}, on {(under.collider ? under.collider.name : "nothing")})"
                );
                Assert.AreEqual(Doing.Walking, walker.Now);
                break;
            }
            Assert.Greater(tried, 0, "a river bridge to jump from");
            walker.Teleport(_startPosition + Vector3.up * 0.3f, 0f);
            yield return Seconds(0.5f);
        }

        // ---- Vehicles.

        [UnityTest]
        public IEnumerator ACrashDentsAndABadOneBurnsExplodesAndHeWakesAtHome()
        {
            VehicleDamage damage = _vehicle.GetComponent<VehicleDamage>();
            Assert.IsNotNull(damage);
            damage.Repair();
            Rigidbody body = _vehicle.GetComponent<Rigidbody>();
            Vector3 high = _startPosition + Vector3.up * 60f;
            GameObject floor = Platform(high, new Vector3(40f, 1f, 120f));
            GameObject wall = Platform(high + new Vector3(0f, 4f, 40f), new Vector3(30f, 4f, 2f));
            // Settings: off means nothing happens to it.
            Idukki.Core.GameSettings.VehicleDamage = false;
            _vehicle.Teleport(high + new Vector3(0f, 0.6f, 35f), Quaternion.identity);
            yield return Seconds(1f);
            body.linearVelocity = Vector3.forward * 14f;
            yield return Seconds(2f);
            Assert.AreEqual(VehicleDamage.Full, damage.Health, "with damage off it shrugs it off");
            Assert.AreEqual(0f, damage.DeepestSoFar);
            Idukki.Core.GameSettings.VehicleDamage = true;
            _health.Restore();
            // A knock at 25 km/h: a dent, and it still drives.
            _vehicle.Teleport(high + new Vector3(0f, 0.6f, 36f), Quaternion.identity);
            yield return Seconds(1f);
            body.linearVelocity = Vector3.forward * 7.5f;
            yield return Seconds(2.5f);
            Assert.That(damage.Health, Is.InRange(60f, 97f), "a knock at 25 km/h");
            Assert.That(damage.DeepestSoFar, Is.InRange(0.03f, 0.25f), "leaves a dent, in metres");
            Assert.IsFalse(damage.OnFire);
            Assert.Greater(damage.Power, 0.7f);
            _health.Restore();
            _vehicle.Teleport(high + new Vector3(0f, 0.6f, -40f), Quaternion.identity);
            yield return Seconds(1f);
            Crashed(_vehicle, "dent");
            Hold(Key.W);
            yield return Seconds(4f);
            Hold();
            Assert.Greater(_vehicle.SpeedKmh, 15f, "it still drives");
            // Again and again at speed: smoke, fire, and the tank.
            for (int i = 0; i < 9 && !damage.OnFire; i++)
            {
                _vehicle.Teleport(high + new Vector3(0f, 0.6f, 35f), Quaternion.identity);
                yield return Seconds(1f);
                body.linearVelocity = Vector3.forward * 11f;
                yield return Seconds(1.2f);
                if (!damage.OnFire)
                {
                    _health.Restore();
                }
            } // slow enough that he is not knocked out himself
            Assert.IsTrue(damage.OnFire, "it burns");
            Assert.IsTrue(damage.GlassBroken);
            Assert.AreEqual(0f, damage.Power);
            Object.Destroy(wall);
            yield return Seconds(3f);
            Crashed(_vehicle, "burning");
            bool blew = false;
            void Blew(VehicleDamage d) => blew |= d == damage;
            VehicleDamage.Exploded += Blew;
            for (int i = 0; i < 14 * FramesPerSecond && !blew; i++)
            {
                yield return Frame();
            }

            VehicleDamage.Exploded -= Blew;
            Assert.IsTrue(blew, "and explodes within seconds");
            Assert.IsTrue(damage.Wrecked);
            Assert.IsTrue(_health.IsDown, "with him in it");
            for (int i = 0; i < 14; i++)
            {
                yield return Frame();
            }

            Crashed(_vehicle, "exploding");
            for (int i = 0; i < 60; i++)
            {
                yield return Frame();
            }

            Crashed(_vehicle, "wreck");
            for (int i = 0; i < 10 * FramesPerSecond && _health.IsDown; i++)
            {
                yield return Frame();
            }

            yield return Seconds(0.5f);
            var home = Idukki.World.House.All.First(h => h.Price == 0);
            Assert.AreEqual(PlayerSession.Mode.OnFoot, _player.Current, "he wakes");
            Assert.Less(Vector3.Distance(_player.transform.position, home.Outside.position), 5f, "at home");
            Assert.Less(Vector3.Distance(_vehicle.transform.position, home.Parking.position), 2f, "with his jeep in the yard");
            Assert.AreEqual(VehicleDamage.Full, damage.Health, "repaired");
            Assert.IsFalse(damage.Wrecked);
            Object.Destroy(floor);
            _player.GetInto(_vehicle);
        }

        // A look at anything: Builds/Previews/look_[what].png.
        static void Look(string what, Vector3 from, Vector3 to)
        {
            var eye = new GameObject("Eye").AddComponent<Camera>();
            eye.farClipPlane = 900f;
            eye.fieldOfView = 45f;
            eye.nearClipPlane = 0.05f;
            var target = new RenderTexture(1280, 720, 24);
            eye.targetTexture = target;
            eye.transform.position = from;
            eye.transform.LookAt(to);
            eye.Render();
            RenderTexture.active = target;
            var shot = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            shot.Apply();
            RenderTexture.active = null;
            string dir = System.IO.Path.Combine("Builds", "Previews");
            System.IO.Directory.CreateDirectory(dir);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "look_" + what + ".png"), shot.EncodeToPNG());
            eye.targetTexture = null;
            Object.DestroyImmediate(eye.gameObject);
            target.Release();
        }

        // A look at a damaged vehicle: Builds/Previews/damage_[what].png.
        static void Crashed(VehicleController vehicle, string what)
        {
            var eye = new GameObject("Eye").AddComponent<Camera>();
            eye.farClipPlane = 900f;
            const int w = 1280;
            const int h = 720;
            var target = new RenderTexture(w, h, 24);
            eye.targetTexture = target;
            eye.fieldOfView = 45f;
            Vector3 at = vehicle.transform.position;
            eye.transform.position =
                at
                + (
                    what.StartsWith("dent", StringComparison.Ordinal)
                        ? vehicle.transform.right * 3.2f + vehicle.transform.forward * 4.2f + Vector3.up * 1.3f
                        : vehicle.transform.right * 7f + vehicle.transform.forward * 5f + Vector3.up * 1.8f
                );
            eye.transform.LookAt(at + Vector3.up * 0.9f);
            eye.Render();
            RenderTexture.active = target;
            var picture = new Texture2D(w, h, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = null;
            System.IO.Directory.CreateDirectory("Builds/Previews");
            System.IO.File.WriteAllBytes($"Builds/Previews/damage_{what}.png", picture.EncodeToPNG());
            Object.Destroy(eye.gameObject);
            Object.Destroy(target);
            Object.Destroy(picture);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator APassengerIsPickedUpCarriedAndPays()
        {
            var work = _player.GetComponent<FareWork>();
            int money = Idukki.Core.SaveGame.Current.Money;
            Assert.AreEqual(FareWork.Stage.Off, work.Now);
            Assert.AreEqual(30, FareWork.FareFor(900f, false));
            Assert.AreEqual(60, FareWork.FareFor(3500f, false));
            Assert.AreEqual(33, FareWork.Paid(30, 0));
            Assert.AreEqual(15, FareWork.Paid(30, 9), "never under half");
            yield return Tap(Key.T);
            for (int i = 0; i < 250 && work.Now != FareWork.Stage.ToPassenger; i++)
            {
                yield return Frame();
            }

            Assert.AreEqual(FareWork.Stage.ToPassenger, work.Now, "somebody wants a ride");
            var passenger = work.Passenger;
            Assert.IsFalse(passenger.IsChild);
            Assert.IsNotNull(WorldMap.Goal, "he is marked on the map");
            var road = Idukki.World.RoadGraph.Instance;
            void Put(Vector3 near)
            {
                int at = Idukki.World.Route.Nearest(road, near);
                var on = new List<int>();
                road.Next(at, on);
                Vector3 way = on.Count > 0 ? road.Point(on[0]) - road.Point(at) : Vector3.forward;
                way.y = 0f;
                _vehicle.Teleport(road.Point(at) + Vector3.up * 0.7f, Quaternion.LookRotation(way));
            }
            Put(passenger.transform.position);
            for (int i = 0; i < 700 && work.Now != FareWork.Stage.Carrying; i++)
            {
                yield return Frame();
            }

            Assert.AreEqual(FareWork.Stage.Carrying, work.Now, "he gets in");
            Assert.AreSame(_vehicle.transform, passenger.transform.parent, "and sits in the jeep");
            Assert.IsNotEmpty(work.DestinationName);
            Assert.GreaterOrEqual(work.Fare, 48);
            yield return Seconds(0.5f);
            Transform car = _vehicle.transform;
            {
                Transform dial = _vehicle.GetComponentInChildren<Dial>().transform;
                Look("dial", dial.position - dial.forward * 0.16f, dial.position);
            }
            Look("passenger", car.TransformPoint(new Vector3(-1.6f, 1.5f, 3.2f)), car.TransformPoint(new Vector3(0f, 0.7f, -0.2f)));
            Put(work.Destination);
            for (int i = 0; i < 400 && work.Now == FareWork.Stage.Carrying; i++)
            {
                yield return Frame();
            }

            Assert.AreEqual(FareWork.Stage.Looking, work.Now, "he gets down");
            Assert.Greater(Idukki.Core.SaveGame.Current.Money, money + 20, "and pays");
            Assert.IsNull(passenger.transform.parent);
            yield return Tap(Key.T);
            Assert.AreEqual(FareWork.Stage.Off, work.Now);
            Idukki.Core.SaveGame.Current.Money = money;
        }

        [UnityTest]
        public IEnumerator RunningWaterIsHeardWhereItRunsAndNowhereElse()
        {
            var water = Object.FindAnyObjectByType<Idukki.Audio.WaterSound>();
            Assert.IsNotNull(water);
            Assert.IsFalse(Idukki.Audio.WaterSound.Sounds(60f, 0f, out _, out _), "a still lake is silent");
            Assert.IsTrue(Idukki.Audio.WaterSound.Sounds(0.8f, 0.05f, out var kind, out _));
            Assert.AreEqual(Idukki.Audio.WaterSound.Kind.Brook, kind);
            yield return OnFoot();
            var walker = _player.GetComponent<PlayerWalker>();
            Vector4 river = Idukki
                .World.WaterMap.All.SelectMany(m => m.Points)
                .Where(p => p.w is > 2.5f and < 15f)
                .OrderBy(p => (new Vector3(p.x, p.y, p.z) - _startPosition).sqrMagnitude)
                .First();
            GameObject deck = Platform(new Vector3(river.x, river.y + 6f, river.z), new Vector3(6f, 1f, 6f));
            walker.Teleport(new Vector3(river.x, river.y + 6.1f, river.z), 0f);
            yield return Seconds(2.5f);
            float by = water.Level(Idukki.Audio.WaterSound.Kind.River) + water.Level(Idukki.Audio.WaterSound.Kind.Falls);
            Assert.Greater(by, 0.2f, "loud over the river");
            walker.Teleport(new Vector3(river.x, river.y + 6.1f, river.z) + Vector3.up * 0.01f, 0f);
            deck.transform.position += Vector3.up * 200f;
            walker.Teleport(new Vector3(river.x, river.y + 206.1f, river.z), 0f);
            yield return Seconds(2.5f);
            Assert.Less(
                water.Level(Idukki.Audio.WaterSound.Kind.River)
                    + water.Level(Idukki.Audio.WaterSound.Kind.Falls)
                    + water.Level(Idukki.Audio.WaterSound.Kind.Brook),
                0.01f,
                "not two hundred metres above it"
            );
            Object.Destroy(deck);
            walker.Teleport(_startPosition + Vector3.up * 0.3f, 0f);
        }

        [UnityTest]
        public IEnumerator EveryStepSoundsLikeTheGroundItIsOn()
        {
            yield return OnFoot();
            var walker = _player.GetComponent<PlayerWalker>();
            var steps = _player.GetComponent<Idukki.Audio.FootstepAudio>();
            var sounds = Idukki.Audio.SoundSet.Instance;
            Assert.IsNotNull(sounds, "the recordings");
            foreach (
                string group in new[]
                {
                    "Step_Tarmac",
                    "Step_Gravel",
                    "Step_Soil",
                    "Step_Leaves",
                    "Step_Grass",
                    "Step_Concrete",
                    "Step_Water",
                }
            )
            {
                Idukki.Audio.SoundSet.Group g = sounds.Find(group);
                Assert.IsNotNull(g, group);
                Assert.GreaterOrEqual(g.Clips.Length, 5, group);
                AudioClip last = null;
                for (int i = 0; i < 30; i++)
                {
                    AudioClip clip = sounds.Pick(group);
                    Assert.AreNotSame(last, clip, group + ": never the same one twice running");
                    last = clip;
                }
            }
            foreach (
                string group in new[] { "Splash_Big", "Splash_Small", "Swim", "Knock", "Crash", "Crash_Hard", "Glass", "Fire", "Explosion" }
            )
            {
                Assert.Greater(sounds.Find(group)?.Clips.Length ?? 0, 0, group);
            }

            walker.Teleport(_startPosition - _startRotation * Vector3.forward * 6f + Vector3.up * 0.3f, _startRotation.eulerAngles.y);
            yield return Seconds(0.6f);
            Hold(Key.S);
            yield return Seconds(1.5f);
            Hold();
            Assert.AreEqual("Tarmac", steps.LastGround);
            var home = Idukki.World.House.All.First(h => h.Price == 0);
            walker.Teleport(home.Outside.position, 0f);
            yield return Seconds(0.4f);
            Hold(Key.S);
            yield return Seconds(0.7f);
            Hold();
            Assert.AreEqual("Concrete", steps.LastGround);
        }

        [UnityTest]
        public IEnumerator AnOverturnedVehicleIsPushedBackOntoItsWheels()
        {
            yield return OnFoot();
            VehicleController auto = _auto;
            Assert.IsNotNull(auto, "an auto");
            foreach (VehicleController vehicle in new[] { _vehicle, auto })
            {
                if (vehicle == auto)
                {
                    Transform yard = Idukki.World.House.All.First(h => h.Price == 0).Parking;
                    _vehicle.Teleport(yard.position, yard.rotation);
                } // out of the way
                foreach (float lean in new[] { 90f, -90f, 180f })
                {
                    vehicle.gameObject.SetActive(true);
                    vehicle.Teleport(_startPosition + Vector3.up * 1.6f, _startRotation * Quaternion.Euler(0f, 0f, lean));
                    yield return Seconds(2.5f);
                    string what = $"{vehicle.Spec.Name} rolled {lean:0} degrees";
                    if (!VehicleRighting.Overturned(vehicle))
                    {
                        continue; // it fell back onto its wheels by itself
                    }

                    _player
                        .GetComponent<PlayerWalker>()
                        .Teleport(VehicleRighting.Stand(vehicle, VehicleRighting.PushFrom(vehicle)) + Vector3.up * 0.1f, 0f);
                    yield return Seconds(0.4f);
                    Assert.IsFalse(_player.CanGetIn, what + ": nobody gets into it like that");
                    Assert.IsTrue(_player.CanRight, what + ": it can be pushed over");
                    yield return Tap(Key.F);
                    Assert.IsTrue(_player.Righting, what);
                    yield return Seconds(5f);
                    Assert.IsFalse(_player.Righting, what + ": done");
                    Assert.Greater(vehicle.transform.up.y, 0.9f, what + ": it stands on its wheels");
                    Assert.AreEqual(PlayerSession.Mode.OnFoot, _player.Current);
                    Assert.Less(Vector3.Distance(vehicle.transform.position, _player.transform.position), 5f, what + ": and is beside him");
                    vehicle.Teleport(
                        _startPosition + Vector3.up * 0.3f + _startRotation * Vector3.forward * (vehicle == auto ? 14f : 0f),
                        _startRotation
                    );
                    yield return Seconds(1f);
                }
            }
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator JeepAndAutoClimbTheSteepestRoadsOfTheMapFromAStandstillInFirst()
        {
            Vector3[] p = Object
                .FindObjectsByType<Idukki.World.RoadSamples>()
                .OrderBy(r => r.Points.Length == 0 ? float.MaxValue : r.Points.Min(q => (q - _startPosition).sqrMagnitude))
                .First()
                .Points;
            const int Run = 12;
            var climbs = new List<(float grade, int at, int way)>();
            for (int i = 0; i + Run < p.Length; i++)
            {
                bool one = true;
                for (int k = 0; k < Run && one; k++)
                {
                    one = (p[i + k + 1] - p[i + k]).sqrMagnitude < 16f;
                }

                if (!one)
                {
                    continue;
                }

                Vector3 d = p[i + Run] - p[i];
                float flat = new Vector2(d.x, d.z).magnitude;
                if (flat < 20f)
                {
                    continue;
                }

                climbs.Add((Mathf.Abs(d.y) / flat, d.y > 0f ? i : i + Run, d.y > 0f ? 1 : -1)); // straight enough to need no steering
            }
            VehicleController auto = _auto;
            Assert.IsNotNull(auto, "an auto");
            var chosen = new List<(float grade, int at, int way)>();
            foreach (var c in climbs.OrderByDescending(c => c.grade))
            {
                if (chosen.All(o => (p[o.at] - p[c.at]).sqrMagnitude > 6400f))
                {
                    chosen.Add(c);
                }

                if (chosen.Count == 4)
                {
                    break;
                }
            }
            Assert.Greater(
                chosen[0].grade,
                0.15f,
                "there is a steep road to try (the good roads of the small map are gentler; its steep way is the off-road track)"
            );
            Vector3 home = _vehicle.transform.position;
            string failed = "";
            foreach (bool threeWheels in new[] { false, true })
            {
                // The first drive may have taken the auto's own square out of the world for a while.
                if (threeWheels && !auto)
                {
                    yield return Seconds(1f);
                    auto = VehicleController.All.First(v => v && v.name.Contains("start"));
                }
                VehicleController vehicle = threeWheels ? auto : _vehicle;
                foreach (var c in chosen)
                {
                    Vector3 bottom = p[c.at];
                    Vector3 next = p[c.at + c.way * 3];
                    Vector3 up = (next - bottom).normalized;
                    _player.GetInto(vehicle);
                    vehicle.Teleport(bottom + Vector3.up * 0.6f, Quaternion.LookRotation(up));
                    yield return Seconds(1.5f);
                    int changes = 0;
                    int gear = vehicle.Gear;
                    Vector3 target = p[c.at + c.way * Run];
                    float nearest = 99f;
                    Hold(Key.W);
                    for (int i = 0; i < 60 * 14 && nearest > 4f; i++)
                    {
                        // Drive like somebody: look a few metres up the road and turn towards it.
                        int here = 0;
                        float close = 1e9f;
                        for (int k = 0; k <= Run; k++)
                        {
                            float d = (p[c.at + c.way * k] - vehicle.transform.position).sqrMagnitude;
                            if (d < close)
                            {
                                close = d;
                                here = k;
                            }
                        }
                        Vector3 aim = p[c.at + c.way * Mathf.Min(Run, here + 3)] - vehicle.transform.position;
                        aim.y = 0f;
                        Vector3 nose = vehicle.transform.forward;
                        nose.y = 0f;
                        float off = Vector3.SignedAngle(nose, aim, Vector3.up) - vehicle.SteerAngle * 0.6f;
                        if (off > 4f)
                        {
                            Hold(Key.W, Key.D);
                        }
                        else if (off < -4f)
                        {
                            Hold(Key.W, Key.A);
                        }
                        else
                        {
                            Hold(Key.W);
                        }

                        yield return Frame();
                        nearest = Mathf.Min(nearest, Vector3.Distance(vehicle.transform.position, target));
                        if (vehicle.Gear != gear)
                        {
                            gear = vehicle.Gear;
                            changes++;
                        }
                    }
                    Hold();
                    if (nearest > 6f || changes > 2)
                    {
                        failed +=
                            $"{vehicle.Spec.Name} on {c.grade * 100f:0}% at {bottom}: stopped {nearest:0.0} m short, {changes} gear changes, gear "
                            + $"{vehicle.Gear}, {vehicle.EngineRpm:0} rpm, {vehicle.SpeedKmh:0} km/h; ";
                    }
                }
                vehicle.Teleport(home + Vector3.up * 0.4f + (vehicle == auto ? Vector3.forward * 14f : Vector3.zero), _startRotation);
                yield return Seconds(0.5f);
            }
            _player.GetInto(_vehicle);
            Assert.IsEmpty(failed);
        }

        [UnityTest]
        public IEnumerator FeetFollowTheGroundOnASlopeAndTheBodyTurnsWhereItWalks()
        {
            yield return Tap(Key.F);
            yield return Seconds(0.5f);
            var walker = _player.GetComponent<PlayerWalker>();
            var body = Object.FindAnyObjectByType<PlayerBody>();
            var animator = body.GetComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            // A ramp of 20 degrees, well above everything else, to stand on sideways: one foot has to be higher than the other.
            var ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ramp.transform.localScale = new Vector3(8f, 0.5f, 8f);
            ramp.transform.SetPositionAndRotation(_startPosition + Vector3.up * 40f, Quaternion.Euler(0f, 0f, 20f));
            Physics.SyncTransforms();
            walker.Teleport(ramp.transform.position + Vector3.up * 0.8f, 0f);
            yield return Seconds(2f);
            float Above(HumanBodyBones bone)
            {
                Vector3 p = animator.GetBoneTransform(bone).position;
                return Physics.Raycast(p + Vector3.up * 0.3f, Vector3.down, out RaycastHit hit, 1f, ~0, QueryTriggerInteraction.Ignore)
                    ? p.y - hit.point.y
                    : 9f;
            }
            float left = Above(HumanBodyBones.LeftFoot);
            float right = Above(HumanBodyBones.RightFoot);
            float step = Mathf.Abs(
                animator.GetBoneTransform(HumanBodyBones.LeftFoot).position.y
                    - animator.GetBoneTransform(HumanBodyBones.RightFoot).position.y
            );
            Assert.That(left, Is.InRange(0.02f, 0.16f), "left ankle above the slope");
            Assert.That(right, Is.InRange(0.02f, 0.16f), "right ankle above the slope");
            Assert.Greater(step, 0.03f, "one foot is higher than the other");
            Object.Destroy(ramp);
            walker.Teleport(_startPosition + Vector3.up * 0.3f, _startRotation.eulerAngles.y);
            yield return Seconds(1f);
            Hold(Key.D);
            yield return Seconds(1.5f);
            Vector3 going = walker.Velocity;
            going.y = 0f;
            Assert.Greater(going.magnitude, 0.5f, "walking to the right");
            Assert.Less(Vector3.Angle(body.transform.forward, going), 20f, "he faces the way he walks, he does not slide sideways");
            Hold();
        }

        [UnityTest]
        public IEnumerator NothingOfTheDriverGoesThroughTheFloorOfTheJeepOrTheAuto()
        {
            var body = Object.FindAnyObjectByType<PlayerBody>();
            var animator = body.GetComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            string wrong = "";
            foreach (VehicleController vehicle in new[] { _vehicle, _auto })
            {
                _player.GetInto(vehicle);
                vehicle.Teleport(_startPosition + Vector3.up * 0.2f, _startRotation);
                if (vehicle == _auto)
                {
                    _jeep.gameObject.SetActive(false);
                }

                yield return Seconds(1.5f);
                var cabin = vehicle.GetComponent<VehicleCabin>();
                for (int part = 0; part < 3; part++) // standing still, foot down, turning
                {
                    if (part == 1)
                    {
                        Hold(Key.W);
                    }

                    if (part == 2)
                    {
                        Hold(Key.W, Key.A);
                    }

                    yield return Seconds(0.8f);
                    foreach (
                        (HumanBodyBones bone, float above) in new[]
                        {
                            (HumanBodyBones.LeftFoot, 0.05f),
                            (HumanBodyBones.RightFoot, 0.05f),
                            (HumanBodyBones.LeftToes, 0.005f),
                            (HumanBodyBones.RightToes, 0.005f),
                            (HumanBodyBones.LeftLowerLeg, 0.2f),
                            (HumanBodyBones.RightLowerLeg, 0.2f),
                        }
                    )
                    {
                        Vector3 at = vehicle.transform.InverseTransformPoint(animator.GetBoneTransform(bone).position);
                        if (at.y < cabin.Floor + above || at.y > cabin.Floor + 0.75f)
                        {
                            wrong += $"{vehicle.Spec.Name} part {part}: {bone} at {at:0.00}, floor {cabin.Floor:0.00}; ";
                        }
                    }
                    if (part == 0)
                    {
                        Picture(vehicle, cabin);
                    }

                    if (vehicle != _vehicle)
                    {
                        continue;
                    }
                    // The jeep's seat back: its front is 0.31 m behind the middle of the axles; a little of him sinks into the foam, nothing comes out behind.
                    float back = 0f;
                    foreach (SkinnedMeshRenderer skin in body.GetComponentsInChildren<SkinnedMeshRenderer>())
                    {
                        if (!skin.enabled)
                        {
                            continue;
                        }

                        var now = new Mesh();
                        skin.BakeMesh(now, true);
                        foreach (Vector3 v in now.vertices)
                        {
                            Vector3 at = cabin.BodySeat + body.transform.InverseTransformPoint(skin.transform.TransformPoint(v));
                            if (at.y > 0.36f && at.y < 0.78f && Mathf.Abs(at.x - 0.367f) < 0.2f)
                            {
                                back = Mathf.Min(back, at.z);
                            }
                        }
                        Object.Destroy(now);
                    }
                    Debug.Log($"IDUKKI_SEAT part {part}: his back is at {back:0.000}");
                    if (back < -0.36f)
                    {
                        wrong += $"part {part}: his back at {back:0.000} comes through the seat; ";
                    }
                }
                Hold(Key.Space);
                yield return Seconds(3f);
                Hold();
            }
            _jeep.gameObject.SetActive(true);
            _player.GetInto(_vehicle);
            Assert.IsEmpty(wrong);
        }

        // The driver from six sides, for looking at: Builds/Previews/seated_[vehicle].png.
        static void Picture(VehicleController vehicle, VehicleCabin cabin)
        {
            var eye = new GameObject("Eye").AddComponent<Camera>();
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.backgroundColor = new Color(0.62f, 0.68f, 0.74f);
            eye.farClipPlane = 25f;
            const int w = 640;
            const int h = 480;
            var target = new RenderTexture(w, h, 24);
            eye.targetTexture = target;
            var sheet = new Texture2D(w * 3, h * 2, TextureFormat.RGB24, false);
            Vector3 middle = cabin.BodySeat + new Vector3(0f, 0.65f, 0.25f);
            int n = 0;
            foreach (
                (Vector3 from, Vector3 at, float fov) in new[]
                {
                    (middle + new Vector3(3f, 0.2f, 0f), middle, 32f),
                    (middle + new Vector3(-3f, 0.2f, 0f), middle, 32f),
                    (middle + new Vector3(1.6f, 0.4f, 2.6f), middle, 32f),
                    (middle + new Vector3(-0.6f, 0.35f, 0.75f), middle + new Vector3(0f, -0.25f, 0f), 75f),
                    (middle + new Vector3(-0.55f, 0.55f, -0.55f), middle + new Vector3(0f, -0.1f, 0.2f), 65f),
                    (cabin.DriverEye + new Vector3(0f, 0.02f, 0.14f), cabin.DriverEye + new Vector3(0f, -0.65f, 1f), 70f),
                }
            )
            {
                eye.transform.position = vehicle.transform.TransformPoint(from);
                eye.transform.LookAt(vehicle.transform.TransformPoint(at), vehicle.transform.up);
                eye.fieldOfView = fov;
                eye.nearClipPlane = fov < 50f ? 0.5f : 0.08f;
                eye.Render();
                RenderTexture.active = target;
                sheet.ReadPixels(new Rect(0, 0, w, h), n % 3 * w, (1 - n / 3) * h);
                RenderTexture.active = null;
                n++;
            }
            sheet.Apply();
            System.IO.Directory.CreateDirectory("Builds/Previews");
            System.IO.File.WriteAllBytes($"Builds/Previews/seated_{vehicle.name.Replace("(Clone)", "")}.png", sheet.EncodeToPNG());
            Object.Destroy(eye.gameObject);
            Object.Destroy(target);
            Object.Destroy(sheet);
        }

        [UnityTest]
        public IEnumerator TheDriverSitsInsideTheVehicleWithHandsOnTheWheel()
        {
            var body = Object.FindAnyObjectByType<PlayerBody>();
            var animator = body.GetComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            yield return Seconds(1.5f);
            Assert.IsTrue(body.SeatedAtTheWheel);
            Vector3 In(HumanBodyBones bone) => _vehicle.transform.InverseTransformPoint(animator.GetBoneTransform(bone).position);
            Assert.That(In(HumanBodyBones.Head).y, Is.InRange(0.55f, 1.15f), "the head is under the roof and above the dashboard");
            Assert.That(In(HumanBodyBones.Hips).y, Is.InRange(0.15f, 0.6f), "the hips are on the seat");
            Assert.That(In(HumanBodyBones.Hips).x, Is.InRange(0.15f, 0.6f), "on the right-hand seat");
            Transform column = _vehicle.GetComponent<VehicleCabin>().Steering.transform.parent;
            Vector3 left = column.InverseTransformPoint(animator.GetBoneTransform(HumanBodyBones.LeftHand).position);
            Vector3 right = column.InverseTransformPoint(animator.GetBoneTransform(HumanBodyBones.RightHand).position);
            Assert.That(new Vector2(left.x, left.y).magnitude, Is.InRange(0.12f, 0.30f), "left wrist at the rim");
            Assert.That(new Vector2(right.x, right.y).magnitude, Is.InRange(0.12f, 0.30f), "right wrist at the rim");
            Assert.Less(left.x, -0.08f, "left hand on the left of the wheel");
            Assert.Greater(right.x, 0.08f, "right hand on the right of the wheel");
            Assert.Less(Mathf.Abs(left.z) + Mathf.Abs(right.z), 0.3f, "both wrists in the plane of the wheel, not through it");
            Assert.Less(
                Mathf.Abs(In(HumanBodyBones.LeftFoot).x) + Mathf.Abs(In(HumanBodyBones.RightFoot).x),
                1.4f,
                "both feet inside the cabin"
            );
            // Fingers closed round the rim at the wheel, open again on foot.
            float Reach(HumanBodyBones tip, HumanBodyBones wrist) =>
                Vector3.Distance(animator.GetBoneTransform(tip).position, animator.GetBoneTransform(wrist).position);
            Assert.AreEqual(1f, body.Holding, 0.01f, "holding the wheel");
            // Unity's own reading of the pose: a finger's "Stretched" muscle is +1 with the finger straight out and -1 with it closed into the palm.
            var pose = new HumanPose();
            var reader = new HumanPoseHandler(animator.avatar, animator.transform);
            reader.GetHumanPose(ref pose);
            reader.Dispose();
            foreach (
                string muscle in new[]
                {
                    "Left Index 1 Stretched",
                    "Left Middle 2 Stretched",
                    "Right Index 1 Stretched",
                    "Right Middle 2 Stretched",
                }
            )
            {
                Assert.Less(
                    pose.muscles[System.Array.IndexOf(HumanTrait.MuscleName, muscle)],
                    -0.25f,
                    muscle + ": the fingers close towards the palm, not backwards"
                );
            }

            float closedLeft = Reach(HumanBodyBones.LeftIndexDistal, HumanBodyBones.LeftHand);
            float closedRight = Reach(HumanBodyBones.RightMiddleDistal, HumanBodyBones.RightHand);
            Hold(Key.W);
            yield return Seconds(3f);
            Hold();
            Dial dial = _vehicle.GetComponentInChildren<Dial>();
            Assert.IsNotNull(dial, "a speedometer on the dashboard");
            Assert.AreEqual(_vehicle.SpeedKmh, dial.Shown, 6f, "the needle shows the speed");
            Hold(Key.Space);
            yield return Seconds(4f);
            Hold();
            yield return Tap(Key.F);
            yield return Seconds(1f);
            Assert.AreEqual(PlayerSession.Mode.OnFoot, _player.Current);
            Assert.Less(
                closedLeft,
                0.8f * Reach(HumanBodyBones.LeftIndexDistal, HumanBodyBones.LeftHand),
                "the left hand's fingers were closed at the wheel"
            );
            Assert.Less(
                closedRight,
                0.8f * Reach(HumanBodyBones.RightMiddleDistal, HumanBodyBones.RightHand),
                "the right hand's fingers were closed at the wheel"
            );
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        [UnityTest]
        public IEnumerator OrdinaryDrivingDoesNotHurt()
        {
            Hold(Key.W);
            yield return Seconds(3f);
            Hold(Key.S);
            yield return Seconds(2.5f);
            Hold();
            yield return Seconds(0.5f);
            Assert.AreEqual(PlayerHealth.Max, _health.Current, 0.01f, "accelerating and braking hard must cost nothing");
        }
    }
}
