using System;
using Idukki.Core;
using Idukki.Rules.Body;
using Idukki.Rules.People;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>
    /// The player's health in the scene. What hurts, how it comes back and what happens at zero is a rule (<see cref="Health"/>); this
    /// gives the rule its time and its figures and lets the rest of the game ask.
    /// </summary>
    public sealed class PlayerHealth : MonoBehaviour
    {
        public const float Max = Health.Max;

        [SerializeField]
        readonly float _regenDelay = 6f;

        [SerializeField]
        readonly float _regenPerSecond = 2.5f;

        [SerializeField]
        readonly float _regenCeiling = 50f;

        [SerializeField]
        readonly float _downSeconds = 3.5f;

        Health _health;

        public float Current => Rule.Current;
        public float Fraction => Rule.Fraction;
        public bool IsDown => Rule.IsDown;

        /// <summary>Raised with the amount lost.</summary>
        public event Action<float> Damaged
        {
            add => Rule.Damaged += value;
            remove => Rule.Damaged -= value;
        }

        public event Action KnockedOut
        {
            add => Rule.KnockedOut += value;
            remove => Rule.KnockedOut -= value;
        }

        /// <summary>Raised when the player comes round with full health.</summary>
        public event Action Restored
        {
            add => Rule.Restored += value;
            remove => Rule.Restored -= value;
        }

        /// <summary>What is seen of it on him.</summary>
        public SeenHurt Seen { get; } = new SeenHurt();

        Health Rule => _health ??= new Health(new HealthSpec(_regenDelay, _regenPerSecond, _regenCeiling, _downSeconds));

        /// <summary>Health lost in a vehicle for a sudden change of speed, in metres per second.</summary>
        public static float DamageForImpact(float deltaV) => Health.DamageForImpact(deltaV);

        /// <summary>Health lost on foot for landing at a downward speed, in metres per second.</summary>
        public static float DamageForFall(float landingSpeed) => Health.DamageForFall(landingSpeed);

        /// <summary>Call once every physics step while the player is in a vehicle, with the vehicle's velocity.</summary>
        public void FeelVehicle(Vector3 velocity, float dt) => Rule.FeelVehicle(velocity.ToRule(), dt);

        /// <summary>Being picked up and put down (recover, god mode, getting in) is not an impact.</summary>
        public void ForgetMotion() => Rule.ForgetMotion();

        public void Damage(float amount) => Rule.Damage(amount);

        /// <summary>Somebody or something strikes him from a place: it hurts, and it is seen where.</summary>
        public void Strike(Vector3 from, BodyPart part, float amount)
        {
            Vector3 towards = from - transform.position;
            towards.y = 0f;
            Seen.Struck(part, ShownHarm.Side(Vector3.SignedAngle(transform.forward, towards, Vector3.up)));
            Damage(amount);
        }

        /// <summary>Sets the health outright (a loaded game).</summary>
        public void Set(float health) => Rule.Set(health);

        /// <summary>Full health again, and no longer knocked out.</summary>
        public void Restore() => Rule.Restore();

        void Update()
        {
            Rule.Step(Time.deltaTime);
        }
    }
}
