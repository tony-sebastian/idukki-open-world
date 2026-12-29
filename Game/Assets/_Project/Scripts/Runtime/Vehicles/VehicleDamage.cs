using System;
using System.Collections.Generic;
using Idukki.Audio;
using Idukki.Core;
using Idukki.Player;
using UnityEngine;

namespace Idukki.Vehicles
{
    /// <summary>
    /// What a crash does to a vehicle. The bodywork is pushed in where it is hit, glass breaks, and the engine loses health: it smokes, then loses
    /// power, then catches fire, and some seconds later the tank goes up. A burnt-out wreck cannot be driven and is cleared away when nobody
    /// is near. Settings > Vehicle damage switches all of it off. The player's own health is <see cref="PlayerHealth"/>'s business.
    /// </summary>
    [RequireComponent(typeof(VehicleController), typeof(Rigidbody))]
    public sealed class VehicleDamage : MonoBehaviour
    {
        public const float Full = 100f, Smokes = 55f, Fails = 25f, FreeSpeed = 2.2f;
        const float FireMin = 7f, FireMax = 11f, BlastReach = 9f, ClearAfter = 45f, ClearBeyond = 70f, DentReach = 0.62f, DeepestDent = 0.32f;

        [SerializeField] MeshFilter _bodywork;                  // the part that dents
        [SerializeField] float _engineAt = 1f;                  // +1: engine in front, -1: at the back
        [SerializeField] GameObject _effects;                   // prefab: Smoke, Flames, Blast, Shards (VehicleEffects in the importer)
        [SerializeField] Material _burnt;

        VehicleController _vehicle; Rigidbody _body; Transform _fx; ParticleSystem _smoke, _flames, _blast, _shards; Light _glow; AudioSource _fireSound;
        Mesh _mine, _original; Vector3[] _shape, _bent; Material[] _materials; float _burning, _wreckedFor, _quiet; bool _glassGone;

        /// <summary>100 as new; at 0 it burns.</summary>
        public float Health { get; private set; } = Full;
        public bool OnFire => _burning > 0f;
        public bool Wrecked { get; private set; }
        public bool GlassBroken => _glassGone;
        /// <summary>The deepest dent so far, in metres.</summary>
        public float DeepestSoFar { get; private set; }
        /// <summary>The share of its power the engine still has.</summary>
        public float Power => Wrecked || OnFire ? 0f : Health < Fails ? 0.45f : Health < Smokes ? 0.8f : 1f;
        public static event Action<VehicleDamage> Exploded;
        /// <summary>Everybody aboard felt a knock: by how many metres a second it changed the speed. Raised whether or not damage is switched on.</summary>
        public event Action<float> Knocked;

        public void Configure(MeshFilter bodywork, float engineAt, GameObject effects, Material burnt) { _bodywork = bodywork; _engineAt = engineAt; _effects = effects; _burnt = burnt; }

        void Awake() { _vehicle = GetComponent<VehicleController>(); _body = GetComponent<Rigidbody>(); _quiet = 1.5f; _vehicle.Repositioned += Calm; }
        void OnDestroy() { if (_vehicle) _vehicle.Repositioned -= Calm; if (_mine) Destroy(_mine); }
        void Calm() => _quiet = 0.6f;                           // being put down is not a crash

        /// <summary>How much health a sudden change of speed costs, in points: nothing below a parking knock, everything at about 75 km/h into a wall.</summary>
        public static float Cost(float changeOfSpeed) => changeOfSpeed <= FreeSpeed ? 0f : Mathf.Pow(changeOfSpeed - FreeSpeed, 1.45f) * 1.55f;

        void OnCollisionEnter(Collision hit) { if (Somebody(hit)) return; Struck(hit); }

        // People are not walls: what happens to them is theirs to say, and the vehicle takes no harm.
        Vector3 _going; void FixedUpdate() => _going = _body.linearVelocity;
        bool Somebody(Collision hit)
        {
            var person = hit.collider.GetComponentInParent<People.Person>(); if (!person) return false; Vector3 going = _going; bool was = person.Dead || person.Down; person.RunInto(going); if (!was && (person.Dead || person.Down) && World.Law.Instance && Player.PlayerSession.Instance && Player.PlayerSession.Instance.Vehicle == _vehicle) World.Law.Instance.RunOver(person);
            if (person.Dead || person.Down) _body.linearVelocity = going * 0.88f; return true;
        }
        void OnCollisionStay(Collision hit) { if (hit.impulse.sqrMagnitude > 9f * _body.mass * _body.mass) if (!hit.collider.GetComponentInParent<People.Person>()) Struck(hit); }

        void Struck(Collision hit)
        {
            if (_quiet > 0f || hit.contactCount == 0) return; float change = hit.impulse.magnitude / _body.mass; if (change < 0.8f) return; Knocked?.Invoke(change);
            ContactPoint contact = hit.GetContact(0); Hit(contact.point, hit.impulse.normalized * Mathf.Sign(Vector3.Dot(hit.impulse, _body.worldCenterOfMass - contact.point)), change);
        }

        /// <summary>A blow at a place, pushing in a direction, that changes the vehicle's speed by so many metres a second.</summary>
        public void Hit(Vector3 at, Vector3 push, float change)
        {
            EffectSounds.Play(change > 7f ? "Crash_Hard" : change > 3f ? "Crash" : "Knock", at, Mathf.Clamp01(0.25f + change / 10f), Mathf.Lerp(4f, 14f, change / 12f)); if (!GameSettings.VehicleDamage) return;
            Effects(); if (change > FreeSpeed) { Dent(at, push, change); if (_shards) { _shards.transform.position = at; _shards.Emit(Mathf.Clamp((int)(change * 3f), 4, 40)); } }
            if (change > 5.5f && !_glassGone) BreakGlass();
            bool byEngine = transform.InverseTransformPoint(at).z * _engineAt > 0.3f; Lose(Cost(change) * (byEngine ? 1.25f : 0.8f));
        }

        void Lose(float points)
        {
            if (Wrecked || points <= 0f) return; Health = Mathf.Max(0f, Health - points); _vehicle.PowerLeft = Power; Show();
            if (Health <= 0f && !OnFire) CatchFire();
        }

        void CatchFire()
        {
            _burning = UnityEngine.Random.Range(FireMin, FireMax); _vehicle.PowerLeft = 0f; Effects(); Show();
            if (_fireSound) { _fireSound.clip = SoundSet.Instance ? SoundSet.Instance.Pick("Fire") : null; if (_fireSound.clip) _fireSound.Play(); }
            if (TryGetComponent(out TrafficDriver driver) && driver.enabled) driver.GiveUp();        // whoever was in it gets out and away
        }

        // Smoke by health: a thin grey wisp, then thick and dark; flames once it burns.
        void Show()
        {
            if (!_smoke) return; ParticleSystem.EmissionModule smoke = _smoke.emission; ParticleSystem.MainModule look = _smoke.main; float bad = Wrecked ? 0.7f : Mathf.InverseLerp(Smokes, 0f, Health);
            smoke.rateOverTime = Health < Smokes ? Mathf.Lerp(5f, 20f, bad) : 0f; float grey = Mathf.Lerp(0.72f, 0.07f, bad); look.startColor = new Color(grey, grey, grey, Mathf.Lerp(0.28f, 0.75f, bad)); if (Health < Smokes && !_smoke.isPlaying) _smoke.Play();
            ParticleSystem.EmissionModule flames = _flames.emission; flames.rateOverTime = OnFire ? 16f : Wrecked && _wreckedFor < 18f ? 9f : 0f; if ((OnFire || Wrecked) && !_flames.isPlaying) _flames.Play();
        }

        void Effects()
        {
            if (_fx || !_effects) return; _fx = Instantiate(_effects, transform).transform; _fx.localPosition = new Vector3(0f, 0.35f, _engineAt * 1.15f); _fx.localRotation = Quaternion.identity;
            ParticleSystem Part(string name) => _fx.Find(name).GetComponent<ParticleSystem>(); _smoke = Part("Smoke"); _flames = Part("Flames"); _blast = Part("Blast"); _shards = Part("Shards"); _glow = _fx.GetComponentInChildren<Light>(true); _fireSound = _fx.GetComponent<AudioSource>();
        }

        void Update()
        {
            float dt = Time.deltaTime; if (_quiet > 0f) _quiet -= dt;
            if (_glow) { _glow.enabled = OnFire || (Wrecked && _wreckedFor < 18f); _glow.intensity = 5f * Mathf.Lerp(0.6f, 1.25f, Mathf.PerlinNoise(Time.time * 9f, 0.5f)); }
            if (OnFire) { _burning -= dt; if (_burning <= 0f) Explode(); return; }
            if (!Wrecked) return;
            bool burnt = _wreckedFor < 18f; _wreckedFor += dt; if (burnt && _wreckedFor >= 18f) { Show(); if (_fireSound) _fireSound.Stop(); }
            Camera eye = Camera.main; if (_wreckedFor > ClearAfter && eye && (eye.transform.position - transform.position).sqrMagnitude > ClearBeyond * ClearBeyond) Clear();
        }

        void Clear() { if (KeepWhenCleared) gameObject.SetActive(false); else Destroy(gameObject); }
        /// <summary>His own vehicle is put away, not destroyed: there is another in the yard when he has slept.</summary>
        public bool KeepWhenCleared { get; set; }

        /// <summary>The tank goes up: whatever is near is thrown and hurt, and the vehicle is a wreck.</summary>
        public void Explode()
        {
            if (Wrecked) return; Effects(); Wrecked = true; Health = 0f; _burning = 0f; _wreckedFor = 0f; _vehicle.PowerLeft = 0f; Vector3 middle = _body.worldCenterOfMass; if (!_glassGone) BreakGlass(); Char(); Show();
            if (_blast) _blast.Play(true); EffectSounds.Play("Explosion", middle, 1f, 28f, 0.04f);
            for (int i = 0; i < 7; i++) { Vector3 way = UnityEngine.Random.onUnitSphere; way.y = Mathf.Abs(way.y) * 0.6f - 0.1f; Dent(middle + way * 1.1f, way * -0.7f, 9f); }
            _body.AddForceAtPosition(Vector3.up * (_body.mass * 4.6f) + UnityEngine.Random.insideUnitSphere * _body.mass, middle + transform.forward * (_engineAt * -0.35f), ForceMode.Impulse);
            foreach (VehicleController other in new List<VehicleController>(VehicleController.All))
            {
                float away = Vector3.Distance(other.transform.position, middle); if (other == _vehicle || away > BlastReach) continue; float force = 1f - away / BlastReach; Vector3 push = (other.transform.position - middle).normalized;
                other.GetComponent<Rigidbody>().AddForce((push + Vector3.up * 0.5f) * (other.Spec.MassKg * 5f * force), ForceMode.Impulse); if (other.TryGetComponent(out VehicleDamage damage)) damage.Hit(other.transform.position - push, push, 9f * force);
            }
            PlayerSession player = PlayerSession.Instance;
            if (player)
            {
                float away = Vector3.Distance(player.transform.position, middle); bool inside = player.Vehicle == _vehicle;
                if (inside || away < BlastReach) player.GetComponent<PlayerHealth>().Damage(inside ? 200f : 95f * Mathf.Pow(1f - away / BlastReach, 0.8f));
            }
            Exploded?.Invoke(this);
        }

        /// <summary>As new: for the vehicle that waits in his yard.</summary>
        public void Repair()
        {
            Health = Full; Wrecked = false; _burning = _wreckedFor = 0f; _glassGone = false; DeepestSoFar = 0f; _vehicle.PowerLeft = 1f; if (_original) { _bodywork.sharedMesh = _original; Destroy(_mine); _mine = null; _shape = null; _original = null; }
            if (_materials != null) foreach (Renderer r in GetComponentsInChildren<MeshRenderer>(true)) if (_were.TryGetValue(r, out Material[] was)) r.sharedMaterials = was; if (_fx) { Destroy(_fx.gameObject); _fx = null; _smoke = null; _glow = null; }
        }

        readonly Dictionary<Renderer, Material[]> _were = new Dictionary<Renderer, Material[]>();
        void Remember(Renderer r) { _materials ??= new Material[0]; if (!_were.ContainsKey(r)) _were[r] = r.sharedMaterials; }

        void BreakGlass()
        {
            _glassGone = true; EffectSounds.Play("Glass", transform.position + Vector3.up * 0.8f, 0.9f, 7f);
            foreach (MeshRenderer r in GetComponentsInChildren<MeshRenderer>())
            {
                Material[] slots = r.sharedMaterials; bool any = false; for (int i = 0; i < slots.Length; i++) if (slots[i] && slots[i].name.EndsWith("_Glass")) any = true;
                if (!any) continue; Remember(r); for (int i = 0; i < slots.Length; i++) if (slots[i] && slots[i].name.EndsWith("_Glass")) slots[i] = Nothing(); r.sharedMaterials = slots;
            }
        }

        static Material _nothing;
        // Glass that has fallen out: a see-through material with no colour at all.
        static Material Nothing() { if (_nothing) return _nothing; _nothing = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = "Broken Glass" }; _nothing.SetFloat("_Surface", 1f); _nothing.SetFloat("_SrcBlend", 0f); _nothing.SetFloat("_DstBlend", 1f); _nothing.SetFloat("_ZWrite", 0f); _nothing.renderQueue = 3000; _nothing.SetColor("_BaseColor", Color.clear); return _nothing; }

        void Char()
        {
            foreach (MeshRenderer r in GetComponentsInChildren<MeshRenderer>())
            {
                if (_fx && r.transform.IsChildOf(_fx)) continue; Remember(r); Material[] slots = r.sharedMaterials; for (int i = 0; i < slots.Length; i++) if (!slots[i] || slots[i].name != "Broken Glass") slots[i] = _burnt; r.sharedMaterials = slots;
            }
        }

        // Pushes the bodywork in round the place that was hit, most in the middle, crumpled rather than smooth, and never deeper than metal goes.
        void Dent(Vector3 at, Vector3 push, float change)
        {
            if (!_bodywork) return;
            if (!_mine) { _original = _bodywork.sharedMesh; if (!_original.isReadable) return; _mine = Instantiate(_original); _mine.name = _original.name + " (dented)"; _mine.MarkDynamic(); _shape = _original.vertices; _bent = _original.vertices; _bodywork.sharedMesh = _mine; }
            Vector3 centre = _bodywork.transform.InverseTransformPoint(at), way = _bodywork.transform.InverseTransformDirection(push).normalized; float reach = DentReach * Mathf.Lerp(0.55f, 1.5f, change / 14f), depth = Mathf.Min(DeepestDent, (change - 1.2f) * 0.040f); if (depth <= 0f) return;
            for (int i = 0; i < _bent.Length; i++)
            {
                float d = (_bent[i] - centre).magnitude; if (d > reach) continue; float near = 1f - d / reach; near *= near * (3f - 2f * near); Vector3 s = _shape[i];
                float crumple = 0.65f + 0.7f * Mathf.PerlinNoise(s.x * 7f + s.y * 5f + 30f, s.z * 7f + 30f); Vector3 to = _bent[i] + way * (depth * near * crumple), moved = Vector3.ClampMagnitude(to - s, DeepestDent); _bent[i] = s + moved; DeepestSoFar = Mathf.Max(DeepestSoFar, moved.magnitude);
            }
            _mine.vertices = _bent; _mine.RecalculateNormals(); _mine.RecalculateBounds();
        }
    }
}
