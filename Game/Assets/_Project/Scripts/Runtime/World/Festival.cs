using System.Collections.Generic;
using Idukki.Player;
using UnityEngine;

namespace Idukki.World
{
    /// <summary>
    /// The festival of a town: strings of paper flags over the road, a drum troupe beside it and people who have come to listen. One town in three has its festival at a time and the feast moves on after a while, but never
    /// while the player is there to see it put up or taken down. The drummers play to the recording: its beats are found beforehand (Tools/audio/make_festival.py) and every stroke lands on one.
    /// </summary>
    public sealed class Festival : MonoBehaviour
    {
        const float Lasts = 1500f, NotNearerThan = 240f, ToldWithin = 95f;
        public static readonly List<Festival> All = new List<Festival>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => All.Clear();

        [SerializeField] string _town = ""; [SerializeField] GameObject _all; [SerializeField] AudioSource _sound; [SerializeField] float[] _beats = new float[0], _strength = new float[0]; [SerializeField] bool _first;
        float _wait; bool _told, _held;

        public string Town => _town;
        public bool On { get => _all && _all.activeSelf; }
        /// <summary>Keeps it on or off whatever the time (tests, god mode).</summary>
        public void Hold(bool on) { _held = true; Switch(on); }
        public void Configure(string town, GameObject all, AudioSource sound, float[] beats, float[] strength, bool first) { _town = town; _all = all; _sound = sound; _beats = beats; _strength = strength; _first = first; }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);
        void Start() { if (!_held) Switch(Due); }

        bool Due { get { int when = Mathf.FloorToInt(Time.timeSinceLevelLoad / Lasts); if (_first && when == 0) return true; int sum = when * 7; foreach (char c in _town) sum = unchecked(sum * 31 + c); return Mathf.Abs(sum % 3) == 0; } }

        void Switch(bool on) { if (!_all || _all.activeSelf == on) return; _all.SetActive(on); _told = false; }

        void Update()
        {
            if ((_wait -= Time.deltaTime) > 0f || !PlayerSession.Instance) return; _wait = 1f; Camera view = Camera.main; Vector3 me = view ? view.transform.position : PlayerSession.Instance.transform.position; float far = Vector3.Distance(me, _sound ? _sound.transform.position : transform.position);
            if (!_held && far > NotNearerThan) Switch(Due); if (!On) return;
            if (_sound && _sound.clip) { bool plays = !(Weather.Instance && Weather.Instance.Raining > 0.55f); if (plays != _sound.isPlaying) { if (plays) _sound.Play(); else _sound.Pause(); } }
            if (!_told && far < ToldWithin && PlayerSession.Instance.TryGetComponent(out HomeLife life)) { _told = true; life.Tell($"Festival in {_town}"); }
        }

        /// <summary>For a hand that takes every n-th beat, from the given one: seconds since its last stroke, seconds to its next, and how hard that one is (0 to 1). False when nobody plays.</summary>
        public bool Beat(int every, int from, float least, out float since, out float until, out float force)
        {
            since = until = force = 0f; if (!On || !_sound || !_sound.isPlaying || !_sound.clip || _beats.Length < 8) return false; float t = _sound.timeSamples / (float)_sound.clip.frequency, length = _sound.clip.length; int n = _beats.Length, at = System.Array.BinarySearch(_beats, t); if (at < 0) at = ~at;          // the first beat at or after now
            bool Mine(int i) { int k = (i % n + n) % n; return (k % every) == from && _strength[k] >= least; } float When(int i) => _beats[(i % n + n) % n] + length * Mathf.Floor(i / (float)n);
            int next = at, last = at - 1; for (int guard = 0; guard < 24 && !Mine(next); guard++) next++; for (int guard = 0; guard < 24 && !Mine(last); guard++) last--; since = t - When(last); until = When(next) - t; force = _strength[(next % n + n) % n]; return true;
        }
    }
}
