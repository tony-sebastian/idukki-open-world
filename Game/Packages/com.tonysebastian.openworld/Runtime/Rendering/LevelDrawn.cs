using System.Collections.Generic;
using OpenWorld.Rules.Picture;
using OpenWorld.World;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace OpenWorld.Rendering
{
    /// <summary>Hands a level of graphics (Rules/Picture/PictureLevel) to the engine: to its settings, its pipeline, the ground, the forest, the eye.</summary>
    sealed partial class LevelDrawn
    {
        const float SeesEachFor = 1f;

        [AutoStaticsCleanup]
        static readonly List<Terrain> s_terrains = new List<Terrain>();

        bool _saw;

        /// <summary>
        /// A computer's low levels draw with another renderer, and for its first picture every surface's program is made anew: most of a second on his Mac,
        /// at the moment Auto went down (P-0149). So both are used behind the game's name before Auto may need the other.
        /// </summary>
        /// <returns>That is over: what is right now has to be set again.</returns>
        public bool SeesBoth(bool now)
        {
            bool over = _saw && !now;
            _saw = now;
            if (now && Camera.main && Camera.main.TryGetComponent(out UniversalAdditionalCameraData data))
            {
                data.SetRenderer(Time.unscaledTime % SeesEachFor < SeesEachFor * 0.5f ? 1 : 0);
            }

            return over;
        }

        public static void Sharp(PictureLevel l, float share)
        {
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.renderScale = l.ScaleOn(Screen.height) * share;
            }
        }

        /// <summary>
        /// Squares of the world come with the richest setting and arrive all the time, the first one after the game has begun: each has to
        /// be given the level as it comes.
        /// </summary>
        public static void ToTerrains(PictureLevel l)
        {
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

        /// <param name="level">Its number, 0 for the lowest.</param>
        public static void Is(PictureLevel l, int level, float sharpness)
        {
            Application.targetFrameRate = l.Rate;
            QualitySettings.lodBias = l.Detail;
            QualitySettings.meshLodThreshold = l.ShapeError;
            Shader.SetGlobalFloat("_GrassReach", l.Grass); // grass thins out towards the end of its range
            Shader.SetGlobalFloat("_GrassWider", l.GrassWider);
            Shader.SetGlobalFloat("_IdukkiFarViews", level == 0 ? 1f : 3f);
            Shader.SetGlobalFloat("_IdukkiMirrorSteps", l.MirrorSteps);
            ToTerrains(l);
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
                Sharp(l, sharpness);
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
            data.SetRenderer(l.Light && !QualityLevels.Phone ? 1 : 0); // (a phone's pipeline, Mobile_RPAsset, has the light one only)
        }
    }
}
