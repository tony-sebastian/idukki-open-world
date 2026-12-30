using Idukki.Core;
using UnityEngine;
using UnityEngine.Audio;

namespace Idukki.Audio
{
    /// <summary>
    /// The hills as you hear them: a breeze in the leaves that swells and falls, crickets that drift in and out now and then, and birds
    /// calling from trees round about, seldom and never in a pattern (<see cref="WildlifeSchedule"/>). Far birds are fainter and duller.
    /// </summary>
    public sealed class NatureSound : MonoBehaviour
    {
        const float BreezeLow = 0.07f, BreezeHigh = 0.30f, InsectLevel = 0.13f, NightInsects = 0.10f;
        public const float BirdLevel = 1.4f;

        [SerializeField] AudioMixerGroup _group;
        [SerializeField] WildlifeBank _bank;

        readonly AudioSource[] _birds = new AudioSource[3]; readonly AudioLowPassFilter[] _air = new AudioLowPassFilter[3];
        AudioSource _breeze, _insects; WildlifeSchedule _schedule; PassingSound _crickets; int _insectVisit = -1; Vector3 _perch; float _wind;

        /// <summary>How many calls have been started since the scene began.</summary>
        public int CallsStarted { get; private set; }
        /// <summary>The bird that called most recently, or null.</summary>
        public string LastBird { get; private set; }
        public WildlifeBank Bank => _bank;

        public void Configure(AudioMixerGroup group, WildlifeBank bank) { _group = group; _bank = bank; }

        void Awake()
        {
            _schedule = new WildlifeSchedule(WildlifeSpecies.All, _bank.Counts(), (uint)System.DateTime.Now.Ticks | 1u); _crickets = Crickets(_schedule); _wind = _schedule.Random01() * 1000f;
            for (int i = 0; i < _birds.Length; i++)
            {
                AudioSource s = _birds[i] = Source("Bird " + (i + 1), 1f); s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 8f; s.spread = 25f;
                _air[i] = s.gameObject.AddComponent<AudioLowPassFilter>();
            }
            _breeze = Source("Breeze", 0f); _breeze.clip = _bank.Breeze; _breeze.loop = true; _breeze.time = _schedule.Random01() * _bank.Breeze.length * 0.9f; _breeze.Play();
            _insects = Source("Insects", 0f); _insects.loop = true;
        }

        AudioSource Source(string label, float spatial)
        {
            var go = new GameObject(label); go.transform.SetParent(transform, false); var s = go.AddComponent<AudioSource>();
            s.outputAudioMixerGroup = _group; s.playOnAwake = false; s.spatialBlend = spatial; s.dopplerLevel = 0f; s.volume = 0f; return s;
        }

        public static PassingSound Crickets(WildlifeSchedule dice) => new PassingSound(dice, 100f, 280f, 12f, 40f, 14f);
        /// <summary>The breeze's level at a moment: slow swells of unequal length.</summary>
        // (Unity's noise goes a hair under 0 now and then, and a power of that is not a number: the breeze was set to "NaN" 348 times in a round of play tests.)
        public static float Breeze(float time) => Mathf.Lerp(BreezeLow, BreezeHigh, Mathf.Pow(Mathf.Clamp01(Mathf.PerlinNoise(time * 0.045f, 3.7f)), 1.5f));
        public static float InsectVolume(PassingSound crickets) => crickets.Level * InsectLevel;

        /// <summary>Where a bird sits relative to the listener. More are far than near, because there is more forest far away.</summary>
        public static Vector3 Perch(WildlifeSpecies s, WildlifeSchedule dice)
        {
            float bearing = dice.Random01() * Mathf.PI * 2f, distance = Mathf.Lerp(22f, s.ReachMetres * 0.72f, Mathf.Sqrt(dice.Random01())), height = s.Soars ? dice.Between(45f, 110f) : dice.Between(5f, 22f);
            return new Vector3(Mathf.Cos(bearing) * distance, height, Mathf.Sin(bearing) * distance);
        }

        /// <summary>Air and leaves take the high notes first: the cut-off in Hz at a distance.</summary>
        public static float AirCutoff(float metres) => Mathf.Lerp(11000f, 3200f, Mathf.InverseLerp(20f, 260f, metres));

        void Update()
        {
            if (GameState.MenuOpen) return;
            float dt = Time.deltaTime; _breeze.volume = Breeze(_wind + Time.time); float night = World.Daylight.Instance ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2f, -6f, World.Daylight.Elevation(World.Daylight.Instance.Hour))) : 0f; _insects.volume = Mathf.Max(InsectVolume(_crickets), night * NightInsects * (0.75f + 0.25f * Mathf.PerlinNoise(Time.time * 0.07f, 9.1f)));          // by day they come and go; after sunset they are the sound of the hills
            _crickets.Tick(dt);
            if (_crickets.Level <= 0f && night > 0.02f) { if (!_insects.isPlaying) { _insects.clip = _bank.Insects[(int)(_schedule.Random01() * _bank.Insects.Length)]; _insects.Play(); } }
            else if (_crickets.Level <= 0f) { if (_insects.isPlaying) _insects.Stop(); }
            else if (!_insects.isPlaying && _insectVisit != _crickets.Visits)
            {
                _insectVisit = _crickets.Visits; AudioClip clip = _bank.Insects[(int)(_schedule.Random01() * _bank.Insects.Length)]; _insects.clip = clip; _insects.time = _schedule.Random01() * clip.length * 0.9f; _insects.Play();
            }
            Camera ears = Camera.main; if (ears && (_lookRound -= dt) <= 0f) { _lookRound = 4f; LookRound(ears.transform.position); } if (!ears || !_schedule.Tick(dt, out WildlifeSchedule.Call call)) return;
            int free = System.Array.FindIndex(_birds, s => !s.isPlaying); if (free < 0) return;
            if (World.Weather.Instance && World.Weather.Instance.Raining > 0.25f) return;          // birds sit rain out in silence
            if (night > 0.6f && WildlifeSpecies.All[call.Species].Key != "owlet" && !(WildlifeSpecies.All[call.Species].Key is "koel" or "cuckoo" && _schedule.Random01() < 0.15f)) return;          // asleep, but for the owlet, and a koel that cannot wait for the morning
            Sing(free, ears.transform.position, call);
        }

        // What is round the listener: leaf litter on the ground means trees, a shop or a house means people.
        float _lookRound;
        void LookRound(Vector3 at)
        {
            float litter = 0f; int n = 0, wet = 0; for (int k = 0; k < 9; k++)
            {
                Vector3 p = k == 0 ? at : at + Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward * (k % 2 == 0 ? 90f : 45f); if (World.WaterMap.Find(p, out float _)) wet++;
                foreach (Terrain t in Terrain.activeTerrains) { TerrainData d = t.terrainData; Vector3 local = p - t.transform.position; if (d.alphamapLayers < 1 || t.name != "Terrain" || local.x < 0f || local.z < 0f || local.x >= d.size.x || local.z >= d.size.z) continue; litter += d.GetAlphamaps((int)(local.x / d.size.x * d.alphamapWidth), (int)(local.z / d.size.z * d.alphamapHeight), 1, 1)[0, 0, 0]; n++; break; }
            }
            float shops = 0f; foreach (World.Shop s in World.Shop.All) if ((s.transform.position - at).sqrMagnitude < 160f * 160f) shops += 0.25f; _schedule.Forest = n > 0 ? Mathf.Clamp01(litter / n * 1.4f) : 0.5f; _schedule.Village = Mathf.Clamp01(shops + (1f - _schedule.Forest) * 0.35f); _schedule.Water = Mathf.Clamp01(wet / 3f);
        }

        void Sing(int voice, Vector3 listener, WildlifeSchedule.Call call)
        {
            WildlifeSpecies species = WildlifeSpecies.All[call.Species]; AudioSource s = _birds[voice];
            if (!call.SamePlace) _perch = listener + Perch(species, _schedule);
            s.transform.position = _perch; s.maxDistance = species.ReachMetres; s.clip = _bank.Birds[call.Species].Clips[call.Clip];
            s.volume = species.Loudness * BirdLevel * _schedule.Between(0.6f, 1f); s.pitch = _schedule.Between(0.97f, 1.03f); _air[voice].cutoffFrequency = AirCutoff(Vector3.Distance(listener, _perch));
            s.Play(); CallsStarted++; LastBird = species.Name;
        }
    }
}
