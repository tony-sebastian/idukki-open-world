using Idukki.Core;
using Idukki.Rules.Picture;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Idukki.Rendering
{
    /// <summary>
    /// What moves fast is blurred a little in the way it goes, as a film camera sees it: wheels, a jeep going by, the roadside from a seat. Only on the higher
    /// levels, which work out how each thing moves anyway, for smooth edges; and only if the player wants it (Settings, Graphics).
    /// </summary>
    public static class MovingBlur
    {
        const float Furthest = 0.03f; // of the picture's width: quick turns of the head must stay clear

        public static void Set(PictureLevel level)
        {
            foreach (Volume volume in Object.FindObjectsByType<Volume>())
            {
                if (!volume.isGlobal || !volume.sharedProfile || !volume.sharedProfile.Has<Bloom>())
                {
                    continue;
                }

                VolumeProfile now = volume.profile;
                if (!now.TryGet(out MotionBlur blur))
                {
                    blur = now.Add<MotionBlur>();
                }

                bool wanted = level.Blur > 0f && GameSettings.MovingBlur;
                blur.active = wanted;
                blur.mode.Override(MotionBlurMode.CameraAndObjects);
                blur.quality.Override(MotionBlurQuality.Low);
                blur.intensity.Override(level.Blur);
                blur.clamp.Override(Furthest);
            }
        }
    }
}
