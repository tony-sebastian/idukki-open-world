using System;
using System.Collections.Generic;
using System.Globalization;
using Idukki.Diagnostics;
using Idukki.Rules.Picture;
using Idukki.World;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Idukki.Rendering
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

        const string PrefKey = "Idukki.Quality"; // -1 = Auto, otherwise a Level
        const float MeasureSeconds = 1f;
        const float SettleSeconds = 1.5f;

        static readonly string[] s_names = { "Extra Low", "Low", "Medium", "High", "Ultra", "Extreme" };

        [AutoStaticsCleanup]
        static readonly List<Terrain> s_terrains = new List<Terrain>();

        readonly SlowDevice _slow = new SlowDevice();
        readonly PaceKeeper _pace = new PaceKeeper();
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

        /// <summary>At the start, behind the game's name: whether to measure now (<see cref="Rules.Display.StartUp"/>).</summary>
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
        public PictureLevel Now => PictureLevel.Of((int)Current, Phone);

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
            Phone = Application.isMobilePlatform || Array.IndexOf(Environment.GetCommandLineArgs(), "-idukki-phone") >= 0;
            Instance = new GameObject("Quality Levels").AddComponent<QualityLevels>();
            DontDestroyOnLoad(Instance.gameObject);
        }

        void Start()
        {
            QualitySettings.vSyncCount = 0;

            // -idukki-quality <1-5> forces a level for this run without saving it (build checks, bug reports).
            bool forced = int.TryParse(GameLog.After("-idukki-quality"), out int level) && PictureLevel.Exists(level - 1, Phone);
            Use(forced ? level - 1 : PlayerPrefs.GetInt(PrefKey, -1));
        }

        void Update()
        {
            ToTerrains();
            MovingBlur.Each(Now, Time.unscaledDeltaTime);
            _settle -= Time.unscaledDeltaTime;
            bool counts = _settle <= 0f && WorldStreamer.Instance && WorldStreamer.Instance.Settled && _pace.MayLook;
            if (_pace.Steps(counts))
            {
                Apply((Level)_auto.Level);
            }

            // On a level he chose himself: fewer points for a moment rather than every second picture lost.
            if (_pace.Drawn(counts))
            {
                SetSharpness();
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

        void SetSharpness()
        {
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.renderScale = Now.ScaleOn(Screen.height) * _pace.Sharpness;
            }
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
            Apply((Level)choice);
        }

        // Squares of the world come with the richest setting and arrive all the time, the first one after the game has begun: each has to
        // be given the level as it comes. (Before this only what happened to be loaded when the level was chosen got it.)
        void ToTerrains()
        {
            PictureLevel l = Now;
            Terrain.GetActiveTerrains(s_terrains);
            foreach (Terrain t in s_terrains)
            {
                float trees = FarForest.LeftToTheGround(t, l.Trees);
                bool has = t.treeDistance == trees && t.detailObjectDistance == l.Grass && t.heightmapPixelError == l.GroundError;
                if (has)
                {
                    continue;
                }

                t.detailObjectDistance = l.Grass;
                t.detailObjectDensity = l.GrassShare;
                t.heightmapPixelError = l.GroundError;
                t.treeDistance = trees;
            }
        }

        void Apply(Level level)
        {
            Current = level;
            _settle = SettleSeconds;
            PictureLevel l = Now;
            Application.targetFrameRate = l.Rate;
            QualitySettings.lodBias = l.Detail;
            QualitySettings.meshLodThreshold = l.ShapeError;
            Shader.SetGlobalFloat("_GrassReach", l.Grass); // grass thins out towards the end of its range
            Shader.SetGlobalFloat("_GrassWider", l.GrassWider);
            Shader.SetGlobalFloat("_IdukkiFarViews", level == Level.ExtraLow ? 1f : 3f);
            Shader.SetGlobalFloat("_IdukkiMirrorSteps", l.MirrorSteps);
            ToTerrains();
            FarForest.Reach(l.TreesOneByOne, l.Trees, l.TreesBlend);

            // One tree goes over into the next in scattered points, which a computer smooths away over time. A phone does not: there it would stay speckled.
            QualitySettings.enableLODCrossFade = l.SwapsAtOnce == 0f;
            Shader.SetGlobalFloat("_IdukkiSwapAtOnce", l.SwapsAtOnce); // (and the setting alone does not end it for trees)
            bool overTime = l.Edges == Smoothing.OverTime;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.shadowDistance = l.Shadows;
                urp.shadowCascadeCount = l.Cascades;
                urp.mainLightShadowmapResolution = l.ShadowPoints;
                SetSharpness();
                urp.msaaSampleCount = overTime ? 1 : (int)l.Edges;
            }

            Glow.Set(l);
            AirLight.Steps = l.AirLight;
            WaterRings.On = l.Rings;
            MovingBlur.Set(l);
            Camera cam = Camera.main;
            if (!cam || !cam.TryGetComponent(out UniversalAdditionalCameraData data))
            {
                return;
            }

            data.antialiasing = overTime ? AntialiasingMode.TemporalAntiAliasing : AntialiasingMode.None;
            TemporalAA.Settings smooth = data.taaSettings;
            smooth.quality = (TemporalAAQuality)l.Care;
            smooth.contrastAdaptiveSharpening = l.Sharpen;
            data.taaSettings = smooth;
            data.SetRenderer(l.Light && !Phone ? 1 : 0); // (a phone's pipeline, Mobile_RPAsset, has the light one only)
        }
    }
}
