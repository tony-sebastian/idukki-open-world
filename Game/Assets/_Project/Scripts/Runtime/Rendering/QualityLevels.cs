using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Idukki.Rendering
{
    /// <summary>
    /// Four quality levels and the logic that picks one. The game starts on Medium, measures its own frame rate and steps down
    /// until it runs smoothly (or up, once, if there is plenty to spare). F2 chooses a level by hand and stops the automatic choice.
    /// Each level only changes how far and how densely things are drawn; nothing in the world itself changes.
    /// </summary>
    public sealed class QualityLevels : MonoBehaviour
    {
        public enum Level { VeryLow, Low, Medium, High }

        struct Settings
        {
            public float ShadowDistance, DetailDistance, DetailDensity, TreeDistance, BillboardStart, LodBias, RenderScale, TerrainPixelError;
            public int ShadowCascades; public AntialiasingMode Antialiasing;
        }

        // Shadows are the largest cost: every cascade draws the forest again. Grass is second, then the resolution itself.
        static readonly Settings[] Table =
        {
            new Settings { ShadowDistance = 35f, ShadowCascades = 1, DetailDistance = 0f, DetailDensity = 0f, TreeDistance = 1400f, BillboardStart = 35f, LodBias = 0.45f, RenderScale = 0.67f, TerrainPixelError = 14f, Antialiasing = AntialiasingMode.None },
            new Settings { ShadowDistance = 70f, ShadowCascades = 2, DetailDistance = 32f, DetailDensity = 0.45f, TreeDistance = 2500f, BillboardStart = 60f, LodBias = 0.7f, RenderScale = 0.8f, TerrainPixelError = 9f, Antialiasing = AntialiasingMode.FastApproximateAntialiasing },
            new Settings { ShadowDistance = 140f, ShadowCascades = 3, DetailDistance = 55f, DetailDensity = 0.75f, TreeDistance = 4000f, BillboardStart = 90f, LodBias = 1f, RenderScale = 1f, TerrainPixelError = 6f, Antialiasing = AntialiasingMode.FastApproximateAntialiasing },
            new Settings { ShadowDistance = 240f, ShadowCascades = 4, DetailDistance = 85f, DetailDensity = 1f, TreeDistance = 5000f, BillboardStart = 140f, LodBias = 1.4f, RenderScale = 1f, TerrainPixelError = 4f, Antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing },
        };

        const float MeasureSeconds = 3f, SettleSeconds = 1.5f, TooSlowFps = 27f, PlentyFps = 80f;

        public Level Current { get; private set; } = Level.Medium;
        public float Fps { get; private set; }

        bool _automatic = true, _steppedDown; float _clock, _settle = SettleSeconds * 2f; int _frames; GUIStyle _style;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() => new GameObject("Quality Levels").AddComponent<QualityLevels>();

        void Start() { QualitySettings.vSyncCount = 0; Application.targetFrameRate = 120; Apply(Current); }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.f2Key.wasPressedThisFrame) { _automatic = false; Apply((Level)(((int)Current + 1) % Table.Length)); }

            if (_settle > 0f) { _settle -= Time.unscaledDeltaTime; _clock = 0f; _frames = 0; return; }       // ignore the frames spent loading or switching
            _clock += Time.unscaledDeltaTime; _frames++;
            if (_clock < MeasureSeconds) return;
            Fps = _frames / _clock; _clock = 0f; _frames = 0;
            if (!_automatic) return;
            if (Fps < TooSlowFps && Current > Level.VeryLow) { _steppedDown = true; Apply(Current - 1); }
            else if (Fps > PlentyFps && Current < Level.High && !_steppedDown) Apply(Current + 1);      // never climb back after stepping down, or it would see-saw
            else _automatic = false;                                                                      // settled: stop changing things under the player
        }

        public void Apply(Level level)
        {
            Current = level; Settings s = Table[(int)level]; _settle = SettleSeconds;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.shadowDistance = s.ShadowDistance; urp.shadowCascadeCount = s.ShadowCascades; urp.renderScale = s.RenderScale;
            }
            QualitySettings.lodBias = s.LodBias;
            foreach (Terrain t in Terrain.activeTerrains)
            {
                t.detailObjectDistance = s.DetailDistance; t.detailObjectDensity = s.DetailDensity; t.treeDistance = s.TreeDistance;
                t.treeBillboardDistance = s.BillboardStart; t.heightmapPixelError = s.TerrainPixelError;
            }
            Camera cam = Camera.main;
            if (cam && cam.TryGetComponent(out UniversalAdditionalCameraData data)) data.antialiasing = s.Antialiasing;
        }

        void OnGUI()
        {
            _style ??= new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.UpperRight, normal = { textColor = Color.white } };
            string text = "Quality: " + Current + (_automatic ? " (auto)" : "") + "   " + (Fps > 0f ? Mathf.RoundToInt(Fps) + " fps" : "measuring") + "   F2 change";
            GUI.Label(new Rect(Screen.width - 520, 14, 500, 24), text, _style);
        }
    }
}
