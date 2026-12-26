using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Idukki.Rendering
{
    /// <summary>
    /// Graphics quality: five levels (Extra Low to Ultra), a settings panel to choose one (F2), and an Auto mode that measures the
    /// frame rate and steps down until the game runs smoothly. The choice is remembered between sessions.
    /// Each level only changes how far and how densely things are drawn; nothing in the world itself changes.
    /// </summary>
    public sealed class QualityLevels : MonoBehaviour
    {
        public enum Level { ExtraLow, Low, Medium, High, Ultra }

        struct Settings
        {
            public float ShadowDistance, DetailDistance, DetailDensity, TreeDistance, LodBias, RenderScale, TerrainPixelError;
            public int ShadowCascades, Renderer; public AntialiasingMode Antialiasing;
        }

        // Shadows are the largest cost: every cascade draws the forest again. Grass is second, then the resolution itself.
        // Renderer 1 is the light one (no ambient occlusion); renderer 0 is the full one. Both are listed on the pipeline asset by the world importer.
        static readonly Settings[] Table =
        {
            new Settings { ShadowDistance = 30f, ShadowCascades = 1, DetailDistance = 0f, DetailDensity = 0f, TreeDistance = 1200f, LodBias = 0.4f, RenderScale = 0.6f, TerrainPixelError = 16f, Renderer = 1, Antialiasing = AntialiasingMode.None },
            new Settings { ShadowDistance = 60f, ShadowCascades = 2, DetailDistance = 28f, DetailDensity = 0.4f, TreeDistance = 2200f, LodBias = 0.65f, RenderScale = 0.8f, TerrainPixelError = 10f, Renderer = 1, Antialiasing = AntialiasingMode.FastApproximateAntialiasing },
            new Settings { ShadowDistance = 130f, ShadowCascades = 3, DetailDistance = 50f, DetailDensity = 0.7f, TreeDistance = 3800f, LodBias = 1f, RenderScale = 1f, TerrainPixelError = 6f, Renderer = 0, Antialiasing = AntialiasingMode.FastApproximateAntialiasing },
            new Settings { ShadowDistance = 220f, ShadowCascades = 4, DetailDistance = 80f, DetailDensity = 1f, TreeDistance = 5000f, LodBias = 1.4f, RenderScale = 1f, TerrainPixelError = 4f, Renderer = 0, Antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing },
            new Settings { ShadowDistance = 320f, ShadowCascades = 4, DetailDistance = 120f, DetailDensity = 1f, TreeDistance = 7000f, LodBias = 2f, RenderScale = 1f, TerrainPixelError = 3f, Renderer = 0, Antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing },
        };
        static readonly string[] Names = { "Extra Low", "Low", "Medium", "High", "Ultra" };

        const string PrefKey = "Idukki.Quality";      // -1 = Auto, otherwise a Level
        const float MeasureSeconds = 3f, SettleSeconds = 1.5f, TooSlowFps = 27f, PlentyFps = 80f;

        public Level Current { get; private set; } = Level.Medium;
        public float Fps { get; private set; }
        /// <summary>True while the settings panel is on screen; the camera then frees the mouse pointer.</summary>
        public static bool PanelOpen { get; private set; }

        bool _automatic, _steppedDown, _panel; float _clock, _settle = SettleSeconds * 2f; int _frames; GUIStyle _label, _title;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() => new GameObject("Quality Levels").AddComponent<QualityLevels>();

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
            _automatic = true; _steppedDown = false; Apply(integrated ? Level.Low : Level.Medium);
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.f2Key.wasPressedThisFrame) { _panel = !_panel; PanelOpen = _panel; }
                if (_panel)
                {
                    if (kb.digit0Key.wasPressedThisFrame) Choose(-1);
                    for (int i = 0; i < Table.Length; i++) if (kb[Key.Digit1 + i].wasPressedThisFrame) Choose(i);
                }
            }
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
            PlayerPrefs.SetInt(PrefKey, choice); PlayerPrefs.Save();
            if (choice < 0) StartAutomatic(); else { _automatic = false; Apply((Level)choice); }
        }

        void Apply(Level level)
        {
            Current = level; Settings s = Table[(int)level]; _settle = SettleSeconds;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.shadowDistance = s.ShadowDistance; urp.shadowCascadeCount = s.ShadowCascades; urp.renderScale = s.RenderScale;
            }
            QualitySettings.lodBias = s.LodBias;
            foreach (Terrain t in Terrain.activeTerrains)
            {
                t.detailObjectDistance = s.DetailDistance; t.detailObjectDensity = s.DetailDensity; t.treeDistance = s.TreeDistance; t.heightmapPixelError = s.TerrainPixelError;
            }
            Camera cam = Camera.main;
            if (cam && cam.TryGetComponent(out UniversalAdditionalCameraData data)) { data.antialiasing = s.Antialiasing; data.SetRenderer(s.Renderer); }
        }

        void OnGUI()
        {
            _label ??= new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.UpperRight, normal = { textColor = Color.white } };
            _title ??= new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
            string fps = Fps > 0f ? Mathf.RoundToInt(Fps) + " fps" : "measuring";
            GUI.Label(new Rect(Screen.width - 520, 14, 500, 24), "Graphics: " + Names[(int)Current] + (_automatic ? " (auto)" : "") + "   " + fps + "   F2 settings", _label);
            if (!_panel) return;

            const float w = 340f, row = 40f; float h = 70f + row * (Table.Length + 1) + 34f; var box = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
            GUI.Box(box, GUIContent.none); GUI.Box(box, GUIContent.none);
            GUI.Label(new Rect(box.x + 20, box.y + 14, w - 40, 28), "Graphics quality", _title);
            float y = box.y + 54f;
            if (Button(box.x + 20, y, w - 40, "0   Auto (picks for this PC)", _automatic)) Choose(-1);
            for (int i = Table.Length - 1; i >= 0; i--)
            {
                y += row;
                if (Button(box.x + 20, y, w - 40, (i + 1) + "   " + Names[i], !_automatic && (int)Current == i)) Choose(i);
            }
            GUI.Label(new Rect(box.x + 20, y + row + 4, w - 40, 24), "Now: " + fps + "    F2 closes", new GUIStyle(GUI.skin.label) { fontSize = 14, normal = { textColor = Color.white } });
        }

        static bool Button(float x, float y, float width, string text, bool selected)
        {
            Color old = GUI.backgroundColor; if (selected) GUI.backgroundColor = new Color(0.35f, 0.85f, 0.45f);
            bool pressed = GUI.Button(new Rect(x, y, width, 34f), text); GUI.backgroundColor = old; return pressed;
        }
    }
}
