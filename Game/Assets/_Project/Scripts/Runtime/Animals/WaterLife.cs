using System.Collections.Generic;
using Idukki.Player;
using Idukki.Rules.Water;
using Idukki.World;
using UnityEngine;

namespace Idukki.Animals
{
    /// <summary>
    /// Puts crocodiles into the quiet water near the player and takes them away behind him (Rules/Water/CrocodileWaters says where they live).
    /// Also tells the fish what to be afraid of.
    /// </summary>
    public sealed class WaterLife : MonoBehaviour
    {
        [SerializeField] GameObject _crocodile;

        readonly Dictionary<(int X, int Z), Crocodile> _lives = new Dictionary<(int X, int Z), Crocodile>();
        readonly HashSet<(int X, int Z)> _none = new HashSet<(int X, int Z)>();
        readonly List<(int X, int Z)> _left = new List<(int X, int Z)>();
        float _wait;
        PlayerSession _session;
        PlayerWalker _man;

        /// <summary>Tests switch them off, so that nobody is bitten by chance.</summary>
        public static bool On { get; set; } = true;

        public void Configure(GameObject crocodile) => _crocodile = crocodile;

        public Crocodile Put(Vector3 at, float heading, Crocodile.Mood mood)
        {
            var c = Instantiate(_crocodile, transform).GetComponent<Crocodile>();
            c.Settle(at, heading, mood);
            return c;
        }

        void Update()
        {
            if (!_session && !FindHim()) return;
            TellTheFish();
            _wait -= Time.deltaTime;
            Camera eye = Camera.main;
            if (_wait > 0f || !eye) return;
            _wait = CrocodileWaters.LooksEvery;
            Vector3 here = eye.transform.position;
            TakeAway(here);
            if (On && _crocodile) LookRound(here);
        }

        bool FindHim()
        {
            _session = FindAnyObjectByType<PlayerSession>();
            if (_session) _man = _session.GetComponent<PlayerWalker>();
            return _session;
        }

        void TellTheFish()
        {
            FishSchools.Feared.Clear();
            bool wades = CrocodileWaters.FishFear(_man.WaterDepth, out float height);
            if (wades && _session.Current == PlayerSession.Mode.OnFoot) FishSchools.Feared.Add(_man.transform.position + Vector3.up * height);
            foreach (Crocodile c in Crocodile.All) FishSchools.Feared.Add(c.transform.position + c.transform.forward);
        }

        void TakeAway(Vector3 here)
        {
            _left.Clear();
            foreach (KeyValuePair<(int X, int Z), Crocodile> one in _lives)
            {
                if (On && one.Value && !CrocodileWaters.Left(Flat(one.Value.transform.position - here))) continue;
                if (one.Value) Destroy(one.Value.gameObject);
                _left.Add(one.Key);
            }

            foreach ((int X, int Z) square in _left) _lives.Remove(square);
        }

        void LookRound(Vector3 here)
        {
            int x = CrocodileWaters.SquareOf(here.x), z = CrocodileWaters.SquareOf(here.z);
            for (int dx = -CrocodileWaters.Around; dx <= CrocodileWaters.Around; dx++)
            {
                for (int dz = -CrocodileWaters.Around; dz <= CrocodileWaters.Around; dz++)
                {
                    (int X, int Z) square = (x + dx, z + dz);
                    if (_lives.Count < CrocodileWaters.Most && !_lives.ContainsKey(square) && !_none.Contains(square)) LookAt(square, here);
                }
            }
        }

        void LookAt((int X, int Z) square, Vector3 here)
        {
            System.Random dice = CrocodileWaters.DiceOf(square.X, square.Z);
            bool allSeen = true;
            int tries = CrocodileWaters.HasOne(dice) ? CrocodileWaters.Places : 0;
            for (int k = 0; k < tries; k++)
            {
                var at = new Vector3(CrocodileWaters.PlaceIn(square.X, dice), 0f, CrocodileWaters.PlaceIn(square.Z, dice));
                float away = Flat(at - here);
                if (CrocodileWaters.TooFarToSay(away)) allSeen = false;
                else if (Lies(ref at, away))
                {
                    _lives[square] = Put(at, (float)dice.NextDouble() * 360f, Crocodile.Mood.Drifting);
                    return;
                }
            }

            if (allSeen) _none.Add(square);
        }

        static bool Lies(ref Vector3 at, float away)
        {
            if (!WaterMap.Find(at, out Water w) || !QuietReach.IsOne(w.Lake, w.HalfWidth, w.Flow.magnitude)) return false;
            at.y = w.Surface - CrocodileWaters.Hangs;
            return CrocodileWaters.Suits(w.Surface - Ground.Height(new Vector3(at.x, w.Surface, at.z), w.Surface), away);
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    }
}
