using System;
using System.Linq;
using Idukki.Audio;
using Idukki.Core;
using Idukki.Player;
using Idukki.Rules.People;
using Idukki.Rules.Vehicles;
using UnityEngine;

namespace Idukki.Vehicles
{
    /// <summary>
    /// What a crash does to a vehicle. The bodywork is pushed in where it is hit, glass breaks, and the engine loses health: it smokes, then loses
    /// power, then catches fire, and some seconds later the tank goes up. A burnt-out wreck cannot be driven and is cleared away when nobody
    /// is near. Settings > Vehicle damage switches all of it off. The player's own health is <see cref="PlayerHealth"/>'s business.
    /// What a blow costs is the rules' (Condition, Dent); the metal is <see cref="Bodywork"/>'s, the fire <see cref="VehicleFire"/>'s.
    /// </summary>
    [RequireComponent(typeof(VehicleController), typeof(Rigidbody))]
    public sealed class VehicleDamage : MonoBehaviour
    {
        public const float Full = Condition.Full, Smokes = Condition.Smokes, Fails = Condition.Fails, FreeSpeed = Condition.FreeSpeed;
        const float ClearBeyond = 70f;

        [SerializeField] MeshFilter _bodywork;                  // the part that dents
        [SerializeField] float _engineAt = 1f;                  // +1: engine in front, -1: at the back
        [SerializeField] GameObject _effects;                   // prefab: Smoke, Flames, Blast, Shards (VehicleEffects in the importer)
        [SerializeField] Material _burnt;

        readonly Condition _state = new Condition();
        VehicleController _vehicle;
        Rigidbody _body;
        Bodywork _metal;
        VehicleFire _fire;
        Vector3 _going;
        float _quiet = 1.5f;

        public static event Action<VehicleDamage> Exploded;

        /// <summary>Everybody aboard felt a knock: by how many metres a second it changed the speed. Raised whether or not damage is switched on.</summary>
        public event Action<float> Knocked;

        /// <summary>100 as new; at 0 it burns.</summary>
        public float Health => _state.Health;

        public bool OnFire => _state.OnFire;

        public bool Wrecked => _state.Wrecked;

        public bool GlassBroken => _metal.GlassGone;

        /// <summary>The deepest dent so far, in metres.</summary>
        public float DeepestSoFar => _metal.DeepestSoFar;

        /// <summary>The share of its power the engine still has.</summary>
        public float Power => _state.Power;

        /// <summary>His own vehicle is put away, not destroyed: there is another in the yard when he has slept.</summary>
        public bool KeepWhenCleared { get; set; }

        /// <summary>How much health a sudden change of speed costs, in points: nothing below a parking knock, everything at about 75 km/h into a wall.</summary>
        public static float Cost(float changeOfSpeed) => Condition.Cost(changeOfSpeed);

        public void Configure(MeshFilter bodywork, float engineAt, GameObject effects, Material burnt)
        {
            _bodywork = bodywork;
            _engineAt = engineAt;
            _effects = effects;
            _burnt = burnt;
        }

        /// <summary>A blow at a place, pushing in a direction, that changes the vehicle's speed by so many metres a second.</summary>
        public void Hit(Vector3 at, Vector3 push, float change)
        {
            var sound = new CrashSound(change);
            EffectSounds.Play(sound.Name, at, sound.Loudness, sound.Near);
            if (!GameSettings.VehicleDamage) return;
            if (change > FreeSpeed)
            {
                _metal.Push(at, push, change);
                Fire()?.Splinter(at, change);
            }

            if (change > Condition.BreaksGlassAbove) BreakGlass();
            Lose(Condition.Harm(change, transform.InverseTransformPoint(at).z * _engineAt > 0.3f));
        }

        /// <summary>The tank goes up: whatever is near is thrown and hurt, and the vehicle is a wreck.</summary>
        public void Explode()
        {
            if (!_state.Explode()) return;
            Vector3 middle = _body.worldCenterOfMass;
            _vehicle.PowerLeft = 0f;
            BreakGlass();
            Show();
            _metal.Char(_burnt, _fire?.Root);
            _fire?.Blow();
            EffectSounds.Play("Explosion", middle, 1f, 28f, 0.04f);
            for (int i = 0; i < Dent.OfAnExplosion; i++)
            {
                Vector3 way = UnityEngine.Random.onUnitSphere;
                way.y = Mathf.Abs(way.y) * 0.6f - 0.1f;
                _metal.Push(middle + way * 1.1f, -way, Dent.BlowOfAnExplosion);
            }

            Vector3 lift = Vector3.up * (_body.mass * 4.6f) + UnityEngine.Random.insideUnitSphere * _body.mass;
            _body.AddForceAtPosition(lift, middle + transform.forward * (_engineAt * -0.35f), ForceMode.Impulse);
            foreach (VehicleController other in VehicleController.All.Where(v => v != _vehicle).ToList()) Throw(other, middle);
            Harm(PlayerSession.Instance, middle);
            Exploded?.Invoke(this);
        }

        /// <summary>As new: for the vehicle that waits in his yard.</summary>
        public void Repair()
        {
            _state.Repair();
            _vehicle.PowerLeft = 1f;
            _metal.AsNew();
            _fire?.Destroy();
            _fire = null;
        }

        void Awake()
        {
            _vehicle = GetComponent<VehicleController>();
            _body = GetComponent<Rigidbody>();
            _metal = new Bodywork(this, _bodywork);
            _vehicle.Repositioned += Calm;
        }

        void OnDestroy()
        {
            _vehicle.Repositioned -= Calm;
            _metal.Destroy();
        }

        void FixedUpdate() => _going = _body.linearVelocity;

        void Update()
        {
            _quiet = Mathf.Max(0f, _quiet - Time.deltaTime);
            _fire?.Flicker(OnFire || _state.StillBurning);
            WhatBecameOfIt became = _state.Step(Time.deltaTime);
            if (became == WhatBecameOfIt.Explodes)
            {
                Explode();
            }
            else if (became == WhatBecameOfIt.BurntOut)
            {
                Show();
                _fire?.Crackle(false);
            }

            Camera eye = Camera.main;
            if (_state.MayBeCleared && eye && Vector3.Distance(eye.transform.position, transform.position) > ClearBeyond) Clear();
        }

        void OnCollisionEnter(Collision hit)
        {
            var person = hit.collider.GetComponentInParent<People.Person>();
            if (person) RunInto(person, hit);
            else Struck(hit);
        }

        void OnCollisionStay(Collision hit)
        {
            if (hit.impulse.magnitude > 3f * _body.mass && !hit.collider.GetComponentInParent<People.Person>()) Struck(hit);
        }

        // Being put down is not a crash.
        void Calm() => _quiet = 0.6f;

        // People are not walls: what happens to them is theirs to say, and the vehicle takes no harm.
        void RunInto(People.Person person, Collision hit)
        {
            bool was = person.Dead || person.Down;
            person.RunInto(_going, StraightAt(hit), Strike.AtHeight(Highest(hit)));
            if (!person.Dead && !person.Down) return;
            _body.linearVelocity = _going * 0.88f;
            PlayerSession player = PlayerSession.Instance;
            if (!was && player && player.Vehicle == _vehicle && World.Law.Instance) World.Law.Instance.RunOver(person);
        }

        // How much of its speed goes straight at what it met: along the side of the vehicle it is next to nothing.
        float StraightAt(Collision hit)
        {
            Vector3 into = hit.GetContact(0).normal;
            into.y = 0f;
            return Mathf.Abs(Vector3.Dot(_going, into.normalized));
        }

        // How far up him it reaches, as a share of his height.
        static float Highest(Collision hit)
        {
            Bounds he = hit.collider.bounds;
            float top = Enumerable.Range(0, hit.contactCount).Max(i => hit.GetContact(i).point.y);
            return Mathf.InverseLerp(he.min.y, he.max.y, top);
        }

        // The player on foot is no wall either: however he comes to stand against it, or in it, it takes no harm.
        void Struck(Collision hit)
        {
            float change = hit.impulse.magnitude / _body.mass;
            if (hit.collider is CharacterController || hit.contactCount == 0 || !Condition.Felt(change, _quiet)) return;
            Knocked?.Invoke(change);
            ContactPoint contact = hit.GetContact(0);
            Hit(contact.point, hit.impulse.normalized * Mathf.Sign(Vector3.Dot(hit.impulse, _body.worldCenterOfMass - contact.point)), change);
        }

        void Lose(float points)
        {
            if (Wrecked || points <= 0f) return;
            bool caughtFire = _state.Lose(points, UnityEngine.Random.value);
            _vehicle.PowerLeft = Power;
            Show();
            if (!caughtFire) return;
            _fire?.Crackle(true);
            if (TryGetComponent(out TrafficDriver driver) && driver.enabled) driver.GiveUp();        // whoever was in it gets out and away
        }

        void BreakGlass()
        {
            if (!GlassBroken) EffectSounds.Play("Glass", transform.position + Vector3.up * 0.8f, 0.9f, 7f);
            _metal.BreakGlass();
        }

        void Show() => Fire()?.Show(new SmokeAndFlames(_state));

        VehicleFire Fire() => _fire ??= _effects ? VehicleFire.Make(_effects, transform, _engineAt) : null;

        void Clear()
        {
            if (KeepWhenCleared) gameObject.SetActive(false);
            else Destroy(gameObject);
        }

        static void Throw(VehicleController other, Vector3 middle)
        {
            Vector3 push = other.transform.position - middle;
            float force = Condition.BlastAt(push.magnitude);
            if (force <= 0f) return;
            push.Normalize();
            other.GetComponent<Rigidbody>().AddForce((push + Vector3.up * 0.5f) * (other.Spec.MassKg * 5f * force), ForceMode.Impulse);
            if (other.TryGetComponent(out VehicleDamage damage)) damage.Hit(other.transform.position - push, push, Condition.BlastBlow * force);
        }

        void Harm(PlayerSession player, Vector3 middle)
        {
            if (!player) return;
            float harm = Condition.BlastHarm(Vector3.Distance(player.transform.position, middle), player.Vehicle == _vehicle);
            if (harm > 0f) player.GetComponent<PlayerHealth>().Damage(harm);
        }
    }
}
