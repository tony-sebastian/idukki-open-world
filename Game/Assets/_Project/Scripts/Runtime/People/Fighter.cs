using System.Collections.Generic;
using System.Linq;
using Idukki.Audio;
using Idukki.Player;
using Idukki.Rules.Combat;
using Idukki.Rules.People;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Idukki.People
{
    /// <summary>
    /// Somebody who goes for the player with his fists or a stick, as it is seen: he runs up, strikes, and the blow meets or not. What he does when is
    /// the rule's (Rules/Combat/Brawler). A constable is called off by the law (<see cref="World.Law"/>). Never a child, and never against one.
    /// </summary>
    [RequireComponent(typeof(Person))]
    public sealed partial class Fighter : MonoBehaviour
    {
        [AutoStaticsCleanup]
        static readonly List<Fighter> All = new List<Fighter>();

        Person _me;
        Animator _animator;
        HandGrip _hand;
        StickInHand _stick;
        Brawler _brawler;

        public bool Active { get; private set; }

        public bool Police { get; private set; }

        public bool HasStick { get; private set; }

        /// <summary>Blows that met the player. For tests.</summary>
        public int Landed { get; private set; }

        public static Fighter Begin(Person person, bool stick, bool police = false)
        {
            if (person.IsChild || person.Dead)
            {
                return null;
            }

            if (!person.TryGetComponent(out Fighter f))
            {
                f = person.gameObject.AddComponent<Fighter>();
            }

            if (f.Active)
            {
                return f;
            }

            f.Active = true;
            f.Police = police;
            f._brawler = new Brawler(police, stick, Random.Range(0.3f, 0.9f));
            f.Take(stick);
            return f;
        }

        public void End()
        {
            if (!Active)
            {
                return;
            }

            Active = false;
            if (!Police)
            {
                Take(false);
            }

            if (!_me.Dead && !_me.Down)
            {
                Walks(0.2f);
            }
        }

        /// <summary>One step of the fight; returns how fast he goes, for his legs.</summary>
        public float Step(float dt)
        {
            PlayerSession player = PlayerSession.Instance;
            if (!player)
            {
                End();
                return 0f;
            }

            Vector3 to = player.transform.position - transform.position;
            var health = player.GetComponent<PlayerHealth>();
            FightMove move = _brawler.Step(See(to, player, health), dt, Random.value);
            to.y = 0f;
            if (_brawler.Arrives)
            {
                Arrive(health);
            }

            switch (move)
            {
                case FightMove.GivesUp:
                    End();
                    return 0f;
                case FightMove.Goes:
                    return _me.Go(to, _brawler.Speed, dt);
                case FightMove.Strikes:
                    _animator.CrossFadeInFixedTime(_brawler.Clip, 0.08f, 0);
                    break;
                case FightMove.Recovers:
                    Walks(0.18f);
                    break;
            }

            _me.Face(to, dt);
            return 0f;
        }

        void Awake()
        {
            _me = GetComponent<Person>();
            _animator = GetComponent<Animator>();
            _hand = new HandGrip(_animator, true);
            _stick = new StickInHand(transform);
        }

        void OnEnable() => All.Add(this);

        void OnDisable()
        {
            All.Remove(this);
            Active = false;
        }

        void LateUpdate()
        {
            if (HasStick && _animator.enabled)
            {
                _stick.Hold(_hand);
            }
        }

        FightSight See(Vector3 to, PlayerSession player, PlayerHealth health)
        {
            float up = to.y;
            to.y = 0f;
            float far = to.magnitude;
            Vector3 him = player.transform.position;
            int nearer = All.Count(f => f.Active && f != this && Vector3.Distance(f.transform.position, him) < far);
            return new FightSight(
                far,
                up,
                Vector3.Angle(transform.forward, to),
                health.IsDown,
                player.Current == PlayerSession.Mode.Driving,
                nearer
            );
        }

        void Arrive(PlayerHealth him)
        {
            bool meets = _brawler.Meets;
            EffectSounds.Play(meets ? "Knock" : "Whoosh", _hand.Fist, meets ? 0.9f : 0.5f, 2.5f, 0.12f);
            if (!meets)
            {
                return;
            }

            Landed++;
            him.Strike(transform.position, HasStick ? BodyPart.Arm : BodyPart.Head, _brawler.Harm);
        }

        void Walks(float fade) => _me.Stand(fade);

        void Take(bool stick)
        {
            HasStick = stick;
            _stick.Show(stick);
        }
    }
}
