using System;
using System.Globalization;
using OpenWorld.Core;
using OpenWorld.Rules;
using OpenWorld.Rules.Picture;
using OpenWorld.World;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OpenWorld.Rendering
{
    /// <summary>
    /// Graphics quality: six levels (Extra Low to Extreme; a phone has five) and an Auto mode that measures the frame rate and finds the level that runs
    /// smoothly. The player chooses in Settings > Graphics (UI/PauseMenu); the choice is remembered between sessions.
    /// Each level only changes how far and how densely things are drawn; nothing in the world itself changes. What each draws, on a
    /// computer and on a phone, and how Auto decides are rules (Rules/Picture); this only applies them.
    /// </summary>
    public sealed partial class QualityLevels : MonoBehaviour
    {
        public enum Level
        {
            ExtraLow,
            Low,
            Medium,
            High,
            Ultra,
            Extreme,
        }

        const string PrefKey = ThisGame.Keys + "Quality"; // -1 = Auto, otherwise a Level
        const float MeasureSeconds = 1f;
        const float SettleSeconds = 1.5f;

        static readonly string[] s_names = { "Extra Low", "Low", "Medium", "High", "Ultra", "Extreme" };

        readonly SlowDevice _slow = new SlowDevice();
        readonly PaceKeeper _pace = new PaceKeeper();
        readonly LevelEase _ease = new LevelEase();
        readonly LevelDrawn _drawn = new LevelDrawn();
        AutomaticLevel _auto;
        float _clock;
        float _settle = SettleSeconds * 2f;
        int _frames;

        [AutoStaticsCleanup]
        public static QualityLevels Instance { get; private set; }

        /// <summary>A phone or a tablet; on a computer the start option -idukki-phone shows what one draws.</summary>
        [AutoStaticsCleanup]
        public static bool Phone { get; private set; }

        public Level Current { get; private set; } = Level.Medium;

        public float Fps { get; private set; }

        /// <summary>Whether this device is too slow for the game.</summary>
        public SlowDevice Slow => _slow;

        /// <summary>True when the game picks the level itself from the measured frame rate.</summary>
        public bool Automatic => _auto != null;

        /// <summary>He chose the level himself, or Auto has found one that runs well.</summary>
        public bool Found => _pace.Found;

        /// <summary>At the start, behind the game's name: whether to measure now (<see cref="OpenWorld.Rules.Display.StartUp"/>).</summary>
        public void AtTheStart(bool measures) => _pace.AtTheStart(measures);

        /// <summary>The picture is shown: from now on it judges calmly.</summary>
        public void StartIsOver() => _pace.StartIsOver();

        /// <summary>Whether it may draw fewer points to keep the pace. Off while a measurement asks what a level really costs.</summary>
        public bool Steadies
        {
            get => _pace.Works;
            set => _pace.Works = value;
        }

        /// <summary>What is drawn now.</summary>
        public PictureLevel Now => _ease.Now ?? PictureLevel.Of((int)Current, Phone);

        public static string NameOf(Level level) => s_names[(int)level];

        /// <summary>What a level means in plain figures, for the settings screen: name and value pairs.</summary>
        public static (string name, string value)[] Describe(Level level)
        {
            PictureLevel l = PictureLevel.Of((int)level, Phone);
            return new[]
            {
                ("Shadows", "to " + Mathf.RoundToInt(l.Shadows) + " m"),
                ("Grass", l.Grass <= 0f ? "off" : "to " + Mathf.RoundToInt(l.Grass) + " m"),
                ("Trees", "to " + (l.Trees / 1000f).ToString("0.0", CultureInfo.InvariantCulture) + " km"),
                ("Picture", Mathf.RoundToInt(l.ScaleOn(Screen.height) * 100f) + "% sharp"),
            };
        }

        float Sharpness => Automatic ? _ease.Sharpness : _pace.Sharpness;

        /// <summary>The player's choice from the settings panel: -1 for Auto, otherwise a level. Saved for next time.</summary>
        public void Choose(int choice)
        {
            GameLog.Note("graphics", "the player chose level " + choice + " (-1 is automatic)");
            PlayerPrefs.SetInt(PrefKey, choice);
            PlayerPrefs.Save();
            Use(choice);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            Drawn.Phone = Phone =
                Application.isMobilePlatform || Array.IndexOf(Environment.GetCommandLineArgs(), ThisGame.Options + "phone") >= 0;
            Instance = new GameObject("Quality Levels").AddComponent<QualityLevels>();
            DontDestroyOnLoad(Instance.gameObject);
        }

        void Start()
        {
            QualitySettings.vSyncCount = 0;

            // -idukki-quality <1-5> forces a level for this run without saving it (build checks, bug reports).
            bool forced = int.TryParse(GameLog.After(ThisGame.Options + "quality"), out int level) && PictureLevel.Exists(level - 1, Phone);
            Use(forced ? level - 1 : PlayerPrefs.GetInt(PrefKey, -1));
        }

        void Update()
        {
            LevelDrawn.ToTerrains(Now);
            EyesOpen.Show(Drawn.EyesOpen);
            WetMirror.Show(Drawn.RoadsMirror ? Now.WetRoads : 0);
            MovingBlur.Each(Now, Time.unscaledDeltaTime);
            _settle -= Time.unscaledDeltaTime;
            bool counts = _settle <= 0f && !_ease.Goes && Outside.Settled && _pace.MayLook;
            if (_pace.Steps(counts))
            {
                GoTo((Level)_auto.Level);
            }

            if (_ease.Step(Time.unscaledDeltaTime))
            {
                Draw();
            }

            // On a level he chose himself: fewer points for a moment rather than every second picture lost.
            if (_pace.Drawn(counts))
            {
                LevelDrawn.Sharp(Now, Sharpness);
            }

            if (_drawn.SeesBoth(Automatic && !Phone && _pace.Waits))
            {
                Draw();
            }

            _slow.Drawn(Time.unscaledDeltaTime, counts && Current == Level.ExtraLow);
            _clock += Time.unscaledDeltaTime;
            _frames++;
            if (_clock < MeasureSeconds)
            {
                return;
            }

            Fps = _frames / _clock;
            _clock = 0f;
            _frames = 0;
        }

        void Use(int choice)
        {
            _auto = null;
            if (!PictureLevel.Exists(choice, Phone))
            {
                string chip = SystemInfo.graphicsDeviceName;
                _auto = new AutomaticLevel(
                    AutomaticLevel.BeginsAt(chip, SystemInfo.graphicsMemorySize, Phone),
                    PictureLevel.Of(0, Phone).Rate,
                    AutomaticLevel.GoesTo(chip, SystemInfo.graphicsMemorySize, Phone)
                );
                choice = _auto.Level;
                GameLog.Note(
                    "graphics",
                    $"automatic level: '{chip}' with {SystemInfo.graphicsMemorySize} MB, phone: {Phone}, begins at {NameOf((Level)choice)}"
                );
            }

            _pace.StartAnew(_auto);
            Current = (Level)choice;
            _ease.Set(PictureLevel.Of(choice, Phone), _pace.Sharpness);
            Draw();
        }

        // Auto has found another step. Behind the game's name at the start nobody sees it change; while he plays it goes over little by little.
        void GoTo(Level level)
        {
            Current = level;
            PictureLevel next = PictureLevel.Of((int)level, Phone);
            if (_auto.Hurries)
            {
                _ease.Set(next, _auto.Sharpness);
                Draw();
                return;
            }

            _ease.GoTo(next, _auto.Sharpness);
        }

        void Draw()
        {
            _settle = SettleSeconds;
            Drawn.Level = (int)Current;
            LevelDrawn.Is(Now, (int)Current, Sharpness);
        }
    }
}
