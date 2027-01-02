using System;
using OpenWorld.Rules;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OpenWorld.Core
{
    /// <summary>
    /// The player's saved choices that are not graphics levels or key bindings: mouse feel, sound volumes, on-screen extras.
    /// One place reads and writes them (PlayerPrefs); everything else reads the properties and listens to <see cref="Changed"/>.
    /// </summary>
    public static class GameSettings
    {
        public const float MinMouseSensitivity = 0.2f;
        public const float MaxMouseSensitivity = 3f;
        const string Prefix = ThisGame.Keys + "Settings.";

        [NoAutoStaticsCleanup]
        static float _mouse = 1f;

        [NoAutoStaticsCleanup]
        static float _master = 0.8f;

        [NoAutoStaticsCleanup]
        static float _vehicles = 0.85f;

        [NoAutoStaticsCleanup]
        static float _nature = 0.8f;

        [NoAutoStaticsCleanup]
        static float _music = 0.6f;

        [NoAutoStaticsCleanup]
        static bool _invertY;

        [NoAutoStaticsCleanup]
        static bool _showFps;

        [NoAutoStaticsCleanup]
        static bool _loaded;

        [NoAutoStaticsCleanup]
        static bool _damage = true;

        /// <summary>Raised after any value changes, so sound and cameras can follow without polling.</summary>
        [NoAutoStaticsCleanup]
        public static event Action Changed;

        /// <summary>Multiplier on mouse look speed; 1 is the designed feel.</summary>
        public static float MouseSensitivity
        {
            get
            {
                Load();
                return _mouse;
            }
            set => Set(ref _mouse, Mathf.Clamp(value, MinMouseSensitivity, MaxMouseSensitivity), "Mouse");
        }
        public static bool InvertLookY
        {
            get
            {
                Load();
                return _invertY;
            }
            set => Set(ref _invertY, value, "InvertY");
        }
        public static bool ShowFps
        {
            get
            {
                Load();
                return _showFps;
            }
            set => Set(ref _showFps, value, "ShowFps");
        }

        /// <summary>Whether what moves fast is blurred, on the levels that have it (Rendering/MovingBlur). Some people get ill from it.</summary>
        public static bool MovingBlur
        {
            get
            {
                Load();
                return _blur;
            }
            set => Set(ref _blur, value, "MovingBlur");
        }

        [NoAutoStaticsCleanup]
        static bool _blur = true;

        /// <summary>Blood, and heads that come off. The game is for adults; it can be switched off all the same.</summary>
        public static bool Gore
        {
            get
            {
                Load();
                return _gore;
            }
            set => Set(ref _gore, value, "Gore");
        }

        [NoAutoStaticsCleanup]
        static bool _gore = true;

        /// <summary>Subtitles in Malayalam letters; off, the same words in Latin letters. What they mean in English is shown either way.</summary>
        public static bool MalayalamLetters
        {
            get
            {
                Load();
                return _letters;
            }
            set => Set(ref _letters, value, "MalayalamLetters");
        }

        [NoAutoStaticsCleanup]
        static bool _letters = true;
        public static bool VehicleDamage
        {
            get
            {
                Load();
                return _damage;
            }
            set => Set(ref _damage, value, "VehicleDamage");
        }

        /// <summary>Volumes are slider positions, 0 to 1. Audio/GameAudio turns them into mixer group levels.</summary>
        public static float MasterVolume
        {
            get
            {
                Load();
                return _master;
            }
            set => Set(ref _master, Mathf.Clamp01(value), "Master");
        }
        public static float EffectsVolume
        {
            get
            {
                Load();
                return _vehicles;
            }
            set => Set(ref _vehicles, Mathf.Clamp01(value), "Vehicles");
        }
        public static float NatureVolume
        {
            get
            {
                Load();
                return _nature;
            }
            set => Set(ref _nature, Mathf.Clamp01(value), "Nature");
        }
        public static float MusicVolume
        {
            get
            {
                Load();
                return _music;
            }
            set => Set(ref _music, Mathf.Clamp01(value), "Music");
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            _loaded = false;
            Changed = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot() => Load();

        static void Load()
        {
            if (_loaded)
            {
                return;
            }

            _loaded = true;
            _mouse = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "Mouse", 1f), MinMouseSensitivity, MaxMouseSensitivity);
            _invertY = PlayerPrefs.GetInt(Prefix + "InvertY", 0) == 1;
            _showFps = PlayerPrefs.GetInt(Prefix + "ShowFps", 1) == 1;
            _damage = PlayerPrefs.GetInt(Prefix + "VehicleDamage", 1) == 1;
            _blur = PlayerPrefs.GetInt(Prefix + "MovingBlur", 1) == 1;
            _gore = PlayerPrefs.GetInt(Prefix + "Gore", 1) == 1;
            _letters = PlayerPrefs.GetInt(Prefix + "MalayalamLetters", 1) == 1;
            _master = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "Master", 0.8f));
            _vehicles = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "Vehicles", 0.85f));
            _nature = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "Nature", 0.8f));
            _music = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "Music", 0.6f));
        }

        static void Set(ref float field, float value, string key)
        {
            Load();
            if (Mathf.Approximately(field, value))
            {
                return;
            }

            field = value;
            PlayerPrefs.SetFloat(Prefix + key, value);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        static void Set(ref bool field, bool value, string key)
        {
            Load();
            if (field == value)
            {
                return;
            }

            field = value;
            PlayerPrefs.SetInt(Prefix + key, value ? 1 : 0);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }

    /// <summary>What the whole game needs to know about the moment: is a menu on screen (the pointer is free and the world is paused).</summary>
    public static class GameState
    {
        [NoAutoStaticsCleanup]
        public static bool MenuOpen { get; set; }

        /// <summary>The game's name still stands over the picture (UI/StartCurtain).</summary>
        [NoAutoStaticsCleanup]
        public static bool Starting { get; set; }

        /// <summary>The pointer is asked for by something that floats over the game (the view from above), and the game goes on.</summary>
        [NoAutoStaticsCleanup]
        public static bool PointerFree { get; set; }

        /// <summary>Whether the pointer turns his head, and is hidden.</summary>
        public static bool PointerLooks => !MenuOpen && !PointerFree;

        /// <summary>Nothing moves: a menu is open, or the world waits for its ground.</summary>
        public static bool Stands => MenuOpen || Time.timeScale <= 0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => MenuOpen = PointerFree = Starting = false;
    }
}
