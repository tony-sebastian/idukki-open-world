using OpenWorld.Rules.World;
using UnityEngine;

namespace OpenWorld.World
{
    /// <summary>
    /// The sky that water, paint and glass mirror. By day it is the photograph's; at other hours a small picture of the sky, drawn anew every few seconds,
    /// one side a frame.
    /// </summary>
    sealed class MirroredSky
    {
        const float DrawnEvery = 5f;

        readonly ReflectionProbe _probe;
        readonly Texture _photo;
        float _wait;
        bool _asked;

        public MirroredSky(ReflectionProbe probe)
        {
            _probe = probe;
            _photo = RenderSettings.customReflectionTexture;
            QualitySettings.realtimeReflectionProbes = true; // off in the project's quality settings, and then a probe never draws
        }

        /// <summary>The hour has jumped: what was drawn is of another one.</summary>
        public void DrawAtOnce() => _wait = 0f;

        public void Step(float height, float dt)
        {
            if (!_probe)
            {
                return;
            }

            if (HourLight.Photograph(height) >= 1f)
            {
                Mirror(_photo);
                _asked = false;
                return;
            }

            if (_asked)
            {
                Mirror(_probe.realtimeTexture);
            }

            _wait -= dt;
            if (_wait > 0f)
            {
                return;
            }

            _wait = DrawnEvery;
            _probe.RenderProbe();
            _asked = true;
        }

        public void Restore() => Mirror(_photo);

        static void Mirror(Texture sky)
        {
            if (sky && RenderSettings.customReflectionTexture != sky)
            {
                RenderSettings.customReflectionTexture = sky;
            }
        }
    }
}
