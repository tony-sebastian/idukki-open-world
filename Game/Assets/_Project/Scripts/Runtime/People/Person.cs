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

        public Role Is => _role;
        public bool Walks => _walks;
        /// <summary>True while he has stopped to attend to the player.</summary>
        public bool Attending { get; private set; }

        public void Configure(Role role, int voice, bool walks, Vector3 beatEnd, float walkClipSpeed) { _role = role; _voice = voice; _walks = walks; _beatEnd = beatEnd; _walkClipSpeed = walkClipSpeed; }

        void Awake() { _animator = GetComponent<Animator>(); _renderers = GetComponentsInChildren<Renderer>(); _own = GetComponent<Collider>(); }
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
            if (shown != _shown) { _shown = shown; _animator.enabled = shown; foreach (Renderer r in _renderers) r.enabled = shown; }
            if (!shown) return;

            PlayerSession player = PlayerSession.Instance; Vector3 toPlayer = player ? player.transform.position - transform.position : Vector3.zero; toPlayer.y = 0f;
            Attending = player && player.Current == PlayerSession.Mode.OnFoot && toPlayer.sqrMagnitude < _noticesWithin * _noticesWithin;
            float speed = 0f;
            if (Attending) Face(toPlayer, dt);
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
