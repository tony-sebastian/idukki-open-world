using OpenWorld.Rules.Picture;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace OpenWorld.Rendering
{
    /// <summary>The glow round what is very bright (bloom), as the graphics level wants it: on a phone it is made from a quarter of the picture, or left
    /// out.</summary>
    public static class Glow
    {
        public static void Set(PictureLevel level)
        {
            foreach (Volume volume in Object.FindObjectsByType<Volume>())
            {
                if (!volume.isGlobal || !volume.profile.TryGet(out Bloom bloom))
                {
                    continue;
                }

                bloom.active = level.Glow > 0;
                bloom.downscale.Override(level.Glow > 1 ? BloomDownscaleMode.Half : BloomDownscaleMode.Quarter);
                bloom.maxIterations.Override(level.Glow > 1 ? 6 : 3);
            }
        }
    }
}
