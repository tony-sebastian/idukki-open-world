using System;
using Idukki.Core;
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
        public const float Latitude = 9.85f, SunSouth = -12f, SolarNoon = 12.35f, DayMinutes = 40f, NightMinutes = 20f, Dawn = 6f, Dusk = 18.5f, MorningHour = 6.6f;

        /// <summary>The light of a moment, before any cloud.</summary>
        public struct Look { public Color Sun, Sky, Horizon, Ground, Haze; public float Strength, Shadow, Thick, Level; }

        public static Daylight Instance { get; private set; }
        /// <summary>0 by day, 1 at night: how much the lamps are wanted. Dark weather brings it on early.</summary>
        public static float Dark { get; private set; }

        [SerializeField] ReflectionProbe _probe;
        float _hour = 9.6f, _ridge = -90f, _ridgeSeen = -90f, _look, _probeWait; double _gone; bool _asked; Texture _photo; Light _light; static readonly RaycastHit[] None = new RaycastHit[1];

        /// <summary>Hours since midnight, 0 to 24.</summary>
        public float Hour { get => _hour; set { _gone += Mathf.Repeat(value - _hour, 24f); _hour = Mathf.Repeat(value, 24f); _probeWait = 0f; } }
        /// <summary>Stands still when true: for tests, pictures and the story.</summary>
        public bool Held { get; private set; }
        public bool IsNight => Elevation(_hour) < -3f;
        /// <summary>People have gone to bed: 0 in the evening, 1 from about eleven until five.</summary>
        public float Late => _hour > 12f ? Mathf.InverseLerp(20.5f, 23.3f, _hour) : 1f - Mathf.InverseLerp(4.6f, 5.8f, _hour);
        public string Clock { get { int m = (int)(_hour * 60f) / 5 * 5, h = m / 60; return $"{(h + 11) % 12 + 1}:{m % 60:00} {(h < 12 ? "am" : "pm")}"; } }

        public void Configure(ReflectionProbe probe) => _probe = probe;
        public void Hold(float hour) { Hour = hour; Held = true; }
        public void Release() => Held = false;
        /// <summary>Sleeps until the morning.</summary>
        public void ToMorning() { if (!Held) Hour = MorningHour; }

        /// <summary>The way to the sun at an hour: up is +Y, north +Z, east +X.</summary>
        public static Vector3 SunAt(float hour)
        {
            float turn = (hour - SolarNoon) * 15f * Mathf.Deg2Rad, lat = Latitude * Mathf.Deg2Rad, dec = SunSouth * Mathf.Deg2Rad; return new Vector3(-Mathf.Cos(dec) * Mathf.Sin(turn), Mathf.Sin(lat) * Mathf.Sin(dec) + Mathf.Cos(lat) * Mathf.Cos(dec) * Mathf.Cos(turn), Mathf.Cos(lat) * Mathf.Sin(dec) - Mathf.Sin(lat) * Mathf.Cos(dec) * Mathf.Cos(turn)).normalized;
        }
        /// <summary>The moon is nearly full and stands where the sun is not: a night one can see in.</summary>
        public static Vector3 MoonAt(float hour) { Vector3 s = SunAt(Mathf.Repeat(hour + 11.4f, 24f)); return new Vector3(s.x, s.y * 0.96f, s.z + 0.34f).normalized; }
        public static float Elevation(float hour) => Mathf.Asin(SunAt(hour).y) * Mathf.Rad2Deg;

        // By the height of the sun in degrees. The last row is the scene's own light, whatever that is.
        static readonly float[] At = { -18f, -9f, -4f, 0f, 4f, 10f, 20f, 35f };
        static Color C(float r, float g, float b) => new Color(r, g, b, 1f);
        static readonly Color[] Sky = { C(.060f, .084f, .150f), C(.095f, .125f, .215f), C(.165f, .19f, .30f), C(.32f, .32f, .43f), C(.48f, .46f, .52f), C(.60f, .59f, .62f), C(.80f, .80f, .82f) };
        static readonly Color[] Horizon = { C(.042f, .057f, .100f), C(.072f, .086f, .140f), C(.19f, .16f, .185f), C(.42f, .31f, .27f), C(.48f, .37f, .28f), C(.58f, .50f, .42f), C(.66f, .62f, .58f) };
        static readonly Color[] Bounce = { C(.018f, .023f, .030f), C(.022f, .027f, .034f), C(.030f, .030f, .030f), C(.08f, .07f, .05f), C(.17f, .14f, .09f), C(.27f, .24f, .16f), C(.36f, .34f, .23f) };
        static readonly Color[] Haze = { C(.010f, .014f, .026f), C(.018f, .022f, .040f), C(.10f, .09f, .12f), C(.38f, .27f, .24f), C(.58f, .42f, .31f), C(.58f, .50f, .44f), C(.50f, .50f, .55f) };
        static readonly Color[] SunTint = { C(1f, .30f, .10f), C(1f, .30f, .10f), C(1f, .34f, .12f), C(1f, .42f, .16f), C(1f, .55f, .27f), C(1f, .70f, .43f), C(1f, .86f, .66f) };
        static readonly float[] SunShare = { 0f, 0f, 0f, .14f, .68f, .92f, 1f, 1f };
        // What the sky itself shows: overhead, low down, and round the sun when it is low.
        static readonly Color[] Zenith = { C(.0026f, .0042f, .011f), C(.0045f, .0075f, .020f), C(.021f, .036f, .095f), C(.060f, .10f, .25f), C(.085f, .145f, .35f), C(.095f, .17f, .42f), C(.10f, .19f, .47f), C(.10f, .19f, .48f) };
        static readonly Color[] Low = { C(.0075f, .010f, .020f), C(.020f, .024f, .040f), C(.15f, .12f, .16f), C(.46f, .33f, .31f), C(.58f, .47f, .40f), C(.56f, .53f, .52f), C(.50f, .55f, .64f), C(.45f, .52f, .66f) };
        static readonly Color[] Glow = { C(0f, 0f, 0f), C(.05f, .02f, .012f), C(.50f, .18f, .07f), C(1.25f, .48f, .15f), C(1.05f, .48f, .17f), C(.60f, .34f, .15f), C(.20f, .14f, .08f), C(0f, 0f, 0f) };

        static Color Of(Color[] table, float e, Color? noon = null) { Color Row(int i) => i < table.Length ? table[i] : noon ?? table[^1]; if (e <= At[0]) return Row(0); for (int i = 1; i < At.Length; i++) if (e < At[i]) return Color.Lerp(Row(i - 1), Row(i), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(At[i - 1], At[i], e))); return Row(At.Length - 1); }
        static float Of(float[] table, float e) { if (e <= At[0]) return table[0]; for (int i = 1; i < At.Length; i++) if (e < At[i]) return Mathf.Lerp(table[i - 1], table[i], Mathf.InverseLerp(At[i - 1], At[i], e)); return table[^1]; }
        static float Lum(Color c) => c.r * 0.2126f + c.g * 0.7152f + c.b * 0.0722f;

        /// <summary>The light at an hour, given the scene's own (that of the forenoon).</summary>
        public static Look LookAt(float hour, Look noon)
        {
            float e = Elevation(hour); bool moon = e < -2.5f; Look l; l.Sky = Of(Sky, e, noon.Sky); l.Horizon = Of(Horizon, e, noon.Horizon); l.Ground = Of(Bounce, e, noon.Ground); l.Haze = Of(Haze, e, noon.Haze); l.Level = Lum(l.Sky) / Mathf.Max(0.01f, Lum(noon.Sky));
            l.Sun = moon ? new Color(0.60f, 0.72f, 1f) : Of(SunTint, e, noon.Sun); l.Strength = moon ? 0.20f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-2.5f, -9f, e)) * Mathf.Clamp01(MoonAt(hour).y * 9f) : Mathf.Clamp01(Of(SunShare, e)) * Mathf.InverseLerp(-1.2f, 0.6f, e);
            l.Shadow = noon.Shadow; float morning = Mathf.InverseLerp(4.5f, 6.2f, hour) * (1f - Mathf.InverseLerp(7.2f, 9.2f, hour)); l.Thick = 1f + 1.5f * morning; return l;          // the hills breathe out in the morning
        }

        static readonly int SunId = Shader.PropertyToID("_SkySun"), MoonId = Shader.PropertyToID("_SkyMoon"), DayId = Shader.PropertyToID("_SkyDay"), ZenithId = Shader.PropertyToID("_SkyZenith"), LowId = Shader.PropertyToID("_SkyLow"), GlowId = Shader.PropertyToID("_SkyGlow"), LightId = Shader.PropertyToID("_SkyLight"), NightId = Shader.PropertyToID("_IdukkiNight");

        void Awake() { Instance = this; QualitySettings.realtimeReflectionProbes = true;          // off in the project's quality settings, and then a probe never draws
            _photo = RenderSettings.customReflectionTexture; _hour = Mathf.Repeat(SaveGame.Current.Hour, 24f); _gone = _hour; }
        void OnDestroy() { if (Instance == this) Instance = null; Dark = 0f; Shader.SetGlobalVector(SunId, Vector4.zero); Shader.SetGlobalVector(NightId, Vector4.zero); if (_photo) RenderSettings.customReflectionTexture = _photo; }

        void Update()
        {
            float dt = Time.deltaTime; if (!Held && dt > 0f) { bool light = _hour > Dawn && _hour < Dusk; float step = dt / 60f * (light ? (Dusk - Dawn) / DayMinutes : (24f - Dusk + Dawn) / NightMinutes); _hour = Mathf.Repeat(_hour + step, 24f); _gone += step; SaveGame.Current.Hour = _hour; }
            float e = Elevation(_hour); Vector3 sun = SunAt(_hour), moon = MoonAt(_hour); if (!_light) _light = RenderSettings.sun; bool byMoon = e < -2.5f; if (_light) _light.transform.rotation = Quaternion.LookRotation(-(byMoon ? moon : sun), Vector3.up);
            Weather weather = Weather.Instance; Dark = Mathf.Max(Mathf.InverseLerp(3f, -4f, e), weather ? Mathf.InverseLerp(0.5f, 0.9f, weather.Darkness) * 0.55f : 0f);
            if (_ridgeSeen != _ridge) _ridgeSeen = Mathf.MoveTowards(_ridgeSeen, _ridge, dt * 3f); if ((_look -= dt) <= 0f && !byMoon) { _look = 1f; Ridge(sun, e); }
            // The sky: the photograph alone while the sun is high, painted from its clouds when it is low.
            float photo = Mathf.InverseLerp(26f, 36f, e), stars = Mathf.InverseLerp(-7f, -15f, e); Shader.SetGlobalVector(SunId, new Vector4(sun.x, sun.y, sun.z, 1f)); Shader.SetGlobalVector(MoonId, new Vector4(moon.x, moon.y, moon.z, Mathf.InverseLerp(1f, -7f, e)));
            Shader.SetGlobalVector(DayId, new Vector4(photo, Mathf.Clamp01(Lum(Of(Sky, e, C(.9f, .92f, .95f))) / 0.92f), stars, (float)((_gone - 9.6) * 3.5 % 360.0) * Mathf.Deg2Rad)); Shader.SetGlobalVector(ZenithId, Of(Zenith, e)); Shader.SetGlobalVector(LowId, Of(Low, e)); Shader.SetGlobalVector(GlowId, Of(Glow, e));
            Color lit = Of(SunTint, e, C(1f, .97f, .90f)) * Mathf.InverseLerp(-7f, 4f, e); if (e < -5f) lit += new Color(0.60f, 0.72f, 1f) * (0.035f * Mathf.InverseLerp(-5f, -10f, e)); Shader.SetGlobalVector(LightId, lit);
            Shader.SetGlobalVector(NightId, new Vector4(Mathf.SmoothStep(0f, 1f, Dark), Late, 0f, 0f)); Reflect(photo, dt);
        }

        /// <summary>The sun goes behind the hills before it sets. How much of it reaches the place where the player is; a little always stays, because farther slopes still have it.</summary>
        public float Reaches { get { float e = Elevation(_hour); return e < -2.5f ? 1f : Mathf.Lerp(0.38f, 1f, Mathf.InverseLerp(-1.2f, 1.2f, e - _ridgeSeen)); } }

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
