using OpenWorld.Core;
using OpenWorld.Rules.World;
using UnityEngine;

namespace OpenWorld.World
{
    /// <summary>What the sky's shader is told: the photograph alone while the sun is high, painted from its clouds when it is low, stars and a moon at
    /// night.</summary>
    static class PaintedSky
    {
        static readonly int SunId = Shader.PropertyToID("_SkySun");
        static readonly int MoonId = Shader.PropertyToID("_SkyMoon");
        static readonly int DayId = Shader.PropertyToID("_SkyDay");
        static readonly int ZenithId = Shader.PropertyToID("_SkyZenith");
        static readonly int LowId = Shader.PropertyToID("_SkyLow");
        static readonly int GlowId = Shader.PropertyToID("_SkyGlow");
        static readonly int LightId = Shader.PropertyToID("_SkyLight");
        static readonly int NightId = Shader.PropertyToID("_IdukkiNight");

        /// <param name="height">The sun's, in degrees.</param>
        /// <param name="gone">Hours of the game so far: the stars turn by them.</param>
        public static void Paint(float height, Vector3 sun, Vector3 moon, double gone)
        {
            var day = new Vector4(
                HourLight.Photograph(height),
                HourLight.SkyBrightness(height),
                HourLight.Stars(height),
                HourLight.StarsTurned(gone) * Mathf.Deg2Rad
            );
            Shader.SetGlobalVector(SunId, new Vector4(sun.x, sun.y, sun.z, 1f));
            Shader.SetGlobalVector(MoonId, new Vector4(moon.x, moon.y, moon.z, HourLight.MoonShows(height)));
            Shader.SetGlobalVector(DayId, day);
            Shader.SetGlobalVector(ZenithId, HourLight.Zenith(height).ToColour());
            Shader.SetGlobalVector(LowId, HourLight.Low(height).ToColour());
            Shader.SetGlobalVector(GlowId, HourLight.Glow(height).ToColour());
            Shader.SetGlobalVector(LightId, HourLight.Lit(height).ToEngine());
        }

        /// <summary>The lamps burn, and people have gone to bed.</summary>
        public static void Night(float dark, float late) =>
            Shader.SetGlobalVector(NightId, new Vector4(Mathf.SmoothStep(0f, 1f, dark), late, 0f, 0f));

        public static void Clear()
        {
            Shader.SetGlobalVector(SunId, Vector4.zero);
            Shader.SetGlobalVector(NightId, Vector4.zero);
        }
    }
}
