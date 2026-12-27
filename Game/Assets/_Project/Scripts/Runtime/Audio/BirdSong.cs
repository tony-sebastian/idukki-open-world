using System.Collections.Generic;
using Idukki.Core;
using UnityEngine;
using UnityEngine.Audio;

namespace Idukki.Audio
{
    /// <summary>
    /// The birds you hear. Every few seconds one of the hill country's birds calls from somewhere in the trees around the listener
    /// (or from the sky, for a kite or an eagle), near enough to place by ear and never loud. Calls are made from recipes
    /// (<see cref="BirdCalls"/>), a few performances of each kept so that the same bird does not repeat itself note for note.
    /// </summary>
    public sealed class BirdSong : MonoBehaviour
    {
        [SerializeField] AudioMixerGroup _group;
        [SerializeField] int _voices = 5;                       // how many birds can be calling at once
        [SerializeField] float _quietMin = 1.2f, _quietMax = 6.5f;   // seconds between one bird starting and the next
        [SerializeField] int _performances = 3;                 // different renderings kept of each call
        [SerializeField] int _sampleRate = 32000;

        readonly List<AudioSource> _sources = new List<AudioSource>(); readonly Dictionary<int, AudioClip> _clips = new Dictionary<int, AudioClip>();
        float _wait = 2.5f, _totalCommonness; uint _random = 0x9E3779B9u; int _last = -1;

        /// <summary>How many calls have been started since the scene began.</summary>
        public int CallsStarted { get; private set; }
        /// <summary>The bird that called most recently, or null.</summary>
        public string LastBird { get; private set; }

        public void Configure(AudioMixerGroup group) => _group = group;

        void Awake()
        {
            foreach (BirdCall call in BirdCalls.All) _totalCommonness += call.Commonness;
            for (int i = 0; i < _voices; i++)
            {
                var go = new GameObject("Bird " + (i + 1)); go.transform.SetParent(transform, false);
                var source = go.AddComponent<AudioSource>(); source.outputAudioMixerGroup = _group; source.playOnAwake = false; source.spatialBlend = 1f; source.dopplerLevel = 0f;
                source.rolloffMode = AudioRolloffMode.Linear; source.minDistance = 6f; source.spread = 25f; _sources.Add(source);
            }
        }

        float Random01() { _random ^= _random << 13; _random ^= _random >> 17; _random ^= _random << 5; return (_random & 0xFFFFFF) / 16777216f; }

        void Update()
        {
            if (GameState.MenuOpen) return;
            _wait -= Time.deltaTime; if (_wait > 0f) return;
            _wait = Mathf.Lerp(_quietMin, _quietMax, Random01() * Random01());        // mostly short gaps, now and then a long hush
            AudioSource free = null; foreach (AudioSource s in _sources) if (!s.isPlaying) { free = s; break; }
            Camera ears = Camera.main; if (!free || !ears) return;
            Sing(free, ears.transform.position, Pick());
        }

        int Pick()
        {
            for (int attempt = 0; attempt < 4; attempt++)
            {
                float roll = Random01() * _totalCommonness; int chosen = 0;
                for (int i = 0; i < BirdCalls.All.Length; i++) { roll -= BirdCalls.All[i].Commonness; if (roll <= 0f) { chosen = i; break; } }
                if (chosen != _last) return _last = chosen;                              // not the same bird twice running
            }
            return _last;
        }

        /// <summary>Has one bird call now from a place around <paramref name="listener"/> that suits it.</summary>
        public void Sing(AudioSource source, Vector3 listener, int bird)
        {
            BirdCall call = BirdCalls.All[bird]; int performance = (int)(Random01() * _performances), key = bird * 16 + performance;
            if (!_clips.TryGetValue(key, out AudioClip clip))
            {
                float[] samples = BirdCalls.Render(call, _sampleRate, (uint)(key * 2654435761u + 17u));
                clip = AudioClip.Create(call.Bird, samples.Length, 1, _sampleRate, false); clip.SetData(samples, 0); _clips[key] = clip;
            }
            // Somewhere between close by and two thirds of the way to where it could no longer be heard; in the canopy, or up in the sky.
            float bearing = Random01() * Mathf.PI * 2f, distance = Mathf.Lerp(18f, call.ReachMetres * 0.66f, Random01()), height = call.Soars ? Mathf.Lerp(45f, 110f, Random01()) : Mathf.Lerp(5f, 22f, Random01());
            source.transform.position = listener + new Vector3(Mathf.Cos(bearing) * distance, height, Mathf.Sin(bearing) * distance);
            source.maxDistance = call.ReachMetres; source.clip = clip; source.volume = 1f; source.Play(); CallsStarted++; LastBird = call.Bird;
        }
    }
}
