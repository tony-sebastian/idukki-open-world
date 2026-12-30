using System.Collections.Generic;
using Idukki.Player;
using Idukki.World;
using UnityEngine;

namespace Idukki.Animals
{
    /// <summary>
    /// Puts crocodiles into the reservoirs near the player and takes them away behind him. Where they live is fixed by the place, so the same bay has its crocodile
    /// every time; there are none in rivers and streams. Also tells the fish what to be afraid of.
    /// </summary>
    public sealed class WaterLife : MonoBehaviour
    {
        const float Patch = 150f, Out = 210f, Gone = 330f, Chance = 0.5f; const int Most = 5;

        [SerializeField] GameObject _crocodile; readonly Dictionary<(int, int), Crocodile> _lives = new Dictionary<(int, int), Crocodile>(); readonly HashSet<(int, int)> _none = new HashSet<(int, int)>(); float _wait; PlayerSession _session; PlayerWalker _man;

        /// <summary>Tests switch them off, so that nobody is bitten by chance.</summary>
        public static bool On { get; set; } = true;
        public void Configure(GameObject crocodile) => _crocodile = crocodile;

        public Crocodile Put(Vector3 at, float heading, Crocodile.Mood mood) { var c = Instantiate(_crocodile, transform).GetComponent<Crocodile>(); c.Settle(at, heading, mood); return c; }

        void Update()
        {
            if (!_session) { _session = FindAnyObjectByType<PlayerSession>(); if (!_session) return; _man = _session.GetComponent<PlayerWalker>(); }
            FishSchools.Feared.Clear(); if (_session.Current == PlayerSession.Mode.OnFoot && _man.WaterDepth > 0.4f) FishSchools.Feared.Add(_man.transform.position + Vector3.up * Mathf.Min(1f, _man.WaterDepth * 0.5f)); foreach (Crocodile c in Crocodile.All) FishSchools.Feared.Add(c.transform.position + c.transform.forward);
            if ((_wait -= Time.deltaTime) > 0f) return; _wait = 0.5f; Camera eye = Camera.main; if (!eye) return; Vector3 here = eye.transform.position; var gone = new List<(int, int)>();
            foreach (var pair in _lives) if (!On || !pair.Value || Flat(pair.Value.transform.position - here) > Gone) { if (pair.Value) Destroy(pair.Value.gameObject); gone.Add(pair.Key); } foreach (var key in gone) _lives.Remove(key); if (!On || !_crocodile) return;
            int cx = Mathf.FloorToInt(here.x / Patch), cz = Mathf.FloorToInt(here.z / Patch);
            for (int dx = -2; dx <= 2; dx++) for (int dz = -2; dz <= 2; dz++)
            {
                var key = (cx + dx, cz + dz); if (_lives.Count >= Most || _lives.ContainsKey(key) || _none.Contains(key)) continue; var rnd = new System.Random(unchecked(key.Item1 * 73856093 ^ key.Item2 * 19349663)); if (rnd.NextDouble() > Chance) { _none.Add(key); continue; } bool unknown = false;
                for (int k = 0; k < 14; k++)
                {
                    var at = new Vector3((key.Item1 + (float)rnd.NextDouble()) * Patch, 0f, (key.Item2 + (float)rnd.NextDouble()) * Patch); if (Flat(at - here) > Out) { unknown = true; continue; } if (!WaterMap.Find(at, out Water w) || !Rules.Water.QuietReach.IsOne(w.Lake, w.HalfWidth, w.Flow.magnitude)) continue; at.y = w.Surface; float deep = w.Surface - Ground.Height(at, w.Surface); if (deep is < 0.9f or > 5f || Flat(at - here) < 25f) continue;
                    at.y -= 0.245f; _lives[key] = Put(at, (float)rnd.NextDouble() * 360f, Crocodile.Mood.Drifting); break;
                }
                if (!unknown && !_lives.ContainsKey(key)) _none.Add(key);
            }
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    }
}
