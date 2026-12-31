using Idukki.Core;
using Idukki.Player;
using Idukki.Rules.Diagnostics;
using Idukki.Vehicles;
using Idukki.World;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Idukki.Diagnostics
{
    /// <summary>
    /// Keeps the game's log through a run (see <see cref="GameLog"/>): the start report, a pulse every few seconds, a line for every
    /// event it can see from outside (a menu, a setting, the window, getting in and out, being hurt, a save, a part of the world
    /// arriving), and what is on the screen in the first frames, once the ground is there, at every menu and on F8. It only watches
    /// and writes: it decides nothing about the game and changes nothing in it.
    /// </summary>
    public sealed partial class Diary : MonoBehaviour
    {
        const int FramesToLayOut = 3; // a menu just opened is laid out a frame or two later
        const int FirstFrames = 10; // what the player sees as the game opens
        const int FramesToSettle = 300; // and once the ground is there and the HUD has settled

        readonly FrameTally _frames = new FrameTally();
        readonly Countdown _opening = new Countdown(FirstFrames);
        readonly Countdown _settled = new Countdown(FramesToSettle);
        readonly Countdown _look = new Countdown();
        int _width;
        int _height;
        int _weather = -1;
        int _level = -1;
        FullScreenMode _mode;
        bool _menu;
        string _why;
        VehicleController _vehicle;
        PlayerHealth _health;

        /// <summary>The one that keeps this run's log.</summary>
        [AutoStaticsCleanup]
        public static Diary Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            Instance = new GameObject("Diary").AddComponent<Diary>();
            DontDestroyOnLoad(Instance.gameObject);
        }

        void Start()
        {
            StartReport.Write();
            _width = Screen.width;
            _height = Screen.height;
            _mode = Screen.fullScreenMode;
            GameSettings.Changed += OnSetting;
            SaveGame.Saved += OnSaved;
            SceneManager.sceneLoaded += OnScene;
            SceneManager.sceneUnloaded += OnSceneGone;
            Application.lowMemory += OnLowMemory;
            FindHim();
            GameLog.Say("scene", "started in '" + SceneManager.GetActiveScene().name + "', " + SceneManager.sceneCount + " scenes loaded");
        }

        void OnDestroy()
        {
            GameSettings.Changed -= OnSetting;
            SaveGame.Saved -= OnSaved;
            SceneManager.sceneLoaded -= OnScene;
            SceneManager.sceneUnloaded -= OnSceneGone;
            Application.lowMemory -= OnLowMemory;
            if (_health)
            {
                _health.Damaged -= OnHurt;
                _health.KnockedOut -= OnDown;
                _health.Restored -= OnUp;
            }
        }

        // The player is in the game's first scene; a test loads that scene later, so each scene that arrives is looked in until he is found.
        void FindHim()
        {
            if (_health)
            {
                return;
            }

            _health = FindAnyObjectByType<PlayerHealth>();
            if (!_health)
            {
                return;
            }

            _health.Damaged += OnHurt;
            _health.KnockedOut += OnDown;
            _health.Restored += OnUp;
            GameLog.Say("player", "found, health " + LogLine.Number(_health.Current));
        }

        void Update()
        {
            _frames.Add(Time.unscaledDeltaTime);
            if (_frames.Covers(Pulse.Every))
            {
                Pulse.Write(_frames.Take());
            }

            Watch();
            if (_opening.Tick())
            {
                UiReport.Write("the first frames");
            }

            if (_settled.Tick(Ground()))
            {
                UiReport.Write("the start, ground ready");
            }

            if (_look.Tick())
            {
                UiReport.Write(_why);
            }

            var keys = Keyboard.current;
            if (keys != null && keys.f8Key.wasPressedThisFrame)
            {
                Everything();
            }
        }

        static bool Ground() => !WorldStreamer.Instance || WorldStreamer.Instance.Ready;

        // What can be seen changing from outside, each written once when it changes. Nothing here allocates while nothing changes.
        void Watch()
        {
            if (Screen.width != _width || Screen.height != _height || Screen.fullScreenMode != _mode)
            {
                _width = Screen.width;
                _height = Screen.height;
                _mode = Screen.fullScreenMode;
                StartReport.Screen();
                ReadTheScreen("the window changed");
            }

            if (GameState.MenuOpen != _menu)
            {
                _menu = GameState.MenuOpen;
                GameLog.Say("menu", _menu ? "opened" : "closed");
                ReadTheScreen(_menu ? "a menu opened" : "the menu closed");
            }
            if (Pulse.Vehicle() != _vehicle)
            {
                _vehicle = Pulse.Vehicle();
                GameLog.Say("player", Pulse.Player());
            }
            if (Pulse.WeatherNow() != _weather)
            {
                _weather = Pulse.WeatherNow();
                GameLog.Say("weather", Pulse.World());
            }
            if (Pulse.LevelNow() != _level)
            {
                _level = Pulse.LevelNow();
                GameLog.Note("graphics", "level changed | " + Pulse.World());
                StartReport.Quality();
            }
        }

        void ReadTheScreen(string why)
        {
            _why = why;
            _look.Start(FramesToLayOut);
        }

        /// <summary>F8: the whole report at once, for the moment something looks wrong.</summary>
        public void Everything()
        {
            GameLog.Always("report", "asked for with F8");
            StartReport.Write();
            Pulse.Write(_frames.Take());
            UiReport.Write("F8");
            GameLog.Always("report", "done; the file is " + (GameLog.FilePath ?? "Unity's Player.log"));
        }

        void OnSetting()
        {
            GameLog.Say("setting", "changed");
            StartReport.Saved();
        }

        void OnSaved() => GameLog.Note("save", "game saved to " + SaveGame.FilePath);

        void OnScene(Scene scene, LoadSceneMode how)
        {
            GameLog.Note(
                "scene",
                "loaded '" + scene.name + "' (" + how + "), " + SceneManager.sceneCount + " scenes, squares " + WorldTile.Loaded.Count
            );
            FindHim();
        }

        void OnSceneGone(Scene scene) => GameLog.Note("scene", "unloaded '" + scene.name + "'");

        void OnLowMemory() => GameLog.Always("memory", "the system says memory is low | " + Pulse.World());

        void OnHurt(float by) =>
            GameLog.Say("health", "hurt by " + LogLine.Number(by) + ", now " + LogLine.Number(_health.Current) + " | " + Pulse.Player());

        void OnDown() => GameLog.Say("health", "knocked out | " + Pulse.Player());

        void OnUp() => GameLog.Say("health", "restored, now " + LogLine.Number(_health.Current));

        static void OnApplicationFocus(bool has) =>
            GameLog.Say("window", has ? "has the keyboard again" : "lost the keyboard (another window in front)");

        static void OnApplicationPause(bool paused) => GameLog.Say("window", paused ? "paused by the system" : "running again");
    }
}
