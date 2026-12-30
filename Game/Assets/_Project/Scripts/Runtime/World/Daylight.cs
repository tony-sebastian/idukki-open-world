using System;
using Idukki.Core;
using Idukki.Rules.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.World
{
    /// <summary>
    /// The time of day: where the sun stands over Idukki and what light it gives, from a gold morning over a white noon to dusk, and a night with a moon, stars and lamps. A day of the game lasts an hour of the player's,
    /// forty minutes of it light. The sky photograph and the scene's own light are those of a forenoon, and that is how it still looks while the sun is high; everything else is worked out from there. Weather puts its clouds on top.
    /// </summary>
    [DefaultExecutionOrder(-60)]
    public sealed class Daylight : MonoBehaviour
    {
        public const float Latitude = SunAndMoon.Latitude, SunSouth = SunAndMoon.SunSouth, SolarNoon = SunAndMoon.SolarNoon, DayMinutes = DayClock.DayMinutes, NightMinutes = DayClock.NightMinutes, Dawn = DayClock.Dawn, Dusk = DayClock.Dusk, MorningHour = DayClock.MorningHour;

        /// <summary>The light of a moment, before any cloud.</summary>
        public struct Look { public Color Sun, Sky, Horizon, Ground, Haze; public float Strength, Shadow, Thick, Level; }

        public static Daylight Instance { get; private set; }
        /// <summary>0 by day, 1 at night: how much the lamps are wanted. Dark weather brings it on early.</summary>
        public static float Dark { get; private set; }

        [SerializeField] ReflectionProbe _probe;
        DayClock _clock = new DayClock(9.6f); float _ridge = -90f, _ridgeSeen = -90f, _look, _probeWait; bool _asked; Texture _photo; Light _light; static readonly RaycastHit[] None = new RaycastHit[1];

        /// <summary>Hours since midnight, 0 to 24.</summary>
        public float Hour { get => _clock.Hour; set { _clock.Set(value); _probeWait = 0f; } }
        /// <summary>Stands still when true: for tests, pictures and the story.</summary>
        public bool Held => _clock.Held;
        public bool IsNight => _clock.IsNight;
        /// <summary>People have gone to bed: 0 in the evening, 1 from about eleven until five.</summary>
        public float Late => _clock.Late;
        public string Clock => _clock.Text;

        public void Configure(ReflectionProbe probe) => _probe = probe;
        public void Hold(float hour) { Hour = hour; _clock.Hold(hour); }
        public void Release() => _clock.Release();
        /// <summary>Sleeps until the morning.</summary>
        public void ToMorning() { if (!Held) Hour = MorningHour; }

        /// <summary>The way to the sun at an hour: up is +Y, north +Z, east +X.</summary>
        public static Vector3 SunAt(float hour) => SunAndMoon.SunAt(hour).ToEngine();
        /// <summary>The moon is nearly full and stands where the sun is not: a night one can see in.</summary>
        public static Vector3 MoonAt(float hour) => SunAndMoon.MoonAt(hour).ToEngine();
        public static float Elevation(float hour) => SunAndMoon.Elevation(hour);

        /// <summary>The light at an hour, given the scene's own (that of the forenoon). The colours and strengths are the rule's: <c>Rules/World/HourLight</c>.</summary>
        public static Look LookAt(float hour, Look noon)
        {
            float e = Elevation(hour); bool moon = HourLight.ByMoon(e); Look l; System.Numerics.Vector3 sky = HourLight.Sky(e, noon.Sky.ToRule());
            l.Sky = sky.ToColour(); l.Horizon = HourLight.Horizon(e, noon.Horizon.ToRule()).ToColour(); l.Ground = HourLight.Ground(e, noon.Ground.ToRule()).ToColour(); l.Haze = HourLight.Haze(e, noon.Haze.ToRule()).ToColour(); l.Level = HourLight.Level(sky, noon.Sky.ToRule());
            l.Sun = moon ? HourLight.Moonlight.ToColour() : HourLight.SunColour(e, noon.Sun.ToRule()).ToColour(); l.Strength = moon ? HourLight.MoonStrength(e, MoonAt(hour).y) : HourLight.SunStrength(e);
            l.Shadow = noon.Shadow; l.Thick = HourLight.MorningMist(hour); return l;
        }

        static readonly int SunId = Shader.PropertyToID("_SkySun"), MoonId = Shader.PropertyToID("_SkyMoon"), DayId = Shader.PropertyToID("_SkyDay"), ZenithId = Shader.PropertyToID("_SkyZenith"), LowId = Shader.PropertyToID("_SkyLow"), GlowId = Shader.PropertyToID("_SkyGlow"), LightId = Shader.PropertyToID("_SkyLight"), NightId = Shader.PropertyToID("_IdukkiNight");

        void Awake() { Instance = this; QualitySettings.realtimeReflectionProbes = true;          // off in the project's quality settings, and then a probe never draws
            _photo = RenderSettings.customReflectionTexture; _clock = new DayClock(SaveGame.Current.Hour); }
        void OnDestroy() { if (Instance == this) Instance = null; Dark = 0f; Shader.SetGlobalVector(SunId, Vector4.zero); Shader.SetGlobalVector(NightId, Vector4.zero); if (_photo) RenderSettings.customReflectionTexture = _photo; }

        void Update()
        {
            float dt = Time.deltaTime; if (!Held && dt > 0f) { _clock.Step(dt); SaveGame.Current.Hour = _clock.Hour; }
            float e = Elevation(_clock.Hour); Vector3 sun = SunAt(_clock.Hour), moon = MoonAt(_clock.Hour); if (!_light) _light = RenderSettings.sun; bool byMoon = HourLight.ByMoon(e); if (_light) _light.transform.rotation = Quaternion.LookRotation(-(byMoon ? moon : sun), Vector3.up);
            Weather weather = Weather.Instance; Dark = HourLight.Dark(e, weather ? weather.Darkness : 0f);
            if (_ridgeSeen != _ridge) _ridgeSeen = Mathf.MoveTowards(_ridgeSeen, _ridge, dt * 3f); if ((_look -= dt) <= 0f && !byMoon) { _look = 1f; Ridge(sun, e); }
            // The sky: the photograph alone while the sun is high, painted from its clouds when it is low.
            float photo = HourLight.Photograph(e), stars = HourLight.Stars(e); Shader.SetGlobalVector(SunId, new Vector4(sun.x, sun.y, sun.z, 1f)); Shader.SetGlobalVector(MoonId, new Vector4(moon.x, moon.y, moon.z, HourLight.MoonShows(e)));
            Shader.SetGlobalVector(DayId, new Vector4(photo, HourLight.SkyBrightness(e), stars, HourLight.StarsTurned(_clock.Gone) * Mathf.Deg2Rad)); Shader.SetGlobalVector(ZenithId, HourLight.Zenith(e).ToColour()); Shader.SetGlobalVector(LowId, HourLight.Low(e).ToColour()); Shader.SetGlobalVector(GlowId, HourLight.Glow(e).ToColour());
            Shader.SetGlobalVector(LightId, HourLight.Lit(e).ToEngine());
            Shader.SetGlobalVector(NightId, new Vector4(Mathf.SmoothStep(0f, 1f, Dark), Late, 0f, 0f)); Reflect(photo, dt);
        }

        /// <summary>The sun goes behind the hills before it sets. How much of it reaches the place where the player is; a little always stays, because farther slopes still have it.</summary>
        public float Reaches => HourLight.Reaches(Elevation(_clock.Hour), _ridgeSeen);

        void Ridge(Vector3 sun, float e)
        {
            Camera eye = Camera.main; if (!eye || e > 40f) { _ridge = -90f; return; } Vector3 from = eye.transform.position, flat = new Vector3(sun.x, 0f, sun.z).normalized; float best = -5f; for (float d = 90f; d < 4200f; d *= 1.13f) if (Ground.TryHeight(from + flat * d, out float h)) best = Mathf.Max(best, Mathf.Atan2(h + (d > 300f ? 9f : 0f) - from.y, d) * Mathf.Rad2Deg);
            bool first = _ridge <= -89f; _ridge = best; if (first) _ridgeSeen = best;
        }

        // Water, paint and glass mirror the sky. By day it is the photograph's; at other hours a small picture of the sky, drawn anew every few seconds, one side a frame.
        void Reflect(float photo, float dt)
        {
            if (!_probe) return; if (photo >= 1f) { if (_photo && RenderSettings.customReflectionTexture != _photo) RenderSettings.customReflectionTexture = _photo; _asked = false; return; }
            if (_asked) { if (_probe.realtimeTexture && RenderSettings.customReflectionTexture != _probe.realtimeTexture) RenderSettings.customReflectionTexture = _probe.realtimeTexture; }
            if ((_probeWait -= dt) > 0f) return; _probeWait = 5f; _probe.RenderProbe(); _asked = true;
        }
    }
}
