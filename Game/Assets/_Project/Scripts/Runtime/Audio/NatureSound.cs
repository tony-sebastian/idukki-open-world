using Idukki.Core;
using Idukki.Rules.Nature;
using Idukki.World;
using UnityEngine;
using UnityEngine.Audio;

namespace Idukki.Audio
{
    /// <summary>
    /// The hills as you hear them: a breeze in the leaves that swells and falls, crickets that drift in and out now and then, and birds
    /// calling from trees round about, seldom and never in a pattern (<see cref="WildlifeSchedule"/>). Who is heard at night and in the rain is a rule
    /// (Rules/Nature/HillsChorus).
    /// </summary>
    public sealed class NatureSound : MonoBehaviour
    {
        public const float BirdLevel = 1.4f;

        const float BreezeLow = 0.07f;
        const float BreezeHigh = 0.30f;
        const float LooksRoundEvery = 4f;

        [SerializeField]
        AudioMixerGroup _group;

        [SerializeField]
        WildlifeBank _bank;

        AudioSource _breeze;
        InsectSound _insects;
        BirdVoices _birds;
        WildlifeSchedule _schedule;
        float _wind;
        float _lookRound;

        /// <summary>How many calls have been started since the scene began.</summary>
        public int CallsStarted { get; private set; }

        /// <summary>The bird that called most recently, or null.</summary>
        public string LastBird { get; private set; }

        public WildlifeBank Bank => _bank;

        static float Night => Daylight.Instance ? HillsChorus.Night(Daylight.Elevation(Daylight.Instance.Hour)) : 0f;

        static float Raining => Weather.Instance ? Weather.Instance.Raining : 0f;

        public static PassingSound Crickets(WildlifeSchedule dice) => new PassingSound(dice, 100f, 280f, 12f, 40f, 14f);

        /// <summary>The breeze's level at a moment: slow swells of unequal length.</summary>
        // (Unity's noise goes a hair under 0 now and then, and a power of that is not a number: the breeze was set to "NaN" 348 times in a round of play
        // tests.)
        public static float Breeze(float time)
        {
            return Mathf.Lerp(BreezeLow, BreezeHigh, Mathf.Pow(Mathf.Clamp01(Mathf.PerlinNoise(time * 0.045f, 3.7f)), 1.5f));
        }

        public static float InsectVolume(PassingSound crickets) => HillsChorus.Visiting(crickets.Level);

        /// <summary>Where a bird sits relative to the listener. More are far than near, because there is more forest far away.</summary>
        public static Vector3 Perch(WildlifeSpecies s, WildlifeSchedule dice)
        {
            float bearing = dice.Random01() * Mathf.PI * 2f;
            float distance = Mathf.Lerp(22f, s.ReachMetres * 0.72f, Mathf.Sqrt(dice.Random01()));
            float height = s.Soars ? dice.Between(45f, 110f) : dice.Between(5f, 22f);
            return new Vector3(Mathf.Cos(bearing) * distance, height, Mathf.Sin(bearing) * distance);
        }

        /// <summary>Air and leaves take the high notes first: the cut-off in Hz at a distance.</summary>
        public static float AirCutoff(float metres) => Mathf.Lerp(11000f, 3200f, Mathf.InverseLerp(20f, 260f, metres));

        public void Configure(AudioMixerGroup group, WildlifeBank bank)
        {
            _group = group;
            _bank = bank;
        }

        void Awake()
        {
            _schedule = new WildlifeSchedule(WildlifeSpecies.All, _bank.Counts(), (uint)System.DateTime.Now.Ticks | 1u);
            _wind = _schedule.Random01() * 1000f;
            _birds = new BirdVoices(Source, _bank, _schedule);
            _insects = new InsectSound(Source("Insects", 0f), _bank.Insects, _schedule);
            _breeze = Source("Breeze", 0f);
            _breeze.clip = _bank.Breeze;
            _breeze.loop = true;
            _breeze.time = _schedule.Random01() * _bank.Breeze.length * 0.9f;
            _breeze.Play();
        }

        void Update()
        {
            if (GameState.MenuOpen)
            {
                return;
            }

            float dt = Time.deltaTime;
            float night = Night;
            _breeze.volume = Breeze(_wind + Time.time);
            _insects.Step(night, dt);
            Camera ears = Camera.main;
            if (ears)
            {
                Listen(ears.transform.position, night, dt);
            }
        }

        void Listen(Vector3 at, float night, float dt)
        {
            _lookRound -= dt;
            if (_lookRound <= 0f)
            {
                _lookRound = LooksRoundEvery;
                WhatIsRound.Look(at, _schedule);
            }

            if (!_schedule.Tick(dt, out WildlifeSchedule.Call call))
            {
                return;
            }

            WildlifeSpecies bird = WildlifeSpecies.All[call.Species];
            int voice = _birds.Free();
            if (voice < 0 || !HillsChorus.Calls(bird.Key, Raining, night, _schedule.Random01()))
            {
                return;
            }

            _birds.Sing(voice, at, call);
            CallsStarted++;
            LastBird = bird.Name;
        }

        AudioSource Source(string label, float spatial)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.outputAudioMixerGroup = _group;
            s.playOnAwake = false;
            s.spatialBlend = spatial;
            s.dopplerLevel = 0f;
            s.volume = 0f;
            return s;
        }
    }
}
