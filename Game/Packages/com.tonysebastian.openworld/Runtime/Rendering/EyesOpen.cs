using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace OpenWorld.Rendering
{
    /// <summary>His eyes open under dark cloud: the picture's exposure on top of the scene's own. How far is a rule (Rules/World/Overcast).</summary>
    public static partial class EyesOpen
    {
        [AutoStaticsCleanup]
        static Volume s_volume;

        [AutoStaticsCleanup]
        static float s_own;

        /// <param name="stops">How many stops more than the scene has.</param>
        public static void Show(float stops)
        {
            if (!s_volume)
            {
                s_own = OfTheScene();
                s_volume = new GameObject("Eyes Open").AddComponent<Volume>();
                s_volume.isGlobal = true;
                s_volume.priority = 4f;
                s_volume.profile.Add<ColorAdjustments>();
            }

            s_volume.enabled = stops > 0.005f;
            if (s_volume.enabled && s_volume.profile.TryGet(out ColorAdjustments picture))
            {
                picture.postExposure.Override(s_own + stops);
            }
        }

        static float OfTheScene()
        {
            foreach (Volume volume in Object.FindObjectsByType<Volume>())
            {
                if (volume.isGlobal && volume.sharedProfile && volume.sharedProfile.TryGet(out ColorAdjustments picture))
                {
                    return picture.postExposure.value;
                }
            }

            return 0f;
        }
    }
}
