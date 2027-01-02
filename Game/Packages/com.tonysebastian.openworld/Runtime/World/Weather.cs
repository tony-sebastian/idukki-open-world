using OpenWorld.Core;
using OpenWorld.Rules;
using OpenWorld.Rules.World;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Audio;

namespace OpenWorld.World
{
    /// <summary>
    /// The weather of the hills: clear days, cloud, mist that comes down over the ridges, rain and downpours with thunder, one going over into the next in a
    /// minute or so. Which weather follows which, how long each lasts, how wet the ground is, how hard it blows, when lightning strikes and how loud the
    /// rain is are rules (<c>Rules/World</c>: <c>WeatherCourse</c>, <c>Lightning</c>, <c>RainFall</c>, <c>Overcast</c>). What it changes are parts of their
    /// own (WeatherParts): the light, the rain, its sound, and the roof over one's head. A scene without weather looks as on a clear day.
    /// </summary>
    public sealed partial class Weather : MonoBehaviour
    {
        static readonly int SkyWeather = Shader.PropertyToID("_SkyWeather");
        static readonly int WetId = Shader.PropertyToID("_IdukkiWet");
        static readonly int PoolsId = Shader.PropertyToID("_IdukkiPools");
        static readonly int RainId = Shader.PropertyToID("_IdukkiRain");
        static readonly int WindId = Shader.PropertyToID("_IdukkiWind");

        [SerializeField]
        Material _rain;

        [SerializeField]
        AudioMixerGroup _group;

        [SerializeField]
        AudioClip _light;

        [SerializeField]
        AudioClip _heavy;

        [SerializeField]
        AudioClip _roof;

        readonly OpenWorld.Rules.World.Lightning _storm = new OpenWorld.Rules.World.Lightning();
        readonly Shelter _shelter = new Shelter();
        WeatherCourse _course = new WeatherCourse(9f);
        WeatherLight _sky;
        RoofsAround _roofs;
        RainStreaks _streaks;
        RainSounds _sounds;
        float _drift;
        float _roofIn;
        bool _opensIn; // the weather the game opens in is still to be chosen: by the hour, which is not known in Awake

        public enum Kind
        {
            Clear,
            Cloudy,
            Mist,
            Rain,
            Downpour,
        }

        [AutoStaticsCleanup]
        public static Weather Instance { get; private set; }

        /// <summary>How much of its hold a wheel keeps: 1 on a dry road. For vehicles; 1 where there is no weather.</summary>
        [AutoStaticsCleanup]
        public static float Hold { get; private set; } = 1f;

        public Kind Now => (Kind)(int)_course.Now;

        /// <summary>How hard it rains here, 0 to 1.</summary>
        public float Raining => _course.Air.Rain;

        /// <summary>How dark the cloud is, 0 to 1.</summary>
        public float Darkness => _course.Air.Dark;

        /// <summary>How wet the ground is: it takes a minute to get wet and longer to dry.</summary>
        public float Wet => _course.Wet;

        /// <summary>How hard it blows: 1 on a breezy day, still in thick mist, twice as much in a downpour (Art/Shaders/IdukkiWind.hlsl).</summary>
        public float Wind => _course.Wind;

        /// <summary>Whether the listener is under a roof or in a vehicle.</summary>
        public bool Sheltered => _shelter.There;

        /// <summary>Kept as it is until changed again: for checking, and for the story.</summary>
        public bool Held => _course.Held;

        public void Configure(Material rain, AudioMixerGroup group, AudioClip light, AudioClip heavy, AudioClip roof)
        {
            _rain = rain;
            _group = group;
            _light = light;
            _heavy = heavy;
            _roof = roof;
        }

        void Awake()
        {
            Instance = this;
            _course = new WeatherCourse(Random.Range(5f, 12f));
            Fair();
            _opensIn = Kept.Game.IsHisOwn && GameLog.After(ThisGame.Options + "hour") == null;
        }

        void OnEnable() => Application.onBeforeRender += Follow;

        void OnDisable() => Application.onBeforeRender -= Follow;

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            Fair();
            if (_sky == null)
            {
                return;
            }

            _streaks.Forget();
            _roofs.Dispose();
        }

        static void Fair()
        {
            Hold = 1f;
            Shader.SetGlobalVector(SkyWeather, Vector4.zero);
            Shader.SetGlobalFloat(WetId, 0f);
            Shader.SetGlobalFloat(PoolsId, 0f);
            Shader.SetGlobalFloat(RainId, 0f);
        }

        // The scene's own light is read once, before anything is changed: not in Awake, when it may not be there yet.
        void Know()
        {
            if (_sky != null)
            {
                return;
            }

            _sky = new WeatherLight();
            _streaks = new RainStreaks(_rain);
            _roofs = new RoofsAround();
            _sounds = new RainSounds(transform, _group, _light, _heavy, _roof);
        }

        /// <summary>Goes over to a kind of weather. <paramref name="atOnce"/>: without the minute it takes; <paramref name="hold"/>: and stays there.</summary>
        public void Set(Kind kind, bool atOnce = false, bool hold = false)
        {
            _course.Set((WeatherKind)(int)kind, atOnce, hold, Random.value);
            if (!atOnce)
            {
                return;
            }

            Know();
            Show(true);
        }

        /// <summary>Lets it change by itself again.</summary>
        public void Release() => _course.Release();

        void Update()
        {
            Know();
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            if (_opensIn && Daylight.Instance)
            {
                _opensIn = false;
                Set((Kind)(int)Opening.Weather(Daylight.Instance.Hour, Random.value), true);
            }

            if (_course.Due(dt))
            {
                Set((Kind)(int)WeatherCourse.After(_course.Now, Random.value));
            }

            _course.Step(dt);
            _drift += dt;
            if (_storm.Step(dt))
            {
                Thunder();
            }

            if (_storm.Due(dt, _course.Air.Dark))
            {
                _storm.Strike(Random.value, Random.value, Random.value);
            }

            Show(false);
        }

        static void Thunder()
        {
            Vector3 over = Camera.main.transform.position + new Vector3(Random.Range(-60f, 60f), 80f, Random.Range(-60f, 60f));
            EffectSounds.Play("Thunder", over, Random.Range(0.55f, 1f), 140f);
        }

        void Show(bool atOnce)
        {
            Air air = _course.Air;
            float flash = _storm.Flicker(Time.time);
            Shader.SetGlobalVector(SkyWeather, new Vector4(air.Cloud, air.Dark, flash, _drift));
            Shader.SetGlobalFloat(WindId, Wind);
            Shader.SetGlobalFloat(WetId, Wet); // the roads darken and gather water by themselves (Art/Shaders/IdukkiWet.hlsl)
            Shader.SetGlobalFloat(PoolsId, _course.Pools);
            Shader.SetGlobalFloat(RainId, air.Rain);
            Drawn.RoadsMirror = Mirroring.OnTheRoads(Mathf.Max(Wet, _course.Pools));
            Hold = _course.Hold;
            _sky.Show(air, flash, atOnce);
            _sky.Beam(air, Wet);
        }

        void LateUpdate()
        {
            Camera eye = Camera.main;
            if (!eye || _sky == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (Raining > 0.01f || Wet > 0f)
            {
                _roofs.Step(eye.transform.position, dt);
            }

            if (Raining > 0.01f || _sounds.Heard)
            {
                _shelter.Step(eye.transform.position, dt);
            }

            _roofIn = Mathf.MoveTowards(_roofIn, Sheltered ? 1f : 0f, dt * 3f);
            _sounds.Step(Raining, _roofIn, GameState.MenuOpen);
            Vector3 sees = eye.transform.position;
            bool under = WaterMap.Find(sees, out Water water) && sees.y < water.Surface;
            if (Raining >= 0.01f && !under)
            {
                _streaks.Draw(eye.transform, Raining, _shelter, Drawn.Level ?? 2, dt);
            }
        }

        void Follow() => _streaks?.Place(_shelter);
    }
}
