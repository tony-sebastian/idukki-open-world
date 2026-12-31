using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Rendering;
using How = UnityEngine.Rendering.Universal.ScreenSpaceReflectionVolumeSettings;

namespace Idukki.Rendering
{
    /// <summary>
    /// What stands by a wet road is seen in it: Unity's own screen reflections (a feature of PC_Renderer), switched on while the roads are wet and the
    /// graphics level has them. Dry they cost nothing: nothing is drawn for them.
    /// </summary>
    public static partial class WetMirror
    {
        [AutoStaticsCleanup]
        static int s_care = -1;

        [AutoStaticsCleanup]
        static Volume s_volume;

        public static void Show(bool wet)
        {
            int care = wet && QualityLevels.Instance ? QualityLevels.Instance.Now.WetRoads : 0;
            if (care == s_care && s_volume)
            {
                return;
            }

            s_care = care;
            How how = Settings();
            how.mode.Override(care > 0 ? How.ReflectionMode.OpaquesOnly : How.ReflectionMode.Disabled);
            how.resolution.Override(care > 1 ? How.Resolution.Half : How.Resolution.Quarter);
            how.maxRaySteps.Override(care > 1 ? 32 : 16);
        }

        // A volume of its own, so that the scene's (sky, colours) stays as it was made.
        static How Settings()
        {
            if (s_volume)
            {
                s_volume.profile.TryGet(out How there);
                return there;
            }

            s_volume = new GameObject("Wet Mirror").AddComponent<Volume>();
            s_volume.isGlobal = true;
            s_volume.priority = 5f;
            How how = s_volume.profile.Add<How>();
            how.marchingMethod.Override(How.MarchingMethod.Linear);
            how.upscalingMethod.Override(How.UpscalingMethod.Bilinear);
            how.roughnessFilter.Override(How.RoughReflectionsQuality.BoxBlur);
            how.hitRefinementSteps.Override(4);
            how.maxRayLength.Override(24f);
            how.objectThickness.Override(0.325f);
            how.finalThicknessMultiplier.Override(0.08f);
            how.minimumSmoothness.Override(0.42f);
            how.smoothnessFadeStart.Override(0.8f);
            return how;
        }
    }
}
