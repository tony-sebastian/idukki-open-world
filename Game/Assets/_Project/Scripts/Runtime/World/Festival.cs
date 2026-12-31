using System.Collections.Generic;
using Idukki.Player;
using Idukki.Rules.World;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Idukki.World
{
    /// <summary>
    /// The festival of a town: strings of paper flags over the road, a drum troupe beside it and people who have come to listen. One town in three has its
    /// festival at a time and the feast moves on after a while, but never
    /// while the player is there to see it put up or taken down. The drummers play to the recording: its beats are found beforehand
    /// (Tools/audio/make_festival.py) and every stroke lands on one.
    /// </summary>
    public sealed class Festival : MonoBehaviour
    {
        const float NotNearerThan = 240f;
        const float ToldWithin = 95f;

        [NoAutoStaticsCleanup]
        public static readonly List<Festival> All = new List<Festival>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => All.Clear();

        [SerializeField]
        string _town = "";

        [SerializeField]
        GameObject _all;

        [SerializeField]
        AudioSource _sound;

        [SerializeField]
        float[] _beats = System.Array.Empty<float>();

        [SerializeField]
        float[] _strength = System.Array.Empty<float>();

        [SerializeField]
        bool _first;
        float _wait;
        bool _told;
        bool _held;

        public string Town => _town;
        public bool On
        {
            get => _all && _all.activeSelf;
        }

        /// <summary>Keeps it on or off whatever the time (tests, god mode).</summary>
        public void Hold(bool on)
        {
            _held = true;
            Switch(on);
        }

        public void Configure(string town, GameObject all, AudioSource sound, float[] beats, float[] strength, bool first)
        {
            _town = town;
            _all = all;
            _sound = sound;
            _beats = beats;
            _strength = strength;
            _first = first;
        }

        void OnEnable() => All.Add(this);

        void OnDisable() => All.Remove(this);

        void Start()
        {
            if (!_held)
            {
                Switch(Due);
            }
        }

        bool Due => FestivalCalendar.IsOn(_town, _first, Time.timeSinceLevelLoad);

        void Switch(bool on)
        {
            if (!_all || _all.activeSelf == on)
            {
                return;
            }

            _all.SetActive(on);
            _told = false;
        }

        void Update()
        {
            if ((_wait -= Time.deltaTime) > 0f || !PlayerSession.Instance)
            {
                return;
            }

            _wait = 1f;
            Camera view = Camera.main;
            Vector3 me = view ? view.transform.position : PlayerSession.Instance.transform.position;
            float far = Vector3.Distance(me, _sound ? _sound.transform.position : transform.position);
            if (!_held && far > NotNearerThan)
            {
                Switch(Due);
            }

            if (!On)
            {
                return;
            }

            if (_sound && _sound.clip)
            {
                bool plays = !(Weather.Instance && Weather.Instance.Raining > 0.55f);
                if (plays != _sound.isPlaying)
                {
                    if (plays)
                    {
                        _sound.Play();
                    }
                    else
                    {
                        _sound.Pause();
                    }
                }
            }
            if (!_told && far < ToldWithin && PlayerSession.Instance.TryGetComponent(out HomeLife life))
            {
                _told = true;
                life.Tell($"Festival in {_town}");
            }
        }

        /// <summary>For a hand that takes every n-th beat, from the given one: seconds since its last stroke, seconds to its next, and how hard that one is (0
        /// to 1). False when nobody plays.</summary>
        public bool Beat(int every, int from, float least, out float since, out float until, out float force)
        {
            since = until = force = 0f;
            if (!On || !_sound || !_sound.isPlaying || !_sound.clip || _beats.Length < DrumBeats.Fewest)
            {
                return false;
            }

            float now = _sound.timeSamples / (float)_sound.clip.frequency;
            Stroke hand = DrumBeats.Around(_beats, _strength, _sound.clip.length, now, every, from, least);
            since = hand.Since;
            until = hand.Until;
            force = hand.Force;
            return true;
        }
    }
}
