using System.Collections.Generic;
using Idukki.Audio;
using Idukki.Player;
using Idukki.World;
using UnityEngine;

namespace Idukki.Animals
{
    /// <summary>
    /// A mugger. By day it lies on a bank or drifts with only its eyes and back out of the water; a man in the water brings it down and after him, slowly and deep, then in
    /// one rush; it bites, lets go and circles off before it comes again. On land it only defends itself. It leaves children and everybody else alone: it goes for the player only.
    /// Its body is moved bone by bone here, so that the swing of the tail always fits its speed.
    /// </summary>
    public sealed class Crocodile : MonoBehaviour
    {
        public enum Mood { Basking, Drifting, Cruising, Stalking, Rushing, Leaving, Walking }

        const float Sees = 30f, RushFrom = 4.5f, Reach = 1.35f, Bite = 34f, LandBite = 22f, EyesOut = 0.245f, Snout = 1.62f, Least = 0.55f;          // metres; damage of a hundred
        static readonly string[] Spine = { "Hips", "Spine1", "Spine2", "Chest", "Neck", "Head" }; static readonly string[] Legs = { "FrontLeft", "HindRight", "FrontRight", "HindLeft" };

        public static readonly List<Crocodile> All = new List<Crocodile>();
        public Mood Now { get; private set; } = Mood.Drifting; public float Speed { get; private set; } public int Bites { get; private set; }

        Vector3 _home, _goal; float _until, _heading, _stroke, _jaw, _jawTo, _depth, _bend, _dry, _sinceBite = 99f; Transform[] _spine, _tail; Transform _jawBone; Transform[] _upper, _lower; Quaternion[] _rest; Transform[] _bones; PlayerWalker _man; PlayerHealth _health; PlayerSession _session; bool _splashed;

        void Awake()
        {
            var found = new Dictionary<string, Transform>(); foreach (Transform t in GetComponentsInChildren<Transform>()) found[t.name] = t; Transform B(string n) => found.TryGetValue(n, out Transform t) ? t : null;
            _spine = System.Array.ConvertAll(Spine, B); _tail = new Transform[8]; for (int i = 0; i < 8; i++) _tail[i] = B("Tail" + (i + 1)); _jawBone = B("Jaw"); _upper = System.Array.ConvertAll(Legs, l => B(l + "Upper")); _lower = System.Array.ConvertAll(Legs, l => B(l + "Lower"));
            var all = new List<Transform>(_spine); all.AddRange(_tail); all.Add(_jawBone); all.AddRange(_upper); all.AddRange(_lower); _bones = all.ToArray(); _rest = System.Array.ConvertAll(_bones, b => b.localRotation);
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public void Settle(Vector3 home, float heading, Mood mood) { _home = _goal = home; _heading = heading; Now = mood; _until = Random.Range(10f, 40f); transform.SetPositionAndRotation(home, Quaternion.Euler(0f, heading, 0f)); if (WaterMap.Find(home, out Water w) && mood != Mood.Basking) _depth = EyesOut; }

        bool Man(out Vector3 at, out float wet)
        {
            if (!_session) { _session = FindFirstObjectByType<PlayerSession>(); if (_session) { _man = _session.GetComponent<PlayerWalker>(); _health = _session.GetComponent<PlayerHealth>(); } }
            at = default; wet = 0f; if (!_session || _session.Current != PlayerSession.Mode.OnFoot || !_health || _health.IsDown) return false; at = _man.transform.position; wet = _man.WaterDepth; return true;
        }

        static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f); if (dt <= 0f) return; _until -= dt; _sinceBite += dt; Vector3 at = transform.position; bool man = Man(out Vector3 him, out float wet); float away = man ? Flat(at, him) : 999f; bool swimming = WaterMap.Find(at, out Water water) && water.Surface - Ground.Height(at, at.y) > Least; float want = 0f, turn = 40f, depthTo = EyesOut; _jawTo = 0f;
            bool prey = man && wet > 0.7f && WaterMap.Find(him, out Water his) && swimming && Mathf.Abs(his.Surface - water.Surface) < 0.5f;

            switch (Now)
            {
                case Mood.Basking:
                    _jawTo = Mathf.PerlinNoise(Time.time * 0.05f, _home.x) > 0.55f ? 24f : 0f;                                        // it cools itself with its mouth open
                    if (away < 5.5f) { _jawTo = 30f; Face(him, 70f, dt); if (away < 2.3f && _sinceBite > 1.6f) Snap(LandBite, him); if (away < 5f && _sinceBite < 1.2f) ToTheWater(); }
                    if (Loud(at) || _until < 0f) ToTheWater(); break;
                case Mood.Drifting: want = 0.12f; turn = 12f; if (_until < 0f) { Now = Mood.Cruising; _until = Random.Range(8f, 20f); Wander(12f); } break;
                case Mood.Cruising: want = 0.7f; if (Flat(at, _goal) < 1.5f) Wander(16f); if (_until < 0f) { Now = Random.value < 0.3f && Bank(out _goal) ? Mood.Walking : Mood.Drifting; _until = Random.Range(20f, 60f); } break;
                case Mood.Stalking:
                    _goal = him; want = 1.5f; turn = 65f; depthTo = Mathf.Lerp(0.5f, 1.5f, Mathf.InverseLerp(5f, 12f, away)); if (!prey || away > Sees * 1.4f) { Now = Mood.Cruising; _until = 12f; break; }
                    if (away < RushFrom) { Now = Mood.Rushing; _until = 2.4f; _splashed = false; } break;
                case Mood.Rushing:
                    _goal = him; want = 5.2f; turn = 150f; depthTo = 0.32f; _jawTo = away < 3.2f ? 38f : 0f; if (!_splashed && away < 3f) { _splashed = true; WaterEffects.Splash(new Vector3(at.x, water.Surface, at.z) + transform.forward * 1.4f, 0.5f); EffectSounds.Play("Splash_Big", at, 0.8f, 10f); }
                    if (man && Flat(at + transform.forward * (Snout - 0.35f), him) < Reach && _sinceBite > 2f) { Snap(Bite, him); Leave(him); } else if (_until < 0f || !prey) Leave(him); break;
                case Mood.Leaving: want = 2.4f; turn = 90f; depthTo = 1.6f; if (_until < 0f) { Now = Mood.Cruising; _until = 6f; } break;
                case Mood.Walking: want = 0.55f; turn = 45f; if (!swimming && (Flat(at, _goal) < 0.6f || _until < 0f)) { Now = Mood.Basking; _until = Random.Range(60f, 240f); } else if (_until < -30f) Now = Mood.Cruising; break;
            }
            if (prey && away < Sees && _sinceBite > 7f && Now is Mood.Drifting or Mood.Cruising) Now = Mood.Stalking;

            // It moves.
            if (Now != Mood.Basking) Face(_goal, turn, dt); Speed = Mathf.MoveTowards(Speed, want, (want > 4f ? 9f : Now == Mood.Leaving ? 4.5f : 1.4f) * dt); Vector3 step = at + transform.forward * (Speed * dt); step.y = 0f; float bed = Ground.Height(step + Vector3.up * at.y, at.y); bool wetAhead = WaterMap.Find(step, out Water ahead) && ahead.Surface - bed > (Now == Mood.Walking ? 0.12f : Least);
            if (!wetAhead && Now != Mood.Walking && Now != Mood.Basking) { Speed = 0f; if (Flat(_goal, _home) > 0.5f) _goal = _home; if (swimming) step = at; Face(_home, 60f, dt); if (!swimming) step = Vector3.MoveTowards(at, _home, 0.6f * dt); bed = Ground.Height(step, at.y); wetAhead = WaterMap.Find(step, out ahead) && ahead.Surface - bed > 0.12f; }
            float y; if (wetAhead) { _depth = Mathf.MoveTowards(_depth, depthTo, (Now == Mood.Rushing ? 1.6f : 0.45f) * dt); y = Mathf.Max(bed, ahead.Surface - _depth); step += ahead.Flow * (0.4f * dt); } else { y = bed; _depth = EyesOut; }
            step.y = Mathf.MoveTowards(at.y, y, 2f * dt); if (Mathf.Abs(step.y - y) > 3f) step.y = y; bool dry = !wetAhead || y <= bed + 0.03f; _dry = Mathf.MoveTowards(_dry, dry ? 1f : 0f, dt * 1.2f);
            Vector3 up = Vector3.up; if (_dry > 0.02f) { Vector3 f = transform.forward, r = transform.right; float a = Ground.Height(step + f * 0.8f, bed), b = Ground.Height(step - f * 0.8f, bed), c = Ground.Height(step + r * 0.35f, bed), d = Ground.Height(step - r * 0.35f, bed); up = Vector3.Slerp(up, Vector3.Cross(new Vector3(f.x * 1.6f, a - b, f.z * 1.6f), new Vector3(r.x * 0.7f, c - d, r.z * 0.7f)).normalized, _dry); if (up.y < 0f) up = -up; }
            transform.SetPositionAndRotation(step, Quaternion.Slerp(transform.rotation, Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0f, _heading, 0f), 1f - Mathf.Exp(-6f * dt)));
            if (wetAhead && _depth < 0.5f && Speed > 0.5f) WaterEffects.Wake(new Vector3(step.x, ahead.Surface, step.z), transform.forward * Speed, transform.right * 0.25f, dt);
        }

        void Wander(float far) { for (int k = 0; k < 6; k++) { Vector3 to = _home + new Vector3(Random.Range(-far, far), 0f, Random.Range(-far, far)); if (WaterMap.Find(to, out Water w) && w.Surface - Ground.Height(to + Vector3.up * w.Surface, w.Surface) > 0.9f) { _goal = to; return; } } _goal = _home; }
        void ToTheWater() { Now = Mood.Leaving; _until = 6f; _goal = _home; for (float r = 2f; r < 22f; r += 2f) for (int k = 0; k < 8; k++) { Vector3 p = transform.position + Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward * r; if (WaterMap.Find(p, out Water w) && w.Surface - Ground.Height(new Vector3(p.x, w.Surface, p.z), w.Surface) > 0.9f) { _home = _goal = p; Now = Mood.Walking; _until = 8f; return; } } }
        bool Bank(out Vector3 at) { for (int k = 0; k < 24; k++) { at = transform.position + Quaternion.Euler(0f, k * 45f + 10f, 0f) * Vector3.forward * (3f + k * 0.8f); if (!WaterMap.Find(transform.position, out Water w)) return false; float g = Ground.Height(at + Vector3.up * w.Surface, w.Surface); if (g > w.Surface + 0.05f && g < w.Surface + 0.6f && Mathf.Abs(Ground.Height(at + Vector3.right, g) - g) < 0.35f && Mathf.Abs(Ground.Height(at + Vector3.forward, g) - g) < 0.35f) { at.y = g; return true; } } at = default; return false; }
        // Off into open water: of the ways round it, the one that leads away from him with the least turning and has water all along.
        void Leave(Vector3 from)
        {
            Now = Mood.Leaving; _until = 5f; Vector3 at = transform.position; float best = float.MinValue; _goal = _home;
            for (int k = 0; k < 16; k++)
            {
                Vector3 way = Quaternion.Euler(0f, k * 22.5f, 0f) * transform.forward; float open = 0f; for (float far = 3f; far <= 15f; far += 3f) { Vector3 p = at + way * far; if (!WaterMap.Find(p, out Water w) || w.Surface - Ground.Height(new Vector3(p.x, w.Surface, p.z), w.Surface) < 0.9f) break; open = far; }
                if (open < 3f) continue; Vector3 there = at + way * open; float score = Flat(there, from) - 0.045f * Vector3.Angle(transform.forward, way) - (Flat(at + way * 1.5f, from) < 0.9f ? 3f : 0f); if (score > best) { best = score; _goal = there; }
            }
        }
        bool Loud(Vector3 at) { foreach (Vehicles.VehicleController v in Vehicles.VehicleController.All) if (v && v.Occupied && Flat(v.transform.position, at) < 13f) return true; return false; }
        void Face(Vector3 to, float turn, float dt) { Vector3 way = to - transform.position; way.y = 0f; if (way.sqrMagnitude < 0.04f) { _bend = Mathf.MoveTowards(_bend, 0f, 60f * dt); return; } float target = Quaternion.LookRotation(way).eulerAngles.y, before = _heading; _heading = Mathf.MoveTowardsAngle(_heading, target, turn * dt); _bend = Mathf.Lerp(_bend, Mathf.Clamp(Mathf.DeltaAngle(before, _heading) / dt * 0.35f, -24f, 24f), 5f * dt); }
        void Snap(float hurt, Vector3 him) { _sinceBite = 0f; Bites++; _jaw = 4f; _health.Damage(hurt); EffectSounds.Play("Splash_Small", him, 0.7f, 8f); if (WaterMap.Find(him, out Water w)) WaterEffects.Splash(new Vector3(him.x, w.Surface, him.z), 0.55f); }

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f); for (int i = 0; i < _bones.Length; i++) _bones[i].localRotation = _rest[i]; Vector3 up = transform.up, side = transform.right; float swim = 1f - _dry, go = Mathf.Clamp01(Speed / 1.6f); _stroke += dt * (1.2f + (_dry > 0.5f ? Speed * 7f : 2.6f * Mathf.Sqrt(Speed)) );
            // The wave runs from the chest to the tip of the tail, growing as it goes; on land the body only sways.
            void Yaw(Transform b, float a) { if (b) b.rotation = Quaternion.AngleAxis(a, up) * b.rotation; } float amp = Mathf.Lerp(1.2f, 11f, go) * Mathf.Lerp(1f, 0.35f, _dry);
            for (int i = 0; i < _tail.Length; i++) Yaw(_tail[i], Mathf.Sin(_stroke * 2.1f - 0.75f * (i + 1)) * amp * (0.5f + 0.09f * i) - _bend * 0.45f); for (int i = 1; i < _spine.Length; i++) Yaw(_spine[i], Mathf.Sin(_stroke * 2.1f + 0.6f * i) * amp * 0.18f + _bend * 0.35f);
            _jaw = Mathf.MoveTowards(_jaw, _sinceBite < 0.5f ? 3f : _jawTo, (_jawTo > _jaw ? 160f : 420f) * dt); if (_jawBone) _jawBone.rotation = Quaternion.AngleAxis(_jaw, side) * _jawBone.rotation; if (_spine[5] && _jaw > 12f) _spine[5].rotation = Quaternion.AngleAxis(-_jaw * 0.35f, side) * _spine[5].rotation;
            // Swimming it folds its legs back along its body; walking, they go in opposite pairs.
            for (int i = 0; i < 4; i++)
            {
                if (!_upper[i]) continue; float left = Legs[i].EndsWith("Left") ? 1f : -1f, phase = Mathf.Sin(_stroke + (i % 2 == 0 ? 0f : Mathf.PI) + (i > 1 ? Mathf.PI : 0f)), lift = Mathf.Max(0f, Mathf.Cos(_stroke + (i % 2 == 0 ? 0f : Mathf.PI) + (i > 1 ? Mathf.PI : 0f)));
                Yaw(_upper[i], left * (-62f * swim * Mathf.Lerp(0.45f, 1f, go) + _dry * go * 26f * phase)); _upper[i].rotation = Quaternion.AngleAxis(left * -14f * lift * _dry * go, transform.forward) * _upper[i].rotation; Yaw(_lower[i], left * -38f * swim);
            }
        }
    }
}
