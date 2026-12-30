using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Idukki.Rendering
{
    /// <summary>
    /// Graphics quality: five levels (Extra Low to Ultra) and an Auto mode that measures the frame rate and steps down until the game
    /// runs smoothly. The player chooses in Settings > Graphics (UI/PauseMenu); the choice is remembered between sessions.
    /// Each level only changes how far and how densely things are drawn; nothing in the world itself changes.
    /// </summary>
    public sealed class QualityLevels : MonoBehaviour
    {
        public enum Level { ExtraLow, Low, Medium, High, Ultra }

        struct Settings
        {
            public float ShadowDistance, DetailDistance, DetailDensity, TreeDistance, LodBias, RenderScale, TerrainPixelError;
            public int ShadowCascades, Renderer; public TemporalAAQuality Smoothing; public float Sharpening;
        }

        // Shadows are the largest cost: every cascade draws the forest again. Grass is second, then the resolution itself.
        // Every level smooths over time: leaves and blades are thinner than a point of the picture, and without it they jump there and back as one moves (measured 2026-12-29: 97% less flicker, Tests/Play/FlickerPlayTests).
        // Renderer 1 is the light one (no ambient occlusion); renderer 0 is the full one. Both are listed on the pipeline asset by the world importer.
        static readonly Settings[] Table =
        {
            new Settings { ShadowDistance = 30f, ShadowCascades = 1, DetailDistance = 0f, DetailDensity = 0f, TreeDistance = 1200f, LodBias = 0.4f, RenderScale = 0.6f, TerrainPixelError = 16f, Renderer = 1, Smoothing = TemporalAAQuality.Low, Sharpening = 0.25f },
            new Settings { ShadowDistance = 60f, ShadowCascades = 2, DetailDistance = 28f, DetailDensity = 0.4f, TreeDistance = 2200f, LodBias = 0.65f, RenderScale = 0.8f, TerrainPixelError = 10f, Renderer = 1, Smoothing = TemporalAAQuality.Low, Sharpening = 0.30f },
            new Settings { ShadowDistance = 130f, ShadowCascades = 3, DetailDistance = 50f, DetailDensity = 0.7f, TreeDistance = 3800f, LodBias = 1f, RenderScale = 1f, TerrainPixelError = 6f, Renderer = 0, Smoothing = TemporalAAQuality.Medium, Sharpening = 0.35f },
            new Settings { ShadowDistance = 220f, ShadowCascades = 4, DetailDistance = 80f, DetailDensity = 1f, TreeDistance = 5000f, LodBias = 1.4f, RenderScale = 1f, TerrainPixelError = 4f, Renderer = 0, Smoothing = TemporalAAQuality.High, Sharpening = 0.35f },
            new Settings { ShadowDistance = 320f, ShadowCascades = 4, DetailDistance = 120f, DetailDensity = 1f, TreeDistance = 7000f, LodBias = 2f, RenderScale = 1f, TerrainPixelError = 3f, Renderer = 0, Smoothing = TemporalAAQuality.VeryHigh, Sharpening = 0.35f },
        };
        static readonly string[] Names = { "Extra Low", "Low", "Medium", "High", "Ultra" };

        const string PrefKey = "Idukki.Quality";      // -1 = Auto, otherwise a Level
        const float MeasureSeconds = 3f, SettleSeconds = 1.5f, TooSlowFps = 27f, PlentyFps = 80f;

        public Level Current { get; private set; } = Level.Medium;
        public float Fps { get; private set; }
        /// <summary>True when the game picks the level itself from the measured frame rate.</summary>
        public bool Automatic => _automatic;
        public static QualityLevels Instance { get; private set; }
        public static string NameOf(Level level) => Names[(int)level];

        /// <summary>What a level means in plain figures, for the settings screen: name and value pairs.</summary>
        public static (string name, string value)[] Describe(Level level)
        {
            Settings s = Table[(int)level];
            return new[]
            {
                ("Shadows", "to " + Mathf.RoundToInt(s.ShadowDistance) + " m"),
                ("Grass", s.DetailDistance <= 0f ? "off" : "to " + Mathf.RoundToInt(s.DetailDistance) + " m"),
                ("Trees", "to " + (s.TreeDistance / 1000f).ToString("0.0") + " km"),
                ("Picture", Mathf.RoundToInt(s.RenderScale * 100f) + "% sharp"),
            };
        }

        bool _automatic, _steppedDown; float _clock, _settle = SettleSeconds * 2f; int _frames;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { Instance = new GameObject("Quality Levels").AddComponent<QualityLevels>(); DontDestroyOnLoad(Instance.gameObject); }

        void Start()
        {
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = 120;
            // -idukki-quality <1-5> forces a level for this run without saving it (build checks, bug reports).
            string[] args = System.Environment.GetCommandLineArgs(); int at = System.Array.IndexOf(args, "-idukki-quality");
            if (at >= 0 && at + 1 < args.Length && int.TryParse(args[at + 1], out int forced) && forced >= 1 && forced <= Table.Length) { Apply((Level)(forced - 1)); return; }
            int saved = PlayerPrefs.GetInt(PrefKey, -1);
            if (saved >= 0 && saved < Table.Length) Apply((Level)saved); else StartAutomatic();
        }

        /// <summary>Auto: begin from a level the graphics chip can plausibly manage, then let the measured frame rate correct it.</summary>
        void StartAutomatic()
        {
            string gpu = SystemInfo.graphicsDeviceName ?? "";
            bool integrated = gpu.Contains("Intel") || gpu.Contains("UHD") || gpu.Contains("Iris") || gpu.Contains("Vega") || SystemInfo.graphicsMemorySize < 1500;
            Diagnostics.GameLog.Note("graphics", "automatic level: '" + gpu + "' with " + SystemInfo.graphicsMemorySize + " MB, taken as a built-in chip: " + integrated + " (true starts at Low, false at Medium)");
            _automatic = true; _steppedDown = false; Apply(integrated ? Level.Low : Level.Medium);
        }

        void Update()
        {
            ToTerrains();
            if (_settle > 0f) { _settle -= Time.unscaledDeltaTime; _clock = 0f; _frames = 0; return; }       // ignore the frames spent loading or switching
            _clock += Time.unscaledDeltaTime; _frames++;
            if (_clock < MeasureSeconds) return;
            Fps = _frames / _clock; _clock = 0f; _frames = 0;
            if (!_automatic) return;
            if (Fps < TooSlowFps && Current > Level.ExtraLow) { _steppedDown = true; Apply(Current - 1); }
            else if (Fps > PlentyFps && Current < Level.High && !_steppedDown) Apply(Current + 1);      // never climb back after stepping down, or it would see-saw; Ultra is only ever chosen by hand
        }

        /// <summary>The player's choice from the settings panel: -1 for Auto, otherwise a level. Saved for next time.</summary>
        public void Choose(int choice)
        {
            Diagnostics.GameLog.Note("graphics", "the player chose level " + choice + " (-1 is automatic)");
            PlayerPrefs.SetInt(PrefKey, choice); PlayerPrefs.Save();
            if (choice < 0) StartAutomatic(); else { _automatic = false; Apply((Level)choice); }
        }

        // Squares of the world come with the richest setting and arrive all the time, the first one after the game has begun: each has to be given the level as it comes.
        // (Before this only what happened to be loaded when the level was chosen got it, and every level drew trees to five kilometres.)
        static readonly System.Collections.Generic.List<Terrain> Terrains = new System.Collections.Generic.List<Terrain>();
        void ToTerrains()
        {
            Settings s = Table[(int)Current]; Terrain.GetActiveTerrains(Terrains);
            foreach (Terrain t in Terrains) { if (t.treeDistance == s.TreeDistance && t.detailObjectDistance == s.DetailDistance && t.heightmapPixelError == s.TerrainPixelError) continue; t.detailObjectDistance = s.DetailDistance; t.detailObjectDensity = s.DetailDensity; t.treeDistance = s.TreeDistance; t.heightmapPixelError = s.TerrainPixelError; }
        }

        void Apply(Level level)
        {
            Current = level; Settings s = Table[(int)level]; _settle = SettleSeconds;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.shadowDistance = s.ShadowDistance; urp.shadowCascadeCount = s.ShadowCascades; urp.renderScale = s.RenderScale;
            }
            QualitySettings.lodBias = s.LodBias; Shader.SetGlobalFloat("_GrassReach", s.DetailDistance); Shader.SetGlobalFloat("_IdukkiFarViews", Current == Level.ExtraLow ? 1f : 3f);          // grass grows smaller towards the end of its range
            ToTerrains();
            Camera cam = Camera.main;
            if (cam && cam.TryGetComponent(out UniversalAdditionalCameraData data)) { data.antialiasing = AntialiasingMode.TemporalAntiAliasing; var smooth = data.taaSettings; smooth.quality = s.Smoothing; smooth.contrastAdaptiveSharpening = s.Sharpening; data.taaSettings = smooth; data.SetRenderer(s.Renderer); }
        }
    }
}
