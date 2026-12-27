using System;
using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Nature
{
    /// <summary>
    /// The birds you see. Kites and eagles circle high over the listener on still wings; crows, mynas, egrets and parakeets cross
    /// the sky in small parties at tree-top height, each kind at its own speed and wing-beat. Nothing here is scripted to a place:
    /// parties appear at the edge of sight, fly over and are gone, so there are always a few birds about and never the same ones.
    /// </summary>
    public sealed class BirdLife : MonoBehaviour
    {
        [Serializable] public sealed class Kind
        {
            public string Name; public GameObject Prefab;
            public bool Soars;                       // circles on still wings instead of flying across
            public float Speed = 9f;                 // metres per second
            public float BeatsPerSecond = 4f, BeatDegrees = 38f;
            public float Glides;                     // share of the time spent gliding between bursts of wing-beats, 0..1
            public int PartyMin = 1, PartyMax = 3;
            public float HeightMin = 15f, HeightMax = 35f;      // metres above the ground
            public float Commonness = 1f;
        }

        sealed class Bird
        {
            public Kind Kind; public Transform Root, Left, Right; public Vector3 Offset; public float Phase, Seed;
            public float Angle, Radius, Height, Turn;            // soaring: where on its circle, how wide, how high, which way round
        }
        sealed class Party { public Kind Kind; public List<Bird> Birds = new List<Bird>(); public Vector3 Position, Heading, Centre; public float Height; }

        [SerializeField] List<Kind> _kinds = new List<Kind>();
        [SerializeField] int _most = 24;                        // birds in the air at once
        [SerializeField] float _sight = 230f;                   // parties appear and vanish this far from the camera
        [SerializeField] float _quietMin = 4f, _quietMax = 16f; // seconds between one party setting off and the next

        readonly List<Party> _parties = new List<Party>(); float _wait = 1f; uint _random = 0x1234567u;

        public static BirdLife Instance { get; private set; }
        /// <summary>Birds in the air now.</summary>
        public int InTheAir { get { int n = 0; foreach (Party p in _parties) n += p.Birds.Count; return n; } }
        public IReadOnlyList<Kind> Kinds => _kinds;

        public void Configure(List<Kind> kinds) => _kinds = kinds;

        /// <summary>Every bird in the air: its kind, its body and its two wings.</summary>
        public IEnumerable<(string kind, Transform body, Transform leftWing, Transform rightWing)> Birds()
        {
            foreach (Party p in _parties) foreach (Bird b in p.Birds) yield return (p.Kind.Name, b.Root, b.Left, b.Right);
        }

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        float Random01() { _random ^= _random << 13; _random ^= _random >> 17; _random ^= _random << 5; return (_random & 0xFFFFFF) / 16777216f; }

        /// <summary>Height of the ground under a point (the highest terrain there), or the point's own height where there is none.</summary>
        public static float Ground(Vector3 at)
        {
            float best = float.MinValue;
            foreach (Terrain t in Terrain.activeTerrains)
            {
                Vector3 local = at - t.transform.position; Vector3 size = t.terrainData.size;
                if (local.x < 0f || local.z < 0f || local.x > size.x || local.z > size.z) continue;
                best = Mathf.Max(best, t.SampleHeight(at) + t.transform.position.y);
            }
            return best == float.MinValue ? at.y : best;
        }

        void Start()
        {
            // The sky is not empty when the game begins: the soaring birds are already up.
            Camera eye = Camera.main; if (!eye) return;
            foreach (Kind kind in _kinds) if (kind.Soars && kind.Prefab) Launch(kind, eye.transform.position);
        }

        void Update()
        {
            Camera eye = Camera.main; if (!eye || _kinds.Count == 0) return;
            Vector3 here = eye.transform.position; float dt = Time.deltaTime, now = Time.time;
            _wait -= dt;
            if (_wait <= 0f) { _wait = Mathf.Lerp(_quietMin, _quietMax, Random01()); Kind kind = Pick(); if (kind != null && InTheAir + kind.PartyMax <= _most) Launch(kind, here); }
            for (int i = _parties.Count - 1; i >= 0; i--)
            {
                Party party = _parties[i];
                if (party.Kind.Soars)
                {
                    // The circle drifts so as to stay over whoever is watching.
                    Vector3 pull = new Vector3(here.x, 0f, here.z) - new Vector3(party.Centre.x, 0f, party.Centre.z); if (pull.magnitude > 60f) party.Centre += pull.normalized * (3f * dt);
                    foreach (Bird b in party.Birds)
                    {
                        b.Angle += b.Turn * party.Kind.Speed / b.Radius * dt;
                        Vector3 p = party.Centre + new Vector3(Mathf.Cos(b.Angle), 0f, Mathf.Sin(b.Angle)) * b.Radius; p.y = Ground(p) + b.Height + Mathf.Sin(now * 0.11f + b.Seed) * 6f;
                        Vector3 forward = new Vector3(-Mathf.Sin(b.Angle), 0f, Mathf.Cos(b.Angle)) * b.Turn;
                        b.Root.SetPositionAndRotation(p, Quaternion.LookRotation(forward, Vector3.up) * Quaternion.Euler(0f, 0f, 22f * b.Turn));       // banked into the turn
                        float lift = 9f + Mathf.Sin(now * 0.7f + b.Seed) * 3f; Wings(b, lift);                                                       // wings held in a shallow V, trimming
                    }
                    continue;
                }
                party.Position += party.Heading * (party.Kind.Speed * dt);
                bool gone = (new Vector2(party.Position.x - here.x, party.Position.z - here.z)).magnitude > _sight * 1.2f;
                if (gone) { foreach (Bird b in party.Birds) if (b.Root) Destroy(b.Root.gameObject); _parties.RemoveAt(i); continue; }
                Quaternion facing = Quaternion.LookRotation(party.Heading, Vector3.up);
                foreach (Bird b in party.Birds)
                {
                    Vector3 wander = new Vector3(Mathf.Sin(now * 0.6f + b.Seed), Mathf.Sin(now * 0.9f + b.Seed * 2f) * 0.6f, Mathf.Cos(now * 0.5f + b.Seed * 3f)) * 0.8f;
                    Vector3 p = party.Position + facing * b.Offset + wander; p.y = Mathf.Max(Ground(p) + 6f, Ground(party.Position) + party.Height + b.Offset.y + wander.y);
                    // Bursts of wing-beats with glides between, each bird in its own time.
                    bool beating = party.Kind.Glides <= 0f || Mathf.PerlinNoise(now * 0.35f, b.Seed) > party.Kind.Glides;
                    float beat = beating ? Mathf.Sin((now * party.Kind.BeatsPerSecond + b.Phase) * Mathf.PI * 2f) * party.Kind.BeatDegrees : 6f;
                    b.Root.SetPositionAndRotation(p, facing * Quaternion.Euler(-beat * 0.04f, 0f, 0f)); Wings(b, beat);
                }
            }
        }

        static void Wings(Bird b, float degreesUp) { b.Right.localRotation = Quaternion.Euler(0f, 0f, degreesUp); b.Left.localRotation = Quaternion.Euler(0f, 0f, -degreesUp); }

        Kind Pick()
        {
            float total = 0f; foreach (Kind k in _kinds) if (!k.Soars && k.Prefab) total += k.Commonness;
            float roll = Random01() * total; foreach (Kind k in _kinds) { if (k.Soars || !k.Prefab) continue; roll -= k.Commonness; if (roll <= 0f) return k; }
            return null;
        }

        void Launch(Kind kind, Vector3 around)
        {
            var party = new Party { Kind = kind }; int count = kind.PartyMin + (int)(Random01() * (kind.PartyMax - kind.PartyMin + 0.999f)); float bearing = Random01() * Mathf.PI * 2f;
            if (kind.Soars) party.Centre = around + new Vector3(Mathf.Cos(bearing), 0f, Mathf.Sin(bearing)) * Mathf.Lerp(20f, 90f, Random01());
            else
            {
                // From the edge of sight, across and a little to one side of the watcher, and out the other side.
                party.Position = around + new Vector3(Mathf.Cos(bearing), 0f, Mathf.Sin(bearing)) * _sight; float aim = bearing + Mathf.PI + (Random01() - 0.5f) * 0.9f;
                party.Heading = new Vector3(Mathf.Cos(aim), 0f, Mathf.Sin(aim)); party.Height = Mathf.Lerp(kind.HeightMin, kind.HeightMax, Random01());
            }
            for (int i = 0; i < count; i++)
            {
                GameObject go = Instantiate(kind.Prefab, transform); go.name = kind.Name;
                var bird = new Bird { Kind = kind, Root = go.transform, Left = go.transform.Find("WingL"), Right = go.transform.Find("WingR"), Phase = Random01(), Seed = Random01() * 100f };
                if (!bird.Left || !bird.Right) { Destroy(go); continue; }
                if (kind.Soars) { bird.Angle = Random01() * Mathf.PI * 2f; bird.Radius = Mathf.Lerp(35f, 85f, Random01()); bird.Height = Mathf.Lerp(kind.HeightMin, kind.HeightMax, Random01()); bird.Turn = Random01() < 0.5f ? 1f : -1f; }
                else bird.Offset = i == 0 ? Vector3.zero : new Vector3((i % 2 == 0 ? 1f : -1f) * (1.2f + i * 0.9f) * (0.7f + Random01() * 0.6f), (Random01() - 0.5f) * 2f, -i * (1.0f + Random01()));      // a loose, ragged V behind the leader
                party.Birds.Add(bird);
            }
            if (party.Birds.Count > 0) _parties.Add(party);
        }
    }
}
