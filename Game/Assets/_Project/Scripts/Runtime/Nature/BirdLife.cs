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
            public float Legs, Lands;                // length of leg, and how often it is met on the ground; 0: never
            public bool LandsByWater, NeedsWater;    // settles in wet grass by preference; is only seen along water
        }

        sealed class Bird
        {
            public Kind Kind; public Transform Root, Left, Right; public Vector3 Offset; public float Phase, Seed;
            public float Angle, Radius, Height, Turn;            // soaring: where on its circle, how wide, how high, which way round
        }
        sealed class Party { public Kind Kind; public List<Bird> Birds = new List<Bird>(); public Vector3 Position, Heading, Centre; public float Height, Rise = 1f; }        // Rise: 0 as it leaves the ground, 1 at its height
        sealed class Flock { public Kind Kind; public List<Bird> Birds = new List<Bird>(); public Vector3 Centre; public float Until; }

        [SerializeField] List<Kind> _kinds = new List<Kind>();
        [SerializeField] int _most = 24;                        // birds in the air at once
        [SerializeField] float _sight = 230f;                   // parties appear and vanish this far from the camera
        [SerializeField] float _quietMin = 4f, _quietMax = 16f; // seconds between one party setting off and the next

        const float Startled = 9f, StartledByVehicle = 16f; const int FlocksMost = 3;
        readonly List<Flock> _flocks = new List<Flock>(); float _landWait = 2f;
        /// <summary>Birds standing about on the ground now, and how often some have been put to flight.</summary>
        public int OnTheGround { get { int n = 0; foreach (Flock f in _flocks) n += f.Birds.Count; return n; } }
        public int TakenOff { get; private set; }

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

        /// <summary>How much of its climb the bird's party has behind it: 0 as it leaves the ground, 1 at its height.</summary>
        public float Climbed(Transform body) { foreach (Party p in _parties) foreach (Bird b in p.Birds) if (b.Root == body) return p.Rise; return 1f; }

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
            bool dry = (!World.Weather.Instance || World.Weather.Instance.Raining < 0.4f) && !(World.Daylight.Instance && World.Daylight.Elevation(World.Daylight.Instance.Hour) < -1f); Settled(here, dt, now, dry); _wait -= dt;
            if (_wait <= 0f && dry) { _wait = Mathf.Lerp(_quietMin, _quietMax, Random01()); Kind kind = Pick(); if (kind != null && InTheAir + kind.PartyMax <= _most) Launch(kind, here); }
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
                party.Rise = Mathf.MoveTowards(party.Rise, 1f, dt * 3.2f / Mathf.Max(3f, party.Height)); bool up = party.Rise < 1f; party.Position += party.Heading * (party.Kind.Speed * Mathf.Lerp(0.45f, 1f, party.Rise) * dt);
                bool gone = (new Vector2(party.Position.x - here.x, party.Position.z - here.z)).magnitude > _sight * 1.2f;
                if (gone) { foreach (Bird b in party.Birds) if (b.Root) Destroy(b.Root.gameObject); _parties.RemoveAt(i); continue; }
                Quaternion facing = Quaternion.LookRotation(party.Heading, Vector3.up);
                foreach (Bird b in party.Birds)
                {
                    Vector3 wander = new Vector3(Mathf.Sin(now * 0.6f + b.Seed), Mathf.Sin(now * 0.9f + b.Seed * 2f) * 0.6f, Mathf.Cos(now * 0.5f + b.Seed * 3f)) * 0.8f;
                    Vector3 p = party.Position + facing * b.Offset + wander; p.y = Mathf.Max(Ground(p) + Mathf.Min(6f, party.Height) * party.Rise, Ground(party.Position) + (party.Height + b.Offset.y + wander.y) * party.Rise + 0.1f);
                    // Bursts of wing-beats with glides between, each bird in its own time.
                    bool beating = up || party.Kind.Glides <= 0f || Mathf.PerlinNoise(now * 0.35f, b.Seed) > party.Kind.Glides;
                    float beat = beating ? Mathf.Sin((now * party.Kind.BeatsPerSecond * (up ? 1.4f : 1f) + b.Phase) * Mathf.PI * 2f) * party.Kind.BeatDegrees : 6f;
                    b.Root.SetPositionAndRotation(p, facing * Quaternion.Euler(-beat * 0.04f - (up ? 24f * (1f - party.Rise) : 0f), 0f, 0f)); Wings(b, beat);
                }
            }
        }

        static void Wings(Bird b, float degreesUp) { b.Right.localRotation = Quaternion.Euler(0f, 0f, degreesUp); b.Left.localRotation = Quaternion.Euler(0f, 0f, -degreesUp); }

        // ---- on the ground
        static void Fold(Bird b, bool folded)
        {
            Transform legs = b.Root.Find("Legs"); if (legs) legs.gameObject.SetActive(folded); Vector3 s = folded ? new Vector3(0.42f, 1f, 0.95f) : Vector3.one; b.Right.localScale = s; b.Left.localScale = new Vector3(-s.x, s.y, s.z);
            if (folded) { b.Right.localRotation = Quaternion.Euler(0f, 62f, -58f); b.Left.localRotation = Quaternion.Euler(0f, -62f, 58f); }
        }

        void Settled(Vector3 here, float dt, float now, bool dry)
        {
            if ((_landWait -= dt) <= 0f) { _landWait = 3f + Random01() * 6f; if (dry && _flocks.Count < FlocksMost) Land(here); }
            for (int i = _flocks.Count - 1; i >= 0; i--)
            {
                Flock f = _flocks[i]; float away = Flat(f.Centre - here); if (away > 150f) { foreach (Bird b in f.Birds) if (b.Root) Destroy(b.Root.gameObject); _flocks.RemoveAt(i); continue; }
                Vector3? from = away < Startled && Mathf.Abs(here.y - f.Centre.y) < 15f ? here : (Vector3?)null; if (from == null) foreach (Vehicles.VehicleController v in Vehicles.VehicleController.All) if (v && v.Velocity.sqrMagnitude > 4f && (v.transform.position - f.Centre).sqrMagnitude < StartledByVehicle * StartledByVehicle) { from = v.transform.position; break; }
                if (from != null || now > f.Until || !dry) { TakeOff(f, from ?? f.Centre - new Vector3(Random01() - 0.5f, 0f, Random01() - 0.5f)); _flocks.RemoveAt(i); continue; }
                foreach (Bird b in f.Birds)
                {
                    // Pecks, looks up, takes a few steps, turns.
                    float t = now * 0.45f + b.Seed, peck = Mathf.Clamp01(Mathf.PerlinNoise(t, b.Seed) * 3f - 1.5f) * (0.6f + 0.4f * Mathf.Abs(Mathf.Sin(now * 7f + b.Seed))), step = Mathf.Clamp01(Mathf.PerlinNoise(b.Seed, t * 0.7f) * 4f - 2.4f); b.Angle += (Mathf.PerlinNoise(t * 0.5f, 7f + b.Seed) - 0.5f) * 90f * dt * (0.2f + step);
                    Vector3 p = b.Root.position, way = Quaternion.Euler(0f, b.Angle, 0f) * Vector3.forward; if (Flat(p + way - f.Centre) > 5f) b.Angle += 140f * dt; p += way * (0.35f * step * dt); p.y = b.Height + f.Kind.Legs + Mathf.Abs(Mathf.Sin(now * 9f + b.Seed)) * 0.012f * step; b.Root.SetPositionAndRotation(p, Quaternion.Euler(-14f + peck * 52f, b.Angle, 0f));
                    if (step > 0.1f && (Time.frameCount + (int)b.Seed) % 6 == 0) b.Height = Mathf.Lerp(b.Height, Ground(p), 0.6f);
                }
            }
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        // Somewhere open and not too steep, in sight but not near; by the water for those that like it.
        void Land(Vector3 here)
        {
            float total = 0f; foreach (Kind k in _kinds) if (k.Prefab) total += k.Lands; if (total <= 0f) return; float roll = Random01() * total; Kind kind = null; foreach (Kind k in _kinds) { if (!k.Prefab || k.Lands <= 0f) continue; kind = k; if ((roll -= k.Lands) <= 0f) break; }
            for (int go = 0; go < 6; go++)
            {
                float a = Random01() * Mathf.PI * 2f, r = Mathf.Lerp(32f, 85f, Random01()); var at = new Vector3(here.x + Mathf.Cos(a) * r, 0f, here.z + Mathf.Sin(a) * r); at.y = Ground(at); if (Mathf.Abs(at.y - here.y) > 45f) continue; if (World.WaterMap.Find(at + Vector3.up * 0.2f, out float level) && level > at.y - 0.05f) continue;
                if (!Physics.Raycast(at + Vector3.up * 12f, Vector3.down, out RaycastHit hit, 14f, ~0, QueryTriggerInteraction.Ignore) || !(hit.collider is TerrainCollider) || hit.normal.y < 0.93f || hit.point.y > at.y + 0.4f) continue;        // not in a tree, not on a roof or the road
                if (kind.LandsByWater && go < 5) { bool near = false; for (int k = 0; k < 8 && !near; k++) { var w = at + Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward * 22f; near = World.WaterMap.Find(w, out float _); } if (!near && Random01() < 0.7f) continue; }
                var flock = new Flock { Kind = kind, Centre = at, Until = Time.time + 40f + Random01() * 90f }; int count = kind.PartyMin + (int)(Random01() * (kind.PartyMax - kind.PartyMin + 0.999f));
                for (int i = 0; i < count; i++)
                {
                    GameObject one = Instantiate(kind.Prefab, transform); one.name = kind.Name; var bird = new Bird { Kind = kind, Root = one.transform, Left = one.transform.Find("WingL"), Right = one.transform.Find("WingR"), Phase = Random01(), Seed = Random01() * 100f, Angle = Random01() * 360f }; if (!bird.Left || !bird.Right) { Destroy(one); continue; }
                    var p = at + new Vector3(Random01() * 7f - 3.5f, 0f, Random01() * 7f - 3.5f); bird.Height = p.y = Ground(p); p.y += kind.Legs; one.transform.SetPositionAndRotation(p, Quaternion.Euler(-14f, bird.Angle, 0f)); Fold(bird, true); flock.Birds.Add(bird);
                }
                if (flock.Birds.Count > 0) _flocks.Add(flock); return;
            }
        }

        // All together, away from what frightened them, climbing hard until they are over the trees.
        void TakeOff(Flock f, Vector3 from)
        {
            Vector3 way = f.Centre - from; way.y = 0f; if (way.sqrMagnitude < 0.01f) way = Vector3.forward; way = Quaternion.Euler(0f, (Random01() - 0.5f) * 50f, 0f) * way.normalized; Quaternion facing = Quaternion.LookRotation(way); var party = new Party { Kind = f.Kind, Position = f.Centre, Heading = way, Height = Mathf.Lerp(f.Kind.HeightMin, f.Kind.HeightMax, Random01()), Rise = 0f };
            foreach (Bird b in f.Birds) { if (!b.Root) continue; Fold(b, false); b.Offset = Quaternion.Inverse(facing) * (b.Root.position - f.Centre); b.Offset.y = (Random01() - 0.5f) * 2f; party.Birds.Add(b); } if (party.Birds.Count > 0) { _parties.Add(party); TakenOff++; }
        }

        // Along water only: is there any here?
        static bool Water(Vector3 at) { for (int k = 0; k < 12; k++) { var w = at + Quaternion.Euler(0f, k * 30f, 0f) * Vector3.forward * (k % 2 == 0 ? 25f : 55f); if (World.WaterMap.Find(w, out float _)) return true; } return false; }

        Kind Pick()
        {
            Camera eye = Camera.main; bool water = eye && Water(eye.transform.position); float total = 0f; foreach (Kind k in _kinds) if (!k.Soars && k.Prefab && (water || !k.NeedsWater)) total += k.Commonness;
            float roll = Random01() * total; foreach (Kind k in _kinds) { if (k.Soars || !k.Prefab || k.NeedsWater && !water) continue; roll -= k.Commonness; if (roll <= 0f) return k; }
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
