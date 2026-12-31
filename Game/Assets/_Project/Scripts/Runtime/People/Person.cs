using System.Collections.Generic;
using System.Linq;
using Idukki.Player;
using UnityEngine;

namespace Idukki.People
{
    /// <summary>
    /// Someone who lives here: an auto driver waiting by his vehicle, a shopkeeper at his door, a man walking along the road. He
    /// stands or walks his beat, turns to whoever comes up to him, and has something to say when spoken to. People far from the
    /// camera are neither drawn nor animated.
    /// </summary>
    [RequireComponent(typeof(Animator)), DisallowMultipleComponent]
    public sealed class Person : MonoBehaviour
    {
        public enum Role { Bystander, AutoDriver, Shopkeeper, Police }

        static readonly int Speed = Animator.StringToHash("Speed");
        static readonly List<Person> Everyone = new List<Person>();
        static readonly RaycastHit[] Hits = new RaycastHit[8];
        /// <summary>Everybody in the world who is switched on.</summary>
        public static IReadOnlyList<Person> All => Everyone;

        [SerializeField] Role _role;
        [SerializeField] bool _walks;
        [SerializeField] Vector3 _beatEnd;                    // the far end of a walker's beat, in the world; the near end is where he starts
        [SerializeField] float _pace = 1.3f, _walkClipSpeed = 1.47f;
        [SerializeField] float _noticesWithin = 4.5f;         // turns to the player inside this distance
        [SerializeField] float _drawnWithin = 110f;           // beyond this he is not drawn or animated
        [SerializeField] int _voice;                          // which of his role's lines he starts with

        Animator _animator; Renderer[] _renderers; Collider _own; Vector3 _beatStart; bool _outbound = true, _shown = true; float _rest, _moving, _line;

        /// <summary>Under age: no blade, vehicle or anything else in the game ever harms them. Set by the importer from the body, never from code that fights.</summary>
        [SerializeField] bool _child;
        public bool IsChild => _child;
        public void SetChild() => _child = true;
        public bool Dead { get; private set; }
        int _wounds; float _fear; Vector3 _awayFrom;

        /// <summary>He is cut. The first time he staggers and runs if he can; the second, or a stroke that beheads, kills. Returns whether he died. Nothing happens to a child.</summary>
        public bool Struck(Vector3 from, Vector3 way, bool beheads)
        {
            if (_child || Dead) return Dead; _wounds++; Vector3 chest = transform.position + Vector3.up * 1.25f; bool gore = Core.GameSettings.Gore; _awayFrom = from;
            foreach (Person other in Everyone.ToArray()) if (other != this && (other.transform.position - transform.position).sqrMagnitude < 30f * 30f) other.Frighten(from);
            if (_wounds < (_role == Role.Police ? 3 : 2) && !beheads) { _animator.enabled = true; if (gore) Combat.Gore.Spray(chest, way, 0.45f); _animator.CrossFadeInFixedTime("Struck", 0.06f, 0); if (Brave) _fighter = Fighter.Begin(this, true, _role == Role.Police); else _fear = 14f; _reeling = 0.35f; Audio.EffectSounds.Play(_woman ? "Hurt_Woman" : "Hurt_Man", chest, 1f, 5f); return false; }
            Dead = true; Attending = false; _animator.enabled = true; if (_own) _own.enabled = false; _animator.speed = 1f; _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; _animator.CrossFadeInFixedTime("Death", 0.1f, 0); var feet = GetComponent<FootPlacement>(); if (feet) feet.enabled = false; Everyone.Remove(this);
            if (beheads && gore) { Combat.Gore.Behead(_animator, way); Transform neck = _animator.GetBoneTransform(HumanBodyBones.Neck); Combat.Gore.Spray(neck ? neck.position : chest, Vector3.up * 2f + way, 1f, neck); } else { if (gore) Combat.Gore.Spray(chest, way, 0.9f); Audio.EffectSounds.Play(_woman ? "Hurt_Woman" : "Hurt_Man", chest, 1f, 5f); }
            _fallen = 1.35f; return true;
        }
        [SerializeField] bool _woman; public void SetWoman() => _woman = true;
        float _reeling, _fallen;

        float _hurt, _downFor, _rising, _dodgeFor, _lookOut; Vector3 _dodge, _thrown; Fighter _fighter;
        /// <summary>Lying on the ground, knocked down but alive.</summary>
        public bool Down => _downFor > 0f || _rising > 0f;
        public bool Fights => _fighter && _fighter.Active;
        /// <summary>Whether he hits back rather than runs: constables, and two in five of the younger men.</summary>
        public bool Brave => !_child && (_role == Role.Police || !_woman && !name.Contains("Old") && (_voice * 7 + 3) % 5 < 2);

        /// <summary>Hit with a fist or a stick. Enough of it knocks him down for a while; a brave man hits back, the others run. Returns whether he fell. Nothing happens to a child.</summary>
        public bool Beaten(Vector3 from, float force)
        {
            if (_child || Dead || Down || _seated) return false; _hurt += force; _awayFrom = from; Audio.EffectSounds.Play(_woman ? "Hurt_Woman" : "Hurt_Man", transform.position + Vector3.up * 1.5f, 0.8f, 4f); foreach (Person other in Everyone.ToArray()) if (other != this && (other.transform.position - transform.position).sqrMagnitude < 14f * 14f) other.Frighten(from);
            if (_hurt >= 100f) { Fall(Vector3.zero); return true; } _animator.enabled = true; _animator.CrossFadeInFixedTime("Reel", 0.05f, 0); _reeling = 0.32f; if (Brave) _fighter = Fighter.Begin(this, _role == Role.Police || _voice % 2 == 0, _role == Role.Police); else _fear = 12f; return false;
        }

        /// <summary>A vehicle has run into him. Slowly it only pushes him aside; faster he is knocked down, and at 45 km/h and more he is killed. A child is never touched: it is out of the way.</summary>
        public void RunInto(Vector3 velocity)
        {
            if (Dead || Down || _seated) return; velocity.y = 0f; float speed = velocity.magnitude; Vector3 side = Vector3.Cross(Vector3.up, velocity.normalized); if (_child || speed < 2.5f) { Dodge(side); return; }
            Audio.EffectSounds.Play(_woman ? "Hurt_Woman" : "Hurt_Man", transform.position + Vector3.up, 1f, 5f); foreach (Person other in Everyone.ToArray()) if (other != this && (other.transform.position - transform.position).sqrMagnitude < 25f * 25f) other.Frighten(transform.position);
            if (speed < 12.5f) { Fall(velocity * 0.45f); return; } _thrown = velocity * 0.6f; Dead = true; Attending = false; if (_own) _own.enabled = false; if (_feet) _feet.enabled = false; _animator.enabled = true; _animator.speed = 1f; _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; _animator.CrossFadeInFixedTime("Death", 0.05f, 0, 0.25f); Everyone.Remove(this); _fallen = 0.9f;
        }

        void Fall(Vector3 thrown) { _thrown = thrown; _hurt = 0f; _downFor = 11f + _voice % 5; if (_fighter) _fighter.End(); Attending = false; if (_own) _own.enabled = false; if (_feet) _feet.enabled = false; _animator.enabled = true; _animator.speed = 1f; _animator.CrossFadeInFixedTime("Death", 0.08f, 0, thrown == Vector3.zero ? 0f : 0.2f); }

        // Lies there, gets up again, and has had enough.
        void Lie(float dt)
        {
            if (!_animator.enabled) _animator.enabled = true; if (_downFor > 0f) { if ((_downFor -= dt) <= 0f) { _rising = 1.5f; _animator.CrossFadeInFixedTime("Rise", 0.35f, 0); } return; }
            if ((_rising -= dt) > 0f) return; _rising = 0f; if (_own) _own.enabled = true; if (_feet) _feet.enabled = true; _animator.CrossFadeInFixedTime("Locomotion", 0.25f, 0); _fear = _role == Role.Police ? 0f : 9f;
        }

        void Slide(float dt) { if (_thrown.sqrMagnitude < 0.05f) return; transform.position = OnTheGround(transform.position + _thrown * dt); _thrown = Vector3.MoveTowards(_thrown, Vector3.zero, 11f * dt); }

        void Dodge(Vector3 way) { way.y = 0f; _dodge = way.normalized; _dodgeFor = 0.65f; }

        // Looks out for vehicles: out of the way of one that will be here in a moment, to the side he is already on. Children see it sooner and are quicker, and nothing on wheels ever meets them.
        void LookOut(float dt)
        {
            if ((_lookOut -= dt) > 0f) return; _lookOut = 0.12f; bool close = false; foreach (Vehicles.VehicleController v in Vehicles.VehicleController.All)
            {
                if (!v) continue; Vector3 to = transform.position - v.transform.position; if (Mathf.Abs(to.y) > 3f) continue; to.y = 0f; float far = to.magnitude; if (far > 45f) continue; if (far < 4.5f) close = true; Vector3 going = v.Velocity; going.y = 0f; float speed = going.magnitude; if (speed < 1.2f) continue;
                going /= speed; float ahead = Vector3.Dot(to, going), when = ahead / speed; Vector3 off = to - going * ahead; if (ahead < -1f || when > (_child ? 2.6f : 1.3f) || off.magnitude > (_child ? 2.2f : 1.5f)) continue; Dodge(off.sqrMagnitude > 0.02f ? off : Vector3.Cross(Vector3.up, going)); break;
            }
            if (_child && _own) _own.enabled = !close;
        }

        /// <summary>He has seen something terrible and runs from it.</summary>
        public void Frighten(Vector3 from) { if (Dead || Down || Fights || _role == Role.Police) return; _awayFrom = from; _fear = Mathf.Max(_fear, 10f + _voice % 5); }

        void RunAway(float dt)
        {
            _fear -= dt; Vector3 way = transform.position - _awayFrom; way.y = 0f; if (way.sqrMagnitude < 0.01f) way = transform.forward; Go(way, 3.5f, dt); if (_fear <= 0f) { _beatStart = transform.position; _outbound = true; }
        }

        /// <summary>Goes a way at a speed, round what stands in it: the clearest of a few directions, nearest to the one wanted. Returns the speed.</summary>
        public float Go(Vector3 way, float speed, float dt)
        {
            way.y = 0f; way.Normalize(); foreach (float turn in new[] { 0f, 35f, -35f, 75f, -75f, 115f, -115f }) { Vector3 d = Quaternion.Euler(0f, turn, 0f) * way; if (Physics.SphereCast(transform.position + Vector3.up * 0.9f, 0.25f, d, out RaycastHit hit, 1.6f, ~0, QueryTriggerInteraction.Ignore) && hit.collider != _own && !(hit.collider is CharacterController)) continue; Face(d, dt * 2f); break; }
            Vector3 next = OnTheGround(transform.position + transform.forward * (speed * dt)); if (Mathf.Abs(next.y - transform.position.y) < 0.5f) transform.position = next; return speed;
        }

        /// <summary>Running from something.</summary>
        public bool Afraid => _fear > 0f;

        /// <summary>What somebody does when nothing else calls for him: talks to the one opposite, holds a telephone, drinks his tea, sits on a bench. The clip of that name plays; somebody walking up, a vehicle or a fright interrupts it.</summary>
        public enum Habit { None, Chat, Phone, FoldArms, Drink, Sit, SitTalk, Sweep }
        [SerializeField] Habit _habit; bool _atIt, _once; float _soon, _again;
        public Habit Does => _habit;
        bool OnABenchOrMeantTo => _habit is Habit.Sit or Habit.SitTalk;
        public bool OnABench => _habit is Habit.Sit or Habit.SitTalk && _atIt;
        public void SetHabit(Habit habit) { _habit = habit; _once = habit == Habit.Drink; }

        // Keeps at it, and drops it when it cannot be done now. Returns whether he is at it: then he neither turns nor walks.
        bool KeepAtIt(bool free, float dt)
        {
            if (_habit == Habit.None) return false; bool sits = _habit is Habit.Sit or Habit.SitTalk;
            if (!free) { if (_atIt) { _atIt = false; _animator.CrossFadeInFixedTime("Locomotion", 0.25f, 0); if (sits) { _habit = Habit.None; if (_feet) _feet.enabled = true; transform.position = OnTheGround(transform.position + transform.forward * 0.45f); _beatStart = transform.position; } } _soon = 1.2f + _voice % 3; return false; }
            if (!_atIt) { if ((_soon -= dt) > 0f) return false; _atIt = true; _again = 0f; if (sits && _feet) _feet.enabled = false; _animator.CrossFadeInFixedTime(_habit.ToString(), sits ? 0f : 0.35f, 0, _once ? 0f : (_voice * 0.37f) % 1.5f); }
            // One draught of tea, and then the glass is only held for a while.
            if (_once && (_again += dt) > 7f + _voice % 6) { _again = 0f; _animator.CrossFadeInFixedTime(_habit.ToString(), 0.3f, 0, 0f); } else if (_once && _again > 3.2f && _again - dt <= 3.2f) _animator.CrossFadeInFixedTime("Locomotion", 0.4f, 0);
            _animator.SetFloat(Speed, 0f); _animator.speed = 1f; _moving = 0f; return true;
        }

        // The clip was made on a low chair. On a bench his feet reach down to the floor: the knees open until they do.
        const float BenchHigher = 0.07f; Transform[] _legs;
        void LateUpdate()
        {
            if (!OnABench || !_animator.isHuman || _animator.cullingMode != AnimatorCullingMode.AlwaysAnimate && !(_renderers.Length > 0 && _renderers[0].isVisible)) return;
            _legs ??= new[] { HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot }.Select(b => _animator.GetBoneTransform(b)).ToArray();
            for (int i = 0; i < 6; i += 3)
            {
                Transform hip = _legs[i], knee = _legs[i + 1], foot = _legs[i + 2]; if (!hip || !knee || !foot) continue; Quaternion sole = foot.rotation; Vector3 to = foot.position + Vector3.down * (BenchHigher * transform.localScale.y); float a = Vector3.Distance(hip.position, knee.position), b = Vector3.Distance(knee.position, foot.position), d = Mathf.Clamp(Vector3.Distance(hip.position, to), 0.05f, a + b - 0.002f);
                Vector3 up = hip.position - knee.position, down = foot.position - knee.position, axis = Vector3.Cross(up, down); if (axis.sqrMagnitude < 1e-8f) continue; float want = Mathf.Acos(Mathf.Clamp((a * a + b * b - d * d) / (2f * a * b), -1f, 1f)) * Mathf.Rad2Deg;
                knee.rotation = Quaternion.AngleAxis(want - Vector3.Angle(up, down), axis.normalized) * knee.rotation; hip.rotation = Quaternion.FromToRotation(foot.position - hip.position, to - hip.position) * hip.rotation; foot.rotation = sole;
            }
        }

        Vector3? _errand; bool _seated, _leaving; float _gone;

        /// <summary>Walks to a place of his own accord, or, with null, goes back to what he was doing.</summary>
        public void GoTo(Vector3? place) { _errand = place; if (place == null) { _beatStart = transform.position; _outbound = true; } }

        /// <summary>Takes a seat in a vehicle and travels with it.</summary>
        public void Sit(Transform vehicle, Vector3 seat)
        {
            _errand = null; _seated = true; Attending = false; if (_own) _own.enabled = false; if (TryGetComponent(out FootPlacement feet)) feet.enabled = false; transform.SetParent(vehicle, false); transform.SetLocalPositionAndRotation(seat, Quaternion.identity);
            _animator.speed = 1f; _animator.enabled = true; _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; foreach (Renderer r in _renderers) r.enabled = true; _shown = true; _animator.SetFloat(Speed, 0f); _animator.SetBool("Driving", true); _animator.Play("Drive");
        }

        /// <summary>Gets down at a place and walks away towards another; once out of sight he is gone.</summary>
        public void GetDown(Vector3 at, Vector3 towards)
        {
            _seated = false; _leaving = true; _walks = false; transform.SetParent(null, true); Vector3 way = towards - at; way.y = 0f; transform.SetPositionAndRotation(OnTheGround(at), Quaternion.LookRotation(way.sqrMagnitude > 0.01f ? way : Vector3.forward)); if (_own) _own.enabled = true; if (TryGetComponent(out FootPlacement feet)) feet.enabled = true;
            _animator.SetBool("Driving", false); _animator.cullingMode = AnimatorCullingMode.CullCompletely; _animator.Play("Locomotion"); _errand = towards;
        }

        public Role Is => _role;
        /// <summary>He rides in a vehicle.</summary>
        public bool Seated => _seated;
        /// <summary>He stops on his way for so long, and then goes on.</summary>
        public void StandStill(float seconds) => _rest = Mathf.Max(_rest, seconds);
        /// <summary>Near enough to be drawn.</summary>
        public bool Shown => _shown;
        /// <summary>His hands are full (a drummer at the festival): he neither turns to who comes up nor puts up an umbrella.</summary>
        public bool Busy { get; set; }
        public bool Walks => _walks;
        /// <summary>True while he has stopped to attend to the player.</summary>
        public bool Attending { get; private set; }

        public void Configure(Role role, int voice, bool walks, Vector3 beatEnd, float walkClipSpeed) { _role = role; _voice = voice; _walks = walks; _beatEnd = beatEnd; _walkClipSpeed = walkClipSpeed; }

        /// <summary>How far off he is still drawn: someone inside a shop is not seen from the end of the street.</summary>
        public void SetSeenWithin(float metres) => _drawnWithin = metres;

        void Awake() { _animator = GetComponent<Animator>(); _renderers = GetComponentsInChildren<Renderer>(); _own = GetComponent<Collider>(); _feet = GetComponent<FootPlacement>(); _face = GetComponent<Face>(); }
        Face _face;
        /// <summary>His beat has been moved with the square of the world he lives in (the importer).</summary>
        public void MoveBeat(Vector3 by) => _beatEnd += by;
        void OnEnable() => Everyone.Add(this);
        void OnDisable() => Everyone.Remove(this);

        void Start() { if (_habit is Habit.Sit or Habit.SitTalk) { _soon = 0f; if (_own is CapsuleCollider c) { c.center = new Vector3(0f, 0.62f, 0.12f); c.height = 1.25f; } } else transform.position = OnTheGround(transform.position); _beatStart = transform.position; _line = _voice; }

        // The ground under a point: the highest thing below it that is not himself or a vehicle.
        Vector3 OnTheGround(Vector3 at)
        {
            int n = Physics.RaycastNonAlloc(at + Vector3.up * 1.6f, Vector3.down, Hits, 6f, ~0, QueryTriggerInteraction.Ignore); float best = float.MinValue;
            for (int i = 0; i < n; i++) { if (Hits[i].collider == _own || Hits[i].collider.attachedRigidbody) continue; best = Mathf.Max(best, Hits[i].point.y); }
            if (best > float.MinValue) at.y = best;
            return at;
        }

        /// <summary>A constable goes for the player with his stick, or is called off.</summary>
        public void Chase(bool on) { if (on) _fighter = Fighter.Begin(this, true, true); else if (_fighter) _fighter.End(); }

        /// <summary>What he says when spoken to: the words as said, and what they mean. Each time, the next thing he has to say.</summary>
        public (string said, string means) Speak() { var lines = Lines.For(_role); var line = lines[(int)_line % lines.Length]; _line++; return line; }

        void Update()
        {
            Camera eye = Camera.main; float dt = Time.deltaTime;
            bool shown = !eye || (eye.transform.position - transform.position).sqrMagnitude < _drawnWithin * _drawnWithin;
            if (Dead) { Slide(dt); if (_fallen > 0f && (_fallen -= dt) <= 0f) { Audio.EffectSounds.Play("Body_Fall", transform.position, 0.9f, 3f); if (Core.GameSettings.Gore) for (int i = 0; i < 3; i++) Combat.Gore.Stain(transform.position + Vector3.up + Random.insideUnitSphere * 0.4f, 0.9f); } return; }
            if (_seated) return; if (Down) { Slide(dt); Lie(dt); return; }
            if (_leaving && (_gone += dt) > 12f && eye && (eye.transform.position - transform.position).sqrMagnitude > 45f * 45f) { Destroy(gameObject); return; }
            // The further off, the less often he thinks and moves: every frame near by, every second frame from 35 m, every fourth from 65 m; his feet feel the ground to 30 m, his shadow is cast to 50 m.
            float away = eye ? Vector3.Distance(eye.transform.position, transform.position) : 0f; int every = away < 35f || _reeling > 0f || Fights ? 1 : away < 65f ? 2 : 4; bool own = shown && every == 1, near = away < 50f;
            if (shown != _shown) { _shown = shown; foreach (Renderer r in _renderers) r.enabled = shown; } if (_animator.enabled != own) _animator.enabled = own; if (!shown) return;
            if (near != _near) { _near = near; foreach (Renderer r in _renderers) r.shadowCastingMode = near ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off; } if (_feet) _feet.Planted = away < 30f;
            if (every > 1) { _owed += dt; if ((Time.frameCount + _voice) % every != 0) return; dt = _owed; _owed = 0f; Live(dt); _animator.Update(dt); return; }
            _owed = 0f; Live(dt);
        }

        /// <summary>How long he has waited for his turn: people far off do not think every frame.</summary>
        Umbrella _umbrella; float _owed; bool _near = true; FootPlacement _feet;

        void Live(float dt)
        {

            PlayerSession player = PlayerSession.Instance; Vector3 toPlayer = player ? player.transform.position - transform.position : Vector3.zero; toPlayer.y = 0f;
            Attending = !Busy && player && player.Current == PlayerSession.Mode.OnFoot && toPlayer.sqrMagnitude < _noticesWithin * _noticesWithin;
            // Out in the rain he puts his umbrella up; those under a roof, in a shop or at a bench do not, and one in five has forgotten it.
            bool rains = World.Weather.Instance && World.Weather.Instance.Raining > 0.12f && (_role == Role.Bystander || _role == Role.AutoDriver) && !_child && !Busy && !OnABench && _fear <= 0f && !Fights && _reeling <= 0f && _voice % 5 != 4; if (rains && !_umbrella) _umbrella = gameObject.AddComponent<Umbrella>(); if (_umbrella) _umbrella.Want(rains);
            if (_face) _face.Mood = _fear > 0f || Fights ? -1f : _face.Speaks ? 0.7f : Attending ? 0.35f : 0f;
            float speed = 0f;
            if (_reeling > 0f) { _reeling -= dt; if (_reeling <= 0f) _animator.CrossFadeInFixedTime("Locomotion", 0.15f, 0); _animator.speed = 1f; return; }
            LookOut(dt); if (_atIt && (_dodgeFor > 0f || Fights || _fear > 0f || _errand != null)) KeepAtIt(false, dt); if (_dodgeFor > 0f) { _dodgeFor -= dt; Attending = false; float quick = _child ? 5.5f : 3.8f; Vector3 aside = OnTheGround(transform.position + _dodge * (quick * dt)); if (Mathf.Abs(aside.y - transform.position.y) < 0.6f) transform.position = aside; Face(_dodge, dt * 3f); speed = quick; }
            else if (Fights) { Attending = false; speed = _fighter.Step(dt); }
            else if (_fear > 0f) { Attending = false; RunAway(dt); speed = 3.5f; }
            else if (_errand is { } errand)
            {
                Attending = false; Vector3 to = errand - transform.position; to.y = 0f; if (to.magnitude > 0.35f) { Face(to, dt); speed = 1.5f * Mathf.Clamp01(Vector3.Dot(transform.forward, to.normalized)); transform.position = OnTheGround(transform.position + transform.forward * (speed * dt)); }
                else if (_leaving) _errand = null;
            }
            else if (KeepAtIt(OnABenchOrMeantTo || !Attending, dt)) return;
            else if (Attending) Face(toPlayer, dt);
            else if (_walks)
            {
                _rest -= dt; Vector3 target = _outbound ? _beatEnd : _beatStart, to = target - transform.position; to.y = 0f;
                if (to.magnitude < 0.3f) { _outbound = !_outbound; _rest = 2.5f + (_voice % 4); }          // a pause at each end of the beat
                else if (_rest <= 0f)
                {
                    Face(to, dt); speed = _pace * Mathf.Clamp01(Vector3.Dot(transform.forward, to.normalized));
                    transform.position = OnTheGround(transform.position + transform.forward * (speed * dt));
                }
            }
            _moving = Mathf.Lerp(_moving, speed, 1f - Mathf.Exp(-8f * dt)); _animator.SetFloat(Speed, _moving);
            _animator.speed = _moving > 0.2f && _moving < _walkClipSpeed * 0.75f ? Mathf.Max(0.6f, _moving / (_walkClipSpeed * 0.75f)) : 1f;
        }

        public void Face(Vector3 direction, float dt)
        {
            if (direction.sqrMagnitude < 1e-4f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction, Vector3.up), 220f * dt);
        }
    }

    /// <summary>
    /// What people say. Malayalam as it is spoken, written in Latin letters until the game can draw Malayalam script properly, with
    /// the meaning in English. Written by a non-speaker from common phrases: the owner should correct them.
    /// </summary>
    public static class Lines
    {
        static readonly (string, string)[] AutoDriver =
        {
            ("Evidekka, chetta?", "Where to, brother?"), ("Auto veno?", "Need an auto?"), ("Keri irikku, vegam pokam.", "Get in, we will go quickly."), ("Meter itte pokoo.", "I go only by the meter."),
        };
        static readonly (string, string)[] Shopkeeper =
        {
            ("Entha vende?", "What would you like?"), ("Chaya kudikkunno?", "Will you have some tea?"), ("Nalla choodu parippuvada undu.", "There are good hot parippuvada."), ("Pinne kanam.", "See you later."),
        };
        static readonly (string, string)[] Police =
        {
            ("Evide pokunnu?", "Where are you going?"), ("License undo?", "Do you have a licence?"), ("Pathukke poyal mathi.", "Go slowly, that is enough."),
        };
        static readonly (string, string)[] Bystander =
        {
            ("Namaskaram.", "Hello."), ("Sukhamano?", "How are you?"), ("Mazha varunnundu.", "Rain is coming."), ("Sookshichu ponam, valavu kooduthala.", "Go carefully, there are many bends."),
        };

        public static (string said, string means)[] For(Person.Role role) => role == Person.Role.AutoDriver ? AutoDriver : role == Person.Role.Shopkeeper ? Shopkeeper : role == Person.Role.Police ? Police : Bystander;
    }
}
