using OpenWorld.Rules.World;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace OpenWorld.Rendering
{
    /// <summary>
    /// Light in the air: sunbeams between the trees on a hazy morning or after rain (shader OpenWorld/AirLight, made at a quarter of the size). How strong is a
    /// rule (<see cref="SunInTheAir"/>); with none, or on a level without it, nothing is drawn for it.
    /// </summary>
    public sealed partial class AirLight : ScriptableRendererFeature
    {
        [SerializeField]
        Shader _shader;

        Material _material;
        Beams _beams;

        /// <summary>At how many places along each ray the shadows are asked.</summary>
        [AutoStaticsCleanup]
        public static int Steps { get; set; }

        public void Configure(Shader shader) => _shader = shader;

        public override void Create() => _beams = new Beams { renderPassEvent = RenderPassEvent.BeforeRenderingTransparents };

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (OpenWorld.Core.Drawn.Beams <= 0f || Steps < 1 || !_shader || renderingData.cameraData.cameraType != CameraType.Game)
            {
                return;
            }

            if (!_material)
            {
                _material = CoreUtils.CreateEngineMaterial(_shader);
            }

            _beams.Material = _material;
            _beams.ConfigureInput(ScriptableRenderPassInput.Depth);
            renderer.EnqueuePass(_beams);
        }

        protected override void Dispose(bool disposing)
        {
            CoreUtils.Destroy(_material);
            base.Dispose(disposing);
        }

        sealed class Beams : ScriptableRenderPass
        {
            const int Smaller = 4;
            const float Golden = 0.618034f; // each picture begins its rays elsewhere, and no two alike for long
            static readonly int How = Shader.PropertyToID("_AirLight");

            public Material Material { get; set; }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                var shown = frameData.Get<UniversalResourceData>();
                var eye = frameData.Get<UniversalCameraData>();
                if (shown.isActiveTargetBackBuffer || !shown.mainShadowsTexture.IsValid())
                {
                    return;
                }

                Material.SetVector(
                    How,
                    new Vector4(
                        OpenWorld.Core.Drawn.Beams,
                        SunInTheAir.Reach(eye.maxShadowDistance),
                        Steps,
                        Mathf.Repeat(Time.frameCount * Golden, 1f)
                    )
                );
                RenderTextureDescriptor small = eye.cameraTargetDescriptor;
                small.width = Mathf.Max(1, small.width / Smaller);
                small.height = Mathf.Max(1, small.height / Smaller);
                small.graphicsFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R16G16_SFloat;
                small.depthStencilFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.None;
                small.msaaSamples = 1;
                TextureHandle air = UniversalRenderer.CreateRenderGraphTexture(
                    renderGraph,
                    small,
                    "_AirLightSmall",
                    false,
                    FilterMode.Bilinear
                );
                using (var step = renderGraph.AddRasterRenderPass("Light in the air", out Drawn drawn))
                {
                    drawn.Material = Material;
                    drawn.From = shown.cameraDepthTexture;
                    drawn.Pass = 0;
                    step.UseTexture(shown.cameraDepthTexture);
                    step.UseTexture(shown.mainShadowsTexture);
                    step.SetRenderAttachment(air, 0);
                    step.SetRenderFunc(static (Drawn d, RasterGraphContext to) => Draw(d, to));
                }

                using (var step = renderGraph.AddRasterRenderPass("Light in the air, laid over", out Drawn drawn))
                {
                    drawn.Material = Material;
                    drawn.From = air;
                    drawn.Pass = 1;
                    step.UseTexture(air);
                    step.UseTexture(shown.cameraDepthTexture);
                    step.SetRenderAttachment(shown.activeColorTexture, 0);
                    step.SetRenderFunc(static (Drawn d, RasterGraphContext to) => Draw(d, to));
                }
            }

            static void Draw(Drawn d, RasterGraphContext to) =>
                Blitter.BlitTexture(to.cmd, d.From, new Vector4(1f, 1f, 0f, 0f), d.Material, d.Pass);
        }

        sealed class Drawn
        {
            public Material Material { get; set; }
            public TextureHandle From { get; set; }
            public int Pass { get; set; }
        }
    }
}
