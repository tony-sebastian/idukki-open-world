using System;
using Idukki.Audio;
using Idukki.Core;
using Idukki.Player;
using Idukki.Rendering;
using Idukki.Rules.World;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;

namespace Idukki.World
{
    /// <summary>
    /// The weather of the hills: clear days, cloud, mist that comes down over the ridges, rain and downpours with thunder, one going over into the next in a minute or so. It owns what the weather
    /// changes: sun, sky, light from the sky, haze, falling rain, wet roads that hold less, and the sound of it. It keeps the scene's own light as the fair-weather state and only takes away from it,
    /// so a scene without weather looks the same as one on a clear day. Which weather follows which, how long each lasts, how wet the ground is, how hard it
    /// blows, when lightning strikes and how loud the rain is are rules (<c>Rules/World</c>: <c>WeatherCourse</c>, <c>Lightning</c>, <c>RainFall</c>, <c>Overcast</c>); this component shows and sounds them.
    /// </summary>
    public sealed class Weather : MonoBehaviour
    {
        public enum Kind { Clear, Cloudy, Mist, Rain, Downpour }

        const int Drops = 5200;

        [SerializeField] Material _rain; [SerializeField] Material[] _roads = new Material[0]; [SerializeField] AudioMixerGroup _group; [SerializeField] AudioClip _light, _heavy, _roof;

        public static Weather Instance { get; private set; }
        /// <summary>How much of its hold a wheel keeps: 1 on a dry road. For vehicles; 1 where there is no weather.</summary>
        public static float Hold { get; private set; } = 1f;
        public Kind Now => (Kind)(int)_course.Now;
        /// <summary>How hard it rains here, 0 to 1, and how wet the ground is: it takes a minute to get wet and longer to dry.</summary>
        public float Raining => _course.Air.Rain;
        /// <summary>How dark the cloud is, 0 to 1.</summary>
        public float Darkness => _course.Air.Dark;
        public float Wet => _course.Wet;
        /// <summary>How hard it blows: 1 on a breezy day, still in thick mist, twice as much in a downpour (Art/Shaders/IdukkiWind.hlsl).</summary>
        public float Wind => _course.Wind;
        /// <summary>Whether the listener is under a roof or in a vehicle.</summary>
        public bool Sheltered { get; private set; }
        /// <summary>Kept as it is until changed again: for checking, and for the story.</summary>
        public bool Held => _course.Held;

        WeatherCourse _course = new WeatherCourse(9f); readonly Rules.World.Lightning _storm = new Rules.World.Lightning(); float _drift, _fell, _shelterLook, _roofIn, _gust; Mesh _mesh; Light _sun; UnityEngine.Random.State _dice; AudioSource[] _sounds;
        float _sunFull, _shadow, _haze; Color _hazeColour, _sky, _horizon, _ground, _sunColour; bool _knows; (float smooth, Color colour)[] _dry; Bounds _shelter; Matrix4x4 _shelterFrame = Matrix4x4.identity; Vector3 _shelterSize; static readonly RaycastHit[] Up = new RaycastHit[12];

        static readonly int SkyWeather = Shader.PropertyToID("_SkyWeather"), Fall = Shader.PropertyToID("_RainFall"), How = Shader.PropertyToID("_RainHow"), Shelter = Shader.PropertyToID("_RainShelter"), ShelterSize = Shader.PropertyToID("_RainShelterSize"), WetId = Shader.PropertyToID("_IdukkiWet"), WindId = Shader.PropertyToID("_IdukkiWind"), Smooth = Shader.PropertyToID("_Smoothness"), Base = Shader.PropertyToID("_BaseColor");

        public void Configure(Material rain, Material[] roads, AudioMixerGroup group, AudioClip light, AudioClip heavy, AudioClip roof) { _rain = rain; _roads = roads; _group = group; _light = light; _heavy = heavy; _roof = roof; }

        void Awake() { Instance = this; Hold = 1f; _course = new WeatherCourse(UnityEngine.Random.Range(6f, 12f)); Shader.SetGlobalVector(SkyWeather, Vector4.zero); Shader.SetGlobalFloat(WetId, 0f); }

        void OnDestroy()
        {
            if (Instance == this) Instance = null; Hold = 1f; Shader.SetGlobalVector(SkyWeather, Vector4.zero); Shader.SetGlobalFloat(WetId, 0f); if (_mesh) Destroy(_mesh);
            if (_dry != null) for (int i = 0; i < _roads.Length; i++) if (_roads[i]) { _roads[i].SetFloat(Smooth, _dry[i].smooth); _roads[i].SetColor(Base, _dry[i].colour); }        // the material is an asset, shared by every square
        }

        // The scene's own light, read once before anything is changed.
        void Know()
        {
            _knows = true; _sun = RenderSettings.sun; if (_sun) { _sunFull = _sun.intensity; _shadow = _sun.shadowStrength; _sunColour = _sun.color; } _haze = RenderSettings.fogDensity; _hazeColour = RenderSettings.fogColor; _sky = RenderSettings.ambientSkyColor; _horizon = RenderSettings.ambientEquatorColor; _ground = RenderSettings.ambientGroundColor;
            _dry = Array.ConvertAll(_roads, m => (m ? m.GetFloat(Smooth) : 0f, m ? m.GetColor(Base) : Color.white)); _sounds = new AudioSource[3];
            for (int i = 0; i < 3; i++) { var s = _sounds[i] = new GameObject("Rain " + i).AddComponent<AudioSource>(); s.transform.SetParent(transform, false); s.clip = i == 0 ? _light : i == 1 ? _heavy : _roof; s.loop = true; s.playOnAwake = false; s.spatialBlend = 0f; s.volume = 0f; s.outputAudioMixerGroup = _group; }
        }

        /// <summary>Goes over to a kind of weather. <paramref name="atOnce"/>: without the minute it takes; <paramref name="hold"/>: and stays there.</summary>
        public void Set(Kind kind, bool atOnce = false, bool hold = false)
        {
            _course.Set((WeatherKind)(int)kind, atOnce, hold, UnityEngine.Random.value); if (atOnce) { if (!_knows) Know(); Show(0f); }
        }
        /// <summary>Lets it change by itself again.</summary>
        public void Release() => _course.Release();

        void Change() => Set((Kind)(int)WeatherCourse.After(_course.Now, UnityEngine.Random.value));

        void Update()
        {
            if (!_knows) Know(); float dt = Time.deltaTime; if (dt <= 0f) return; if (_course.Due(dt)) Change();
            _course.Step(dt); Lightning(dt); Show(dt);
        }

        void Lightning(float dt)
        {
            if (_storm.Step(dt)) { Camera ears = Camera.main; if (ears) EffectSounds.Play("Thunder", ears.transform.position + new Vector3(UnityEngine.Random.Range(-60f, 60f), 80f, UnityEngine.Random.Range(-60f, 60f)), UnityEngine.Random.Range(0.55f, 1f), 140f); }
            if (_storm.Due(dt, _course.Air.Dark)) _storm.Strike(UnityEngine.Random.value, UnityEngine.Random.value, UnityEngine.Random.value);
        }

        void Show(float dt)
        {
            if (!_sun) _sun = RenderSettings.sun; Air w = _course.Air; Daylight day = Daylight.Instance; var noon = new Daylight.Look { Sun = _sunColour, Sky = _sky, Horizon = _horizon, Ground = _ground, Haze = _hazeColour, Strength = 1f, Shadow = _shadow, Thick = 1f, Level = 1f }; Daylight.Look l = day ? Daylight.LookAt(day.Hour, noon) : noon; if (day) l.Strength *= day.Reaches; float flicker = _storm.Flicker(Time.time); _drift += dt; float grey = w.Cloud;
            Shader.SetGlobalVector(SkyWeather, new Vector4(w.Cloud, w.Dark, flicker, _drift));
            if (_sun) { _sun.intensity = _sunFull * l.Strength * Overcast.Sun(grey, w.Dark) + flicker * 1.4f; _sun.shadowStrength = l.Shadow * Overcast.Shadow(grey); _sun.color = Color.Lerp(l.Sun, new Color(0.86f, 0.91f, 1f), grey * 0.85f); }
            // Under cloud the light comes from the whole sky, evenly and without its blue.
            Color Dull(Color c, float keep) { float y = c.r * 0.2126f + c.g * 0.7152f + c.b * 0.0722f; return Color.Lerp(c, new Color(0.95f, 1f, 1.05f) * y * keep, grey) * Overcast.SkyLight(w.Dark) + Color.white * (flicker * 0.35f); }
            if (dt <= 0f || Time.frameCount % 4 == 0 || flicker > 0f) { RenderSettings.ambientSkyColor = Dull(l.Sky, 1.15f); RenderSettings.ambientEquatorColor = Dull(l.Horizon, 1.1f); RenderSettings.ambientGroundColor = Dull(l.Ground, 0.9f); RenderSettings.reflectionIntensity = Overcast.Reflections(grey, w.Dark); }
            RenderSettings.fogDensity = _haze * (l.Thick + w.Mist); RenderSettings.fogColor = Color.Lerp(l.Haze, new Color(0.70f, 0.74f, 0.76f) * (Overcast.HazeLight(w.Dark) * Mathf.Max(0.018f, l.Level)), grey) + new Color(0.75f, 0.8f, 1f) * (flicker * 0.15f);
            Shader.SetGlobalFloat(WindId, Wind); Shader.SetGlobalFloat(WetId, Wet); Hold = _course.Hold; float darker = Overcast.WetDarker(Wet); if (_dry != null) for (int i = 0; i < _roads.Length; i++) if (_roads[i]) { _roads[i].SetFloat(Smooth, _dry[i].smooth * Overcast.WetSmoother(Wet)); _roads[i].SetColor(Base, _dry[i].colour * new Color(darker, darker, darker + 0.02f * Wet, 1f)); }
        }

        void LateUpdate()
        {
            Camera eye = Camera.main; if (!eye || !_knows) return; float rain = _course.Air.Rain, dt = Time.deltaTime; if (rain > 0.01f || _sounds[0].volume > 0f) { if ((_shelterLook -= dt) <= 0f) { _shelterLook = 0.2f; Look(eye.transform.position); } }
            _roofIn = Mathf.MoveTowards(_roofIn, Sheltered ? 1f : 0f, dt * 3f); bool under = eye.TryGetComponent(out UnderwaterView water) && water.Depth > 0f; float quiet = GameState.MenuOpen ? 0f : 1f;
            Sound(0, RainFall.LightSound(rain, _roofIn) * quiet); Sound(1, RainFall.HeavySound(rain, _roofIn) * quiet); Sound(2, RainFall.RoofSound(rain, _roofIn) * quiet);
            if (rain < 0.01f || under || !_rain) return; if (!_mesh) _mesh = Streaks();
            _gust = Mathf.PerlinNoise(Time.time * 0.13f, 4.2f) - 0.4f; Vector3 fall = new Vector3(_gust * 3.2f, -RainFall.Speed(rain), _gust * 1.4f); _fell += dt; if (_fell > 600f) _fell = 0f;
            int level = QualityLevels.Instance ? (int)QualityLevels.Instance.Current : 3; float share = RainFall.Share(rain, level);
            _rain.SetVector(Fall, new Vector4(fall.x, fall.y, fall.z, _fell)); _rain.SetVector(How, new Vector4(share, Mathf.Lerp(0.05f, 0.075f, rain), Mathf.Lerp(0.0055f, 0.0075f, rain), Mathf.Lerp(0.42f, 0.60f, rain))); _rain.SetMatrix(Shelter, _shelterFrame); _rain.SetVector(ShelterSize, Sheltered ? new Vector4(_shelterSize.x, _shelterSize.y, _shelterSize.z, 0f) : Vector4.zero);
            Graphics.RenderMesh(new RenderParams(_rain) { worldBounds = new Bounds(eye.transform.position, Vector3.one * 40f), shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false }, _mesh, 0, Matrix4x4.identity);
            if (!Sheltered && level > 0) for (int i = 0; i < RainFall.Splashes(rain); i++) Splash(eye.transform);
        }

        void Sound(int i, float volume) { AudioSource s = _sounds[i]; if (!s.clip) return; s.volume = Mathf.MoveTowards(s.volume, volume * 0.8f, Time.unscaledDeltaTime * 0.7f); if (s.volume > 0f && !s.isPlaying) { s.time = UnityEngine.Random.value * s.clip.length * 0.9f; s.Play(); } else if (s.volume <= 0f && s.isPlaying) s.Stop(); }

        // A roof overhead: of the vehicle he sits in (which goes with him), or whatever stands above the eye that is not a tree.
        void Look(Vector3 eye)
        {
            Sheltered = false; PlayerSession player = PlayerSession.Instance; Vehicles.VehicleController in_ = player ? player.Vehicle : null;
            if (in_ && (in_.transform.position - eye).sqrMagnitude < 4f) { Sheltered = true; _shelterFrame = Matrix4x4.TRS(in_.transform.TransformPoint(new Vector3(0f, 0.45f, -0.35f)), in_.transform.rotation, Vector3.one).inverse; _shelterSize = new Vector3(0.80f, 0.95f, 1.35f); return; }
            int n = Physics.RaycastNonAlloc(eye, Vector3.up, Up, 25f, ~0, QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) { Collider c = Up[i].collider; if (c is TerrainCollider || c is CapsuleCollider || c.GetComponentInParent<Rigidbody>()) continue; Bounds b = c.bounds; if (b.size.x > 60f || b.size.z > 60f) b = new Bounds(new Vector3(eye.x, b.center.y, eye.z), new Vector3(8f, b.size.y, 8f)); Sheltered = true; _shelterFrame = Matrix4x4.Translate(-b.center); _shelterSize = b.extents; return; }
        }

        // In a vehicle the frame must follow it every frame, not five times a second.
        void OnEnable() => Application.onBeforeRender += Follow;
        void OnDisable() => Application.onBeforeRender -= Follow;
        void Follow() { PlayerSession player = PlayerSession.Instance; if (Sheltered && player && player.Vehicle && _rain && _shelterSize.x == 0.80f) { Transform v = player.Vehicle.transform; _shelterFrame = Matrix4x4.TRS(v.TransformPoint(new Vector3(0f, 0.45f, -0.35f)), v.rotation, Vector3.one).inverse; _rain.SetMatrix(Shelter, _shelterFrame); } }

        void Splash(Transform eye)
        {
            Vector2 r = UnityEngine.Random.insideUnitCircle * 9f; Vector3 from = eye.position + eye.forward * 5f + new Vector3(r.x, 6f, r.y); if (!Physics.Raycast(from, Vector3.down, out RaycastHit hit, 20f, ~0, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.5f) return; WaterEffects.Drop(hit.point);
        }

        static Mesh Streaks()
        {
            var dice = new System.Random(7); var seeds = new Vector4[Drops * 4]; var points = new Vector3[Drops * 4]; var corners = new Vector2[Drops * 4]; var tri = new int[Drops * 6];
            for (int i = 0; i < Drops; i++) { var s = new Vector4((float)dice.NextDouble(), (float)dice.NextDouble(), (float)dice.NextDouble(), (float)dice.NextDouble()); for (int k = 0; k < 4; k++) { seeds[i * 4 + k] = s; corners[i * 4 + k] = new Vector2(k & 1, k >> 1); } int v = i * 4, t = i * 6; tri[t] = v; tri[t + 1] = v + 2; tri[t + 2] = v + 1; tri[t + 3] = v + 1; tri[t + 4] = v + 2; tri[t + 5] = v + 3; }
            var mesh = new Mesh { name = "Rain", hideFlags = HideFlags.HideAndDontSave }; mesh.SetVertexBufferParams(Drops * 4, new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2));
            var data = new float[Drops * 4 * 6]; for (int i = 0; i < seeds.Length; i++) { data[i * 6] = seeds[i].x; data[i * 6 + 1] = seeds[i].y; data[i * 6 + 2] = seeds[i].z; data[i * 6 + 3] = seeds[i].w; data[i * 6 + 4] = corners[i].x; data[i * 6 + 5] = corners[i].y; }
            mesh.SetVertexBufferData(data, 0, 0, data.Length); mesh.SetIndexBufferParams(tri.Length, IndexFormat.UInt32); mesh.SetIndexBufferData(tri, 0, 0, tri.Length); mesh.subMeshCount = 1; mesh.SetSubMesh(0, new SubMeshDescriptor(0, tri.Length), MeshUpdateFlags.DontRecalculateBounds); mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1000f); return mesh;
        }
    }
}
