using System.Collections.Generic;
using System.Linq;
using Idukki.Audio;
using Idukki.Player;
using Idukki.Rules.Water;
using Idukki.Vehicles;
using Idukki.World;
using UnityEngine;

namespace Idukki.Animals
{
    /// <summary>
    /// A mugger in the world: what it sees, where it goes, and the bank and the water under it. What it is about is the rule's
    /// (Rules/Water/CrocodileMind), how its body moves <see cref="CrocodileBody"/>'s. It goes for the player only.
    /// </summary>
    public sealed class Crocodile : MonoBehaviour
    {
        const float Snout = 1.62f;
        const float SwimsIn = 0.55f;
        const float DivesIn = 0.9f;
        const float WadesIn = 0.12f;
        const float NoOne = 999f;

        public static readonly List<Crocodile> All = new List<Crocodile>();

        CrocodileMind _mind;
        CrocodileBody _body;
        PlayerSession _session;
        PlayerWalker _man;
        PlayerHealth _health;
        Vector3 _home, _goal;
        float _heading, _depth, _bend, _dry;

        public CrocodileMood Now => _mind.Now;

        public float Speed { get; private set; }

        public int Bites { get; private set; }

        public void Settle(Vector3 home, float heading, CrocodileMood mood)
        {
            _home = _goal = home;
            _heading = heading;
            _mind = new CrocodileMind(mood, new System.Random(Random.Range(0, int.MaxValue)));
            _depth = mood == CrocodileMood.Basking ? 0f : CrocodileMind.EyesOut;
            transform.SetPositionAndRotation(home, Quaternion.Euler(0f, heading, 0f));
        }

        static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        // How deep the water is at a place; nothing where there is none.
        static float Deep(Vector3 at, out Water water)
        {
            if (!WaterMap.Find(at, out water)) return 0f;
            return water.Surface - Ground.Height(new Vector3(at.x, water.Surface, at.z), water.Surface);
        }

        void Awake() => _body = new CrocodileBody(transform);

        void OnEnable() => All.Add(this);

        void OnDisable() => All.Remove(this);

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f || _mind == null) return;
            Vector3 at = transform.position;
            bool swims = Deep(at, out Water water) > SwimsIn;
            bool man = Man(out Vector3 him);
            _mind.Step(See(at, water, swims, man, him), Mathf.PerlinNoise(Time.time * 0.05f, _home.x), dt);
            if (_mind.FacesHim) Face(him, 70f, dt);
            if (_mind.Splashes) Splash(new Vector3(at.x, water.Surface, at.z) + transform.forward * 1.4f);
            if (_mind.Bite > 0f) Bite(him);
            Choose(him);
            Move(at, swims, dt);
        }

        void LateUpdate()
        {
            if (_mind == null) return;
            _body.Pose(Speed, _dry, _bend, _mind.Holds ? 3f : _mind.Jaw, Mathf.Min(Time.deltaTime, 0.05f));
        }

        bool Man(out Vector3 at)
        {
            if (!_session)
            {
                _session = PlayerSession.Instance;
                _man = _session ? _session.GetComponent<PlayerWalker>() : null;
                _health = _session ? _session.GetComponent<PlayerHealth>() : null;
            }

            at = _session ? _session.transform.position : default;
            return _session && _session.Current == PlayerSession.Mode.OnFoot && !_health.IsDown;
        }

        CrocodileSight See(Vector3 at, Water water, bool swims, bool man, Vector3 him)
        {
            bool sameWater = man && swims && _man.WaterDepth > 0.7f && WaterMap.Find(him, out Water his) && Mathf.Abs(his.Surface - water.Surface) < 0.5f;
            return new CrocodileSight
            {
                Away = man ? Flat(at, him) : NoOne,
                FromTheSnout = man ? Flat(at + transform.forward * (Snout - 0.35f), him) : NoOne,
                Prey = sameWater,
                Swimming = swims,
                ToTheGoal = Flat(at, _goal),
                Noise = VehicleController.All.Any(v => v && v.Occupied && Flat(v.transform.position, at) < 13f),
            };
        }

        void Bite(Vector3 him)
        {
            Bites++;
            _body.Snap();
            _health.Damage(_mind.Bite);
            EffectSounds.Play("Splash_Small", him, 0.7f, 8f);
            if (WaterMap.Find(him, out Water w)) WaterEffects.Splash(new Vector3(him.x, w.Surface, him.z), 0.55f);
        }

        static void Splash(Vector3 at)
        {
            WaterEffects.Splash(at, 0.5f);
            EffectSounds.Play("Splash_Big", at, 0.8f, 10f);
        }

        void Choose(Vector3 him)
        {
            switch (_mind.Goal)
            {
                case CrocodileGoal.Him:
                    _goal = him;
                    break;
                case CrocodileGoal.Anywhere:
                    _goal = Somewhere(_mind.Wanders);
                    break;
                case CrocodileGoal.AwayFromHim:
                    _goal = OpenWater(him);
                    break;
                case CrocodileGoal.ABank:
                    bool lies = Bank(out Vector3 bank);
                    if (lies) _goal = bank;
                    _mind.FoundABank(lies);
                    break;
                case CrocodileGoal.DeepWater:
                    bool deep = NearestWater(out Vector3 there);
                    if (deep) _home = there;
                    _goal = _home;
                    _mind.FoundWater(deep);
                    break;
            }
        }

        void Move(Vector3 at, bool swims, float dt)
        {
            bool walks = Now == CrocodileMood.Walking, basks = Now == CrocodileMood.Basking;
            if (!basks) Face(_goal, _mind.Turns, dt);
            Speed = Mathf.MoveTowards(Speed, _mind.Speed, _mind.Quickens * dt);
            Vector3 step = at + transform.forward * (Speed * dt);
            bool wet = Deep(step, out Water water) > (walks ? WadesIn : SwimsIn);
            if (!wet && !walks && !basks)          // it would run aground: back towards where it lives
            {
                Speed = 0f;
                _goal = _home;
                step = swims ? at : Vector3.MoveTowards(at, _home, 0.6f * dt);
                Face(_home, 60f, dt);
                wet = Deep(step, out water) > WadesIn;
            }

            float bed = Ground.Height(new Vector3(step.x, at.y, step.z), at.y), y = bed;
            _depth = wet ? Mathf.MoveTowards(_depth, _mind.Depth, _mind.Dives * dt) : CrocodileMind.EyesOut;
            if (wet)
            {
                y = Mathf.Max(bed, water.Surface - _depth);
                step += water.Flow * (0.4f * dt);
            }

            step.y = Mathf.Abs(at.y - y) > 3f ? y : Mathf.MoveTowards(at.y, y, 2f * dt);
            _dry = Mathf.MoveTowards(_dry, wet && y > bed + 0.03f ? 0f : 1f, dt * 1.2f);
            Quaternion lies = Quaternion.FromToRotation(Vector3.up, Slope(step, bed)) * Quaternion.Euler(0f, _heading, 0f);
            transform.SetPositionAndRotation(step, Quaternion.Slerp(transform.rotation, lies, 1f - Mathf.Exp(-6f * dt)));
            if (wet && _depth < 0.5f && Speed > 0.5f) WaterEffects.Wake(new Vector3(step.x, water.Surface, step.z), transform.forward * Speed, transform.right * 0.25f, dt);
        }

        // On land it lies as the ground does.
        Vector3 Slope(Vector3 at, float bed)
        {
            if (_dry <= 0.02f) return Vector3.up;
            Vector3 f = transform.forward, r = transform.right;
            float along = Ground.Height(at + f * 0.8f, bed) - Ground.Height(at - f * 0.8f, bed), across = Ground.Height(at + r * 0.35f, bed) - Ground.Height(at - r * 0.35f, bed);
            Vector3 up = Vector3.Cross(new Vector3(f.x * 1.6f, along, f.z * 1.6f), new Vector3(r.x * 0.7f, across, r.z * 0.7f)).normalized;
            return Vector3.Slerp(Vector3.up, up * Mathf.Sign(up.y), _dry);
        }

        void Face(Vector3 to, float turn, float dt)
        {
            Vector3 way = to - transform.position;
            way.y = 0f;
            float before = _heading;
            if (way.sqrMagnitude >= 0.04f) _heading = Mathf.MoveTowardsAngle(_heading, Quaternion.LookRotation(way).eulerAngles.y, turn * dt);
            _bend = Mathf.Lerp(_bend, Mathf.Clamp(Mathf.DeltaAngle(before, _heading) / dt * 0.35f, -24f, 24f), 5f * dt);
        }

        Vector3 Somewhere(float far)
        {
            for (int k = 0; k < 6; k++)
            {
                Vector3 to = _home + new Vector3(Random.Range(-far, far), 0f, Random.Range(-far, far));
                if (Deep(to, out _) > DivesIn) return to;
            }

            return _home;
        }

        bool NearestWater(out Vector3 at)
        {
            for (int k = 0; k < 80; k++)          // ten rings of eight places, each two metres further out
            {
                at = transform.position + Quaternion.Euler(0f, k % 8 * 45f, 0f) * Vector3.forward * (2f + k / 8 * 2f);
                if (Deep(at, out _) > DivesIn) return true;
            }

            at = default;
            return false;
        }

        // Just above the water, and flat enough to lie on.
        bool Bank(out Vector3 at)
        {
            at = default;
            if (!WaterMap.Find(transform.position, out Water w)) return false;
            for (int k = 0; k < 24; k++)
            {
                at = transform.position + Quaternion.Euler(0f, k * 45f + 10f, 0f) * Vector3.forward * (3f + k * 0.8f);
                at.y = Ground.Height(new Vector3(at.x, w.Surface, at.z), w.Surface);
                float uneven = Mathf.Max(Mathf.Abs(Ground.Height(at + Vector3.right, at.y) - at.y), Mathf.Abs(Ground.Height(at + Vector3.forward, at.y) - at.y));
                float above = at.y - w.Surface;
                if (above > 0.05f && above < 0.6f && uneven < 0.35f) return true;
            }

            return false;
        }

        // Of the ways round it, the one that leads away from him with the least turning and has water all along.
        Vector3 OpenWater(Vector3 him)
        {
            Vector3 at = transform.position, goal = _home;
            float best = float.MinValue;
            for (int k = 0; k < 16; k++)
            {
                Vector3 way = Quaternion.Euler(0f, k * 22.5f, 0f) * transform.forward;
                float open = Open(at, way);
                if (open < 3f) continue;
                float past = Flat(at + way * 1.5f, him) < 0.9f ? 3f : 0f;          // not through him
                float score = Flat(at + way * open, him) - 0.045f * Vector3.Angle(transform.forward, way) - past;
                if (score <= best) continue;
                best = score;
                goal = at + way * open;
            }

            return goal;
        }

        // How far there is water to dive in that way, up to fifteen metres.
        static float Open(Vector3 at, Vector3 way)
        {
            float open = 0f;
            while (open < 15f && Deep(at + way * (open + 3f), out _) >= DivesIn) open += 3f;
            return open;
        }
    }
}
