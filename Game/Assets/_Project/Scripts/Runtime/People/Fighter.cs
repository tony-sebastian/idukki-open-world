using System.Collections.Generic;
using Idukki.Player;
using UnityEngine;

namespace Idukki.People
{
    /// <summary>
    /// Somebody who does not put up with it: he goes for the player with his fists or a stick, two at a time while the others wait round them, and gives up when the player is down, far away
    /// or has kept off long enough. A constable does not give up by himself; the law calls him off (<see cref="World.Law"/>). Never on a child, and never against one.
    /// </summary>
    [RequireComponent(typeof(Person))]
    public sealed class Fighter : MonoBehaviour
    {
        const float Reach = 1.35f, Waits = 2.6f, GivesUpFar = 26f, GivesUpAfter = 35f; const int AtOnce = 2;
        static readonly List<Fighter> All = new List<Fighter>();

        public bool Active { get; private set; }
        public bool Police { get; private set; }
        public bool HasStick { get; private set; }
        /// <summary>Blows that met the player. For tests.</summary>
        public int Landed { get; private set; }

        Person _me; Animator _animator; HandGrip _hand; Transform _stick; float _wait, _blow, _hitAt, _long; int _count; static Material _wood;

        void Awake() { _me = GetComponent<Person>(); _animator = GetComponent<Animator>(); _hand = new HandGrip(_animator, true); }
        void OnEnable() => All.Add(this);
        void OnDisable() { All.Remove(this); Active = false; }

        public static Fighter Begin(Person person, bool stick, bool police = false)
        {
            if (person.IsChild || person.Dead) return null; var f = person.GetComponent<Fighter>(); if (!f) f = person.gameObject.AddComponent<Fighter>(); if (f.Active) return f;
            f.Active = true; f.Police = police; f._wait = Random.Range(0.3f, 0.9f); f._long = 0f; f.Take(stick); return f;
        }

        public void End() { if (!Active) return; Active = false; _blow = 0f; if (!Police) Take(false); if (!_me.Dead && !_me.Down) _animator.CrossFadeInFixedTime("Locomotion", 0.2f, 0); }

        void Take(bool stick)
        {
            HasStick = stick; if (_stick) _stick.gameObject.SetActive(stick); if (!stick || _stick) return; var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder); go.name = "Stick"; Destroy(go.GetComponent<Collider>()); go.transform.SetParent(transform, false); go.transform.localScale = new Vector3(0.028f, 0.52f, 0.028f);
            if (!_wood) { _wood = new Material(go.GetComponent<MeshRenderer>().sharedMaterial); _wood.SetColor("_BaseColor", new Color(0.36f, 0.22f, 0.10f)); _wood.SetFloat("_Smoothness", 0.35f); } go.GetComponent<MeshRenderer>().sharedMaterial = _wood; _stick = go.transform;
        }

        int Nearer(float mine) { int n = 0; Vector3 him = PlayerSession.Instance.transform.position; foreach (Fighter f in All) if (f != this && f.Active && (f.transform.position - him).sqrMagnitude < mine * mine) n++; return n; }

        /// <summary>One step of the fight; returns how fast he goes, for his legs.</summary>
        public float Step(float dt)
        {
            PlayerSession player = PlayerSession.Instance; if (!player) { End(); return 0f; } Vector3 to = player.transform.position - transform.position; float up = to.y; to.y = 0f; float far = to.magnitude; bool down = player.GetComponent<PlayerHealth>().IsDown, riding = player.Current == PlayerSession.Mode.Driving; _long += dt;
            if (!Police && (far > GivesUpFar || _long > GivesUpAfter || down || riding && far > 6f)) { End(); return 0f; }
            if (_blow > 0f)
            {
                _blow -= dt; _me.Face(to, dt); if (_hitAt > 0f && (_hitAt -= dt) <= 0f)
                {
                    bool meets = !riding && !down && far < Reach + (HasStick ? 0.65f : 0.35f) && Mathf.Abs(up) < 1.2f && Vector3.Angle(transform.forward, to) < 55f; if (meets) { Landed++; player.GetComponent<PlayerHealth>().Damage(HasStick ? 9f : 7f); }
                    Audio.EffectSounds.Play(meets ? "Knock" : "Whoosh", _hand.Fist, meets ? 0.9f : 0.5f, 2.5f, 0.12f);
                }
                if (_blow <= 0f) _animator.CrossFadeInFixedTime("Locomotion", 0.18f, 0); return 0f;
            }
            bool turn = Nearer(far) < AtOnce; float close = riding ? 2.4f : turn ? Reach : Waits; if (far > close) return _me.Go(to, far > close + 1.5f ? (Police ? 5.6f : 4.8f) : 2.2f, dt);
            _me.Face(to, dt); _wait -= dt; if (!turn || down || riding || _wait > 0f || Vector3.Angle(transform.forward, to) > 25f) return 0f;
            string clip = HasStick ? (_count++ % 2 == 0 ? "SlashA" : "SlashB") : _count++ % 3 == 2 ? "Punch" : "Jab"; _animator.CrossFadeInFixedTime(clip, 0.08f, 0); _blow = HasStick ? 0.62f : 0.80f; _hitAt = HasStick ? 0.22f : clip == "Punch" ? 0.42f : 0.30f; _wait = Random.Range(0.8f, 1.7f); return 0f;
        }

        void LateUpdate()
        {
            if (!HasStick || !_stick || !_animator.enabled) return; _hand.Close(1f); Vector3 way = _hand.ThumbSide; _stick.SetPositionAndRotation(_hand.Fist + way * 0.34f, Quaternion.FromToRotation(Vector3.up, way));
        }
    }
}
