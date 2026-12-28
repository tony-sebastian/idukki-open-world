using System.Collections.Generic;
using Idukki.Player;
using UnityEngine;

namespace Idukki.People
{
    /// <summary>
    /// Someone who lives here: an auto driver waiting by his vehicle, a shopkeeper at his door, a man walking along the road. He
    /// stands or walks his beat, turns to whoever comes up to him, and has something to say when spoken to. People far from the
    /// camera are neither drawn nor animated.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class Person : MonoBehaviour
    {
        public enum Role { Bystander, AutoDriver, Shopkeeper }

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
            if (_wounds < 2 && !beheads) { if (gore) Combat.Gore.Spray(chest, way, 0.45f); _animator.CrossFadeInFixedTime("Struck", 0.06f, 0); _fear = 14f; _reeling = 0.35f; Audio.EffectSounds.Play(_woman ? "Hurt_Woman" : "Hurt_Man", chest, 1f, 5f); return false; }
            Dead = true; Attending = false; _animator.enabled = true; if (_own) _own.enabled = false; _animator.speed = 1f; _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; _animator.CrossFadeInFixedTime("Death", 0.1f, 0); var feet = GetComponent<FootPlacement>(); if (feet) feet.enabled = false; Everyone.Remove(this);
            if (beheads && gore) { Combat.Gore.Behead(_animator, way); Transform neck = _animator.GetBoneTransform(HumanBodyBones.Neck); Combat.Gore.Spray(neck ? neck.position : chest, Vector3.up * 2f + way, 1f, neck); } else { if (gore) Combat.Gore.Spray(chest, way, 0.9f); Audio.EffectSounds.Play(_woman ? "Hurt_Woman" : "Hurt_Man", chest, 1f, 5f); }
            _fallen = 1.35f; return true;
        }
        [SerializeField] bool _woman; public void SetWoman() => _woman = true;
        float _reeling, _fallen;

        /// <summary>He has seen something terrible and runs from it.</summary>
        public void Frighten(Vector3 from) { if (Dead) return; _awayFrom = from; _fear = Mathf.Max(_fear, 10f + _voice % 5); }

        void RunAway(float dt)
        {
            _fear -= dt; Vector3 way = transform.position - _awayFrom; way.y = 0f; if (way.sqrMagnitude < 0.01f) way = transform.forward; way.Normalize();
            // Round what stands in the way: the clearest of a few directions, nearest to straight away.
            foreach (float turn in new[] { 0f, 35f, -35f, 75f, -75f, 115f, -115f }) { Vector3 d = Quaternion.Euler(0f, turn, 0f) * way; if (Physics.SphereCast(transform.position + Vector3.up * 0.9f, 0.25f, d, out RaycastHit hit, 1.6f, ~0, QueryTriggerInteraction.Ignore) && hit.collider != _own) continue; Face(d, dt * 2f); break; }
            Vector3 next = OnTheGround(transform.position + transform.forward * (3.5f * dt)); if (Mathf.Abs(next.y - transform.position.y) < 0.5f) transform.position = next; if (_fear <= 0f) { _beatStart = transform.position; _outbound = true; }
        }

        /// <summary>Running from something.</summary>
        public bool Afraid => _fear > 0f;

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
        public bool Walks => _walks;
        /// <summary>True while he has stopped to attend to the player.</summary>
        public bool Attending { get; private set; }

        public void Configure(Role role, int voice, bool walks, Vector3 beatEnd, float walkClipSpeed) { _role = role; _voice = voice; _walks = walks; _beatEnd = beatEnd; _walkClipSpeed = walkClipSpeed; }

        /// <summary>How far off he is still drawn: someone inside a shop is not seen from the end of the street.</summary>
        public void SetSeenWithin(float metres) => _drawnWithin = metres;

        void Awake() { _animator = GetComponent<Animator>(); _renderers = GetComponentsInChildren<Renderer>(); _own = GetComponent<Collider>(); _feet = GetComponent<FootPlacement>(); }
        /// <summary>His beat has been moved with the square of the world he lives in (the importer).</summary>
        public void MoveBeat(Vector3 by) => _beatEnd += by;
        void OnEnable() => Everyone.Add(this);
        void OnDisable() => Everyone.Remove(this);

        void Start() { transform.position = OnTheGround(transform.position); _beatStart = transform.position; _line = _voice; }

        // The ground under a point: the highest thing below it that is not himself or a vehicle.
        Vector3 OnTheGround(Vector3 at)
        {
            int n = Physics.RaycastNonAlloc(at + Vector3.up * 1.6f, Vector3.down, Hits, 6f, ~0, QueryTriggerInteraction.Ignore); float best = float.MinValue;
            for (int i = 0; i < n; i++) { if (Hits[i].collider == _own || Hits[i].collider.attachedRigidbody) continue; best = Mathf.Max(best, Hits[i].point.y); }
            if (best > float.MinValue) at.y = best;
            return at;
        }

        /// <summary>What he says when spoken to: the words as said, and what they mean. Each time, the next thing he has to say.</summary>
        public (string said, string means) Speak() { var lines = Lines.For(_role); var line = lines[(int)_line % lines.Length]; _line++; return line; }

        void Update()
        {
            Camera eye = Camera.main; float dt = Time.deltaTime;
            bool shown = !eye || (eye.transform.position - transform.position).sqrMagnitude < _drawnWithin * _drawnWithin;
            if (Dead) { if (_fallen > 0f && (_fallen -= dt) <= 0f) { Audio.EffectSounds.Play("Body_Fall", transform.position, 0.9f, 3f); if (Core.GameSettings.Gore) for (int i = 0; i < 3; i++) Combat.Gore.Stain(transform.position + Vector3.up + Random.insideUnitSphere * 0.4f, 0.9f); } return; }
            if (_seated) return;
            if (_leaving && (_gone += dt) > 12f && eye && (eye.transform.position - transform.position).sqrMagnitude > 45f * 45f) { Destroy(gameObject); return; }
            // The further off, the less often he thinks and moves: every frame near by, every second frame from 35 m, every fourth from 65 m; his feet feel the ground to 30 m, his shadow is cast to 50 m.
            float away = eye ? Vector3.Distance(eye.transform.position, transform.position) : 0f; int every = away < 35f || _reeling > 0f ? 1 : away < 65f ? 2 : 4; bool own = shown && every == 1, near = away < 50f;
            if (shown != _shown) { _shown = shown; foreach (Renderer r in _renderers) r.enabled = shown; } if (_animator.enabled != own) _animator.enabled = own; if (!shown) return;
            if (near != _near) { _near = near; foreach (Renderer r in _renderers) r.shadowCastingMode = near ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off; } if (_feet) _feet.Planted = away < 30f;
            if (every > 1) { _owed += dt; if ((Time.frameCount + _voice) % every != 0) return; dt = _owed; _owed = 0f; Live(dt); _animator.Update(dt); return; }
            _owed = 0f; Live(dt);
        }

        /// <summary>How long he has waited for his turn: people far off do not think every frame.</summary>
        float _owed; bool _near = true; FootPlacement _feet;

        void Live(float dt)
        {

            PlayerSession player = PlayerSession.Instance; Vector3 toPlayer = player ? player.transform.position - transform.position : Vector3.zero; toPlayer.y = 0f;
            Attending = player && player.Current == PlayerSession.Mode.OnFoot && toPlayer.sqrMagnitude < _noticesWithin * _noticesWithin;
            float speed = 0f;
            if (_reeling > 0f) { _reeling -= dt; if (_reeling <= 0f) _animator.CrossFadeInFixedTime("Locomotion", 0.15f, 0); _animator.speed = 1f; return; }
            if (_fear > 0f) { Attending = false; RunAway(dt); speed = 3.5f; }
            else if (_errand is { } errand)
            {
                Attending = false; Vector3 to = errand - transform.position; to.y = 0f; if (to.magnitude > 0.35f) { Face(to, dt); speed = 1.5f * Mathf.Clamp01(Vector3.Dot(transform.forward, to.normalized)); transform.position = OnTheGround(transform.position + transform.forward * (speed * dt)); }
                else if (_leaving) _errand = null;
            }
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

        void Face(Vector3 direction, float dt)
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
            ("Enthu veno?", "What would you like?"), ("Chaya kudikkunno?", "Will you have some tea?"), ("Nalla choodu parippuvada undu.", "There are good hot parippuvada."), ("Pinne kanam.", "See you later."),
        };
        static readonly (string, string)[] Bystander =
        {
            ("Namaskaram.", "Hello."), ("Sukhamano?", "How are you?"), ("Mazha varunnundu.", "Rain is coming."), ("Sookshichu ponam, valavu kooduthala.", "Go carefully, there are many bends."),
        };

        public static (string said, string means)[] For(Person.Role role) => role == Person.Role.AutoDriver ? AutoDriver : role == Person.Role.Shopkeeper ? Shopkeeper : Bystander;
    }
}
