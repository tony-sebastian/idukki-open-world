using System;
using Idukki.Player;
using OpenWorld.Controls;
using OpenWorld.Core;
using OpenWorld.People;
using OpenWorld.Player;
using OpenWorld.Rules.Combat;
using OpenWorld.Rules.OnFoot;
using OpenWorld.Rules.People;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Idukki.Combat
{
    /// <summary>
    /// The strike button with the urumi put away. Which blow comes when is the rule's (Rules/Combat/Blows); here it is seen who stands before him
    /// within an arm's length, and he is hit. A child never is.
    /// </summary>
    public sealed partial class Fists : MonoBehaviour, IStrikes
    {
        const float ChestHigh = 1.25f;

        [NoAutoStaticsCleanup]
        static readonly Collider[] Near = new Collider[24];

        readonly Blows _blows = new Blows();
        PlayerSession _player;
        PlayerWalker _walker;
        GameControls _controls;
        HandGrip _hand;

        /// <summary>Somebody was hit, and whether it knocked him down.</summary>
        [AutoStaticsCleanup]
        public static event Action<Person, bool> Hit;

        [AutoStaticsCleanup]
        public static Fists Instance { get; private set; }

        /// <summary>The clip the body should play now, or null.</summary>
        public string Clip => _blows.Now == Blow.None ? null : _blows.Now.ToString();

        bool IStrikes.Drawn => false;
        float IStrikes.Turn => 0f;
        float IStrikes.Lift => 0f;

        public bool Aiming => _blows.Now != Blow.None;

        bool HandsFree
        {
            get
            {
                if (_player.Current != PlayerSession.Mode.OnFoot || GameState.Stands)
                {
                    return false;
                }

                bool swordInHand = Urumi.Instance && Urumi.Instance.Drawn;
                return _walker.enabled && _walker.Now == Doing.Walking && !swordInHand;
            }
        }

        void Awake()
        {
            Instance = this;
            InHisHands.Bare = this;
            _player = GetComponent<PlayerSession>();
            _walker = GetComponent<PlayerWalker>();
            _controls = GameControls.Instance;
        }

        void Start() => _hand = new HandGrip(FindAnyObjectByType<PlayerBody>().GetComponent<Animator>(), true);

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                InHisHands.Bare = null;
            }
        }

        void Update()
        {
            _blows.Step(HandsFree, _controls.Strike.WasPressedThisFrame(), Time.deltaTime);
            if (_blows.Lands)
            {
                Land();
            }
        }

        void Land()
        {
            Vector3 way = Camera.main ? Camera.main.transform.forward : transform.forward;
            way.y = 0f;
            way.Normalize();
            Vector3 chest = transform.position + Vector3.up * ChestHigh;
            Person met = WhoStandsThere(chest + way * (Blows.Reach * 0.7f));
            if (!met)
            {
                EffectSounds.Play("Whoosh", chest + way * 0.5f, 0.45f, 2f, 0.15f);
                return;
            }

            Vector3 fist = _hand.Fist;
            BodyPart part = met.Shape?.Nearest(fist) ?? BodyPart.Chest;
            bool fell = met.Beaten(transform.position, part, Blows.Force(_blows.Now));
            EffectSounds.Play("Knock", fist, 1f, 3f, 0.12f);
            Hit?.Invoke(met, fell);
        }

        // The nearest to him; nobody who lies there already, and never a child.
        Person WhoStandsThere(Vector3 before)
        {
            int n = Physics.OverlapSphereNonAlloc(before, Blows.Round, Near, ~0, QueryTriggerInteraction.Ignore);
            Person met = null;
            float least = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var p = Near[i].GetComponentInParent<Person>();
                if (!p || p.Dead || p.Down || p.IsChild)
                {
                    continue;
                }

                float d = (p.transform.position - transform.position).sqrMagnitude;
                if (d >= least)
                {
                    continue;
                }

                least = d;
                met = p;
            }

            return met;
        }
    }
}
