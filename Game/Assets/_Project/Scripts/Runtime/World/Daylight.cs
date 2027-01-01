using System.Globalization;
using Idukki.Core;
using Idukki.Diagnostics;
using Idukki.Rules.World;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Idukki.World
{
    /// <summary>
    /// The time of day: where the sun stands over Idukki and what light it gives, from a gold morning over a white noon to dusk, and a night with a moon,
    /// stars and lamps. A day of the game lasts an hour of the player's, forty minutes of it light. The sky photograph and the scene's own light are those
    /// of a forenoon, and that is how it still looks while the sun is high; everything else is worked out from there (Rules/World: DayClock, SunAndMoon,
    /// HourLight). Weather puts its clouds on top.
    /// </summary>
    [DefaultExecutionOrder(-60)]
    public sealed partial class Daylight : MonoBehaviour
    {
        public const float Latitude = SunAndMoon.Latitude;
        public const float SunSouth = SunAndMoon.SunSouth;
        public const float SolarNoon = SunAndMoon.SolarNoon;
        public const float DayMinutes = DayClock.DayMinutes;
        public const float NightMinutes = DayClock.NightMinutes;
        public const float Dawn = DayClock.Dawn;
        public const float Dusk = DayClock.Dusk;
        public const float MorningHour = DayClock.MorningHour;

        [SerializeField]
        ReflectionProbe _probe;

        readonly RidgeBeforeTheSun _ridge = new RidgeBeforeTheSun();
        DayClock _clock = new DayClock(9.6f);
        MirroredSky _mirrored;
        Light _light;

        [AutoStaticsCleanup]
        public static Daylight Instance { get; private set; }

        /// <summary>0 by day, 1 at night: how much the lamps are wanted. Dark weather brings it on early.</summary>
        [AutoStaticsCleanup]
        public static float Dark { get; private set; }

        /// <summary>Hours since midnight, 0 to 24.</summary>
        public float Hour
        {
            get => _clock.Hour;
            set
            {
                _clock.Set(value);
                _mirrored?.DrawAtOnce();
            }
        }

        /// <summary>Stands still when true: for tests, pictures and the story.</summary>
        public bool Held => _clock.Held;

        public bool IsNight => _clock.IsNight;

        /// <summary>People have gone to bed: 0 in the evening, 1 from about eleven until five.</summary>
        public float Late => _clock.Late;

        public string Clock => _clock.Text;

        /// <summary>
        /// The sun goes behind the hills before it sets. How much of it reaches the place where the player is; a little always stays, because farther slopes
        /// still have it.
        /// </summary>
        public float Reaches => HourLight.Reaches(Elevation(_clock.Hour), _ridge.Seen);

        /// <summary>The way to the sun at an hour: up is +Y, north +Z, east +X.</summary>
        public static Vector3 SunAt(float hour) => SunAndMoon.SunAt(hour).ToEngine();

        /// <summary>The moon is nearly full and stands where the sun is not: a night one can see in.</summary>
        public static Vector3 MoonAt(float hour) => SunAndMoon.MoonAt(hour).ToEngine();

        public static float Elevation(float hour) => SunAndMoon.Elevation(hour);

        /// <summary>The light at an hour, given the scene's own (that of the forenoon). The colours and strengths are the rule's (HourLight).</summary>
        public static Look LookAt(float hour, Look noon)
        {
            float height = Elevation(hour);
            bool moon = HourLight.ByMoon(height);
            System.Numerics.Vector3 sky = HourLight.Sky(height, noon.Sky.ToRule());
            return new Look
            {
                Sky = sky.ToColour(),
                Horizon = HourLight.Horizon(height, noon.Horizon.ToRule()).ToColour(),
                Ground = HourLight.Ground(height, noon.Ground.ToRule()).ToColour(),
                Haze = HourLight.Haze(height, noon.Haze.ToRule()).ToColour(),
                Level = HourLight.Level(sky, noon.Sky.ToRule()),
                Sun = moon ? HourLight.Moonlight.ToColour() : HourLight.SunColour(height, noon.Sun.ToRule()).ToColour(),
                Strength = moon ? HourLight.MoonStrength(height, MoonAt(hour).y) : HourLight.SunStrength(height),
                Shadow = noon.Shadow,
                Thick = HourLight.MorningMist(hour),
            };
        }

        public void Configure(ReflectionProbe probe) => _probe = probe;

        public void Hold(float hour)
        {
            Hour = hour;
            _clock.Hold(hour);
        }

        public void Release() => _clock.Release();

        /// <summary>Sleeps until the morning.</summary>
        public void ToMorning()
        {
            if (!Held)
            {
                Hour = MorningHour;
            }
        }

        const string LastOpening = "Idukki.LastOpening"; // the hour it opened at the last time

        void Awake()
        {
            Instance = this;
            _mirrored = new MirroredSky(_probe);
            _clock = new DayClock(OpensAt());
        }

        // -idukki-hour <0-24> opens at that hour, for pictures and checks.
        static float OpensAt()
        {
            string asked = GameLog.After("-idukki-hour");
            if (float.TryParse(asked, NumberStyles.Float, CultureInfo.InvariantCulture, out float hour))
            {
                return hour;
            }

            if (!SaveGame.IsHisOwn)
            {
                return SaveGame.Current.Hour;
            }

            hour = Opening.Hour(PlayerPrefs.GetFloat(LastOpening, MorningHour), Random.value, Random.value);
            PlayerPrefs.SetFloat(LastOpening, hour);
            PlayerPrefs.Save();
            return hour;
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            Dark = 0f;
            PaintedSky.Clear();
            _mirrored.Restore();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            GoOn(dt);
            float height = Elevation(_clock.Hour);
            Vector3 sun = SunAt(_clock.Hour);
            Vector3 moon = MoonAt(_clock.Hour);
            bool byMoon = HourLight.ByMoon(height);
            Shine(byMoon ? moon : sun);
            _ridge.Step(sun, height, byMoon, dt);
            Dark = HourLight.Dark(height, Weather.Instance ? Weather.Instance.Darkness : 0f);
            PaintedSky.Paint(height, sun, moon, _clock.Gone);
            PaintedSky.Night(Dark, Late);
            _mirrored.Step(height, dt);
        }

        void GoOn(float dt)
        {
            if (Held || dt <= 0f)
            {
                return;
            }

            _clock.Step(dt);
            SaveGame.Current.Hour = _clock.Hour;
        }

        void Shine(Vector3 from)
        {
            if (!_light)
            {
                _light = RenderSettings.sun;
            }

            if (_light)
            {
                _light.transform.rotation = Quaternion.LookRotation(-from, Vector3.up);
            }
        }

        /// <summary>The light of a moment, before any cloud.</summary>
        public struct Look
        {
            public Color Sun;
            public Color Sky;
            public Color Horizon;
            public Color Ground;
            public Color Haze;
            public float Strength;
            public float Shadow;
            public float Thick;
            public float Level;
        }
    }
}
