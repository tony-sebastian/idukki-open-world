using System;
using System.Collections.Generic;
using Idukki.Audio;
using Idukki.Controls;
using Idukki.People;
using Idukki.Player;
using UnityEngine;

namespace Idukki.Combat
{
    /// <summary>
    /// The urumi, the flexible sword of kalaripayattu: one long blade of spring steel, drawn and put away with one key; put away it is not to be seen (the owner's wish). A press of the strike
    /// button is a stroke, and each follows on the last if it comes in time: across, back across, and a leaping full turn that takes heads. Held down, the blade is kept going in
    /// a figure of eight. The hand is moved by <see cref="UrumiForm"/> and <see cref="UrumiRig"/>; the blade itself only by physics (<see cref="SteelRibbon"/>). Whoever the
    /// steel really touches, fast enough, is cut: <see cref="Person.Struck"/>. Children never.
    /// </summary>
    [DefaultExecutionOrder(60)]          // after the body has been posed for the frame
    public sealed class Urumi : MonoBehaviour
    {
        const float ChainWithin = 0.45f, HeldFor = 0.26f, ClashFrom = 7f; const int Whirling = 3;

        [SerializeField] PlayerSession _player; [SerializeField] PlayerWalker _walker; [SerializeField] PlayerBody _body; [SerializeField] Material _steel, _grip, _sheen; [SerializeField] GameObject _bloodPrefab; [SerializeField] Material _stain, _flesh;

        public static Urumi Instance { get; private set; }
        public bool Drawn { get; private set; }
        /// <summary>The stroke being made, 0 to 2, 3 for the whirl, or -1.</summary>
        public int Striking { get; private set; } = -1;
        /// <summary>The clip the body should play now, or null: a low stance when he strikes on the spot; walking, his legs go on walking.</summary>
        public string Clip => Striking >= 0 && _walker && new Vector2(_walker.Velocity.x, _walker.Velocity.z).sqrMagnitude < 0.25f ? "Guard" : null;
        /// <summary>He faces what he strikes at. How far round he has turned in the leap, and how high he is in it.</summary>
        public bool Aiming => Striking >= 0; public float Turn { get; private set; } public float Lift { get; private set; }
        /// <summary>Somebody was cut: who, and whether it killed him.</summary>
        public static event Action<Person, bool> Cut;
        /// <summary>How far the tip is from the hand. For tests.</summary>
        public float FurthestTip => Vector3.Distance(_blade.At[SteelRibbon.Nodes - 1], _rig.Hand.position);
        public SteelRibbon Blade => _blade;

        UrumiRig _rig; readonly SteelRibbon _blade = new SteelRibbon(); BladeLook _look; GameObject _hilt; Transform _hand; readonly Vector3[] _before = new Vector3[SteelRibbon.Nodes]; readonly List<Person> _near = new List<Person>(); readonly Dictionary<Person, float> _cutAt = new Dictionary<Person, float>(); readonly Dictionary<Person, Vector3> _stood = new Dictionary<Person, Vector3>();
        float _wound, _time, _since = 9f, _much, _held, _clashed, _sang, _tipBefore; int _next; bool _again, _begun; UrumiForm.Pose _pose, _from; GameControls _controls; static readonly RaycastHit[] Under = new RaycastHit[8];

        public void Configure(PlayerSession player, PlayerWalker walker, PlayerBody body, Material steel, Material grip, Material sheen, GameObject blood, Material stain, Material flesh) { _player = player; _walker = walker; _body = body; _steel = steel; _grip = grip; _sheen = sheen; _bloodPrefab = blood; _stain = stain; _flesh = flesh; }

        void Awake() { Instance = this; _controls = GameControls.Instance; Gore.Use(_bloodPrefab, _stain, _flesh); }
        void OnDestroy() { if (Instance == this) Instance = null; _look?.Destroy(); }

        void Start()
        {
            var animator = _body.GetComponent<Animator>(); _rig = new UrumiRig(animator, _body.transform); _hand = _rig.Hand; _look = new BladeLook(_steel, _sheen); _pose = UrumiForm.Stroke(0, 0f);
            _hilt = Part("Grip", PrimitiveType.Cylinder, transform, new Vector3(0.026f, 0.055f, 0.026f), _grip); GameObject guard = Part("Guard", PrimitiveType.Sphere, _hilt.transform, new Vector3(2.6f, 0.22f, 1.6f), _steel); guard.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            Show(false);
        }

        static GameObject Part(string name, PrimitiveType shape, Transform parent, Vector3 size, Material material) { GameObject g = GameObject.CreatePrimitive(shape); g.name = name; Destroy(g.GetComponent<Collider>()); g.transform.SetParent(parent, false); g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = material; return g; }

        void Show(bool drawn) { Drawn = drawn; _look.Show(drawn); _hilt.SetActive(drawn); Striking = -1; _next = 0; _much = 0f; _begun = false; Turn = Lift = 0f; }

        /// <summary>Takes it in his hand, or puts it away.</summary>
        public void Draw(bool drawn) { if (drawn == Drawn) return; Show(drawn); EffectSounds.Play("Steel", _hand.position, 0.55f, 2f); }

        void Update()
        {
            bool free = _player && _player.Current == PlayerSession.Mode.OnFoot && !Core.GameState.MenuOpen && _walker.enabled && Time.timeScale > 0f;
            if (!free || _walker.Now is Doing.Swimming or Doing.Climbing or Doing.Pushing) { if (Drawn && !(_player && _player.Current == PlayerSession.Mode.OnFoot)) Show(false); Striking = -1; Turn = Lift = 0f; return; }
            if (_controls.Weapon.WasPressedThisFrame()) Draw(!Drawn); if (!Drawn) return;
            bool asked = _controls.Strike.WasPressedThisFrame(), down = _controls.Strike.IsPressed(); _held = down ? _held + Time.deltaTime : 0f; _since += Time.deltaTime; if (_since > ChainWithin && Striking < 0) _next = 0;
            if (Striking < 0) { if (asked || down && _held > HeldFor) Begin(_next); else return; }          // held and nothing begun: the press itself was missed
            _time += Time.deltaTime; if (Striking == Whirling) { if (!down) { Striking = -1; _next = 0; } else if (asked) { } return; }
            float lasts = UrumiForm.Lasts[Striking]; if (asked && _time > lasts * 0.25f) _again = true; if (_time < lasts) return;
            bool on = _held > HeldFor; Striking = -1; _since = 0f; Turn = 0f; if (_again) Begin(_next); else if (on) Begin(Whirling);
        }

        void Begin(int which) { Striking = which; _next = which == Whirling ? 0 : (which + 1) % 3; _time = 0f; _again = false; _from = _pose; _from.Turn = 0f; _cutAt.Clear(); }

        void LateUpdate()
        {
            if (!_hand) return; if (!Drawn) return; float dt = Mathf.Min(Time.deltaTime, 0.05f); if (dt <= 0f) return; bool acts = Striking >= 0;
            if (acts) { UrumiForm.Pose p = Striking == Whirling ? UrumiForm.Whirl(_time * UrumiForm.Best.Rate) : UrumiForm.Stroke(Striking, _time); _pose = UrumiForm.Pose.Blend(_from, p, Mathf.SmoothStep(0f, 1f, _time / 0.12f)); } else _pose.Lift = 0f;
            Turn = acts ? _pose.Turn : 0f; Lift = acts ? _pose.Lift : 0f; _much = Mathf.MoveTowards(_much, acts ? 1f : 0f, dt / (acts ? 0.10f : 0.45f));
            SteelRibbon.Grip grip = _rig.Pose(_pose, Mathf.SmoothStep(0f, 1f, _much), dt); if (!_begun) { _blade.Posts.Clear(); _rig.Own(_blade.Posts); for (int i = 0; i < SteelRibbon.Nodes; i++) _blade.Ground[i] = _walker.transform.position.y; _blade.Begin(grip); _begun = true; }
            _hilt.transform.SetPositionAndRotation(grip.At - grip.Way * 0.06f, Quaternion.LookRotation(grip.Edge, grip.Way));
            // From some starts the whirling blade would wind itself round him and stay there. A trained hand feels it and brings the steel clear: his own body lets it by until it is open again.
            _wound = Striking == Whirling && FurthestTip < 1.25f ? _wound + dt : Mathf.Max(0f, _wound - dt * 0.5f); if (_wound > 0.10f) _wound = Mathf.Min(_wound, 0.35f); if (Striking == Whirling && _time > 0.25f) Clear(dt);
            _blade.Posts.Clear(); if (_wound < 0.10f) _rig.Own(_blade.Posts); People(acts); Floor(); for (int i = 0; i < SteelRibbon.Nodes; i++) _before[i] = _blade.At[i];
            _blade.Move(grip, dt, before => _look.Remember(_blade, Time.time, before)); foreach (SteelRibbon.Hit hit in _blade.Hits) Bite(_near[hit.Man], hit); Clash(); Sing();
            Camera eye = Camera.main; Light sun = RenderSettings.sun; Color light = sun ? Color.Lerp(RenderSettings.ambientLight, sun.color, 0.6f) * Mathf.Clamp(sun.intensity, 0.15f, 1f) : Color.gray; _look.Draw(_blade, eye ? eye.transform.position : transform.position, light);
        }

        // The closer the end is to him, the more he throws the steel outwards.
        void Clear(float dt)
        {
            float need = Mathf.Clamp01((1.46f - FurthestTip) / 0.45f); if (need <= 0f) return; Vector3 middle = _walker.transform.position; for (int i = 6; i < SteelRibbon.Nodes; i++) { Vector3 out_ = _blade.At[i] - middle; out_.y = 0f; if (out_.sqrMagnitude > 1e-4f) _blade.Velocity[i] += out_.normalized * (48f * need * dt * i / SteelRibbon.Nodes); }
        }

        // Everybody within reach is something the blade meets. A child it only slides off, whatever happens.
        void People(bool acts)
        {
            _near.Clear(); Vector3 me = _walker.transform.position; foreach (Person p in Person.All)
            {
                if (!p || p.Dead || (p.transform.position - me).sqrMagnitude > 3.2f * 3.2f) continue; Vector3 at = p.transform.position; if (!_stood.TryGetValue(p, out Vector3 was) || (was - at).sqrMagnitude > 1f) was = at; _stood[p] = at; bool cuts = acts && !p.IsChild && !(_cutAt.TryGetValue(p, out float when) && (Striking != Whirling || Time.time - when < 0.5f)) && !Behind(p); float tall = p.IsChild ? 1.15f : 1.6f; Vector3 low = Vector3.up * 0.25f, high = Vector3.up * tall;
                if (!cuts && _cutAt.ContainsKey(p)) continue; _near.Add(p); _blade.Posts.Add(new SteelRibbon.Post { A = at + low, B = at + high, A0 = was + low, B0 = was + high, Radius = 0.21f, Man = cuts ? _near.Count - 1 : -1 });
            }
            if (_stood.Count > 40) _stood.Clear();
        }

        // Nobody is cut through a wall.
        bool Behind(Person p) { Vector3 centre = _walker.transform.position + Vector3.up * 1.15f, to = p.transform.position + Vector3.up * 1.15f - centre; return to.magnitude > 0.5f && Physics.Raycast(centre, to.normalized, out RaycastHit wall, to.magnitude - 0.3f, ~0, QueryTriggerInteraction.Ignore) && !wall.collider.GetComponentInParent<Person>() && !wall.collider.transform.IsChildOf(_walker.transform); }

        void Bite(Person p, SteelRibbon.Hit hit)
        {
            if (!p || p.Dead || p.IsChild) return; _cutAt[p] = Time.time; bool heads = Striking == 2; Vector3 way = hit.Velocity; way.y *= 0.3f; bool dies = p.Struck(_walker.transform.position + Vector3.up * 1.15f, way.normalized, heads); EffectSounds.Play("Cut", hit.At, 1f, 3f, 0.1f); Cut?.Invoke(p, dies);
        }

        // The ground under the blade, felt at every fourth node and even between.
        void Floor()
        {
            float feet = _walker.transform.position.y; for (int i = 0; i < SteelRibbon.Nodes; i += 4 - (i == 24 ? 1 : 0)) { _blade.Ground[i] = Height(_blade.At[i], feet); if (i == SteelRibbon.Nodes - 1) break; }
            for (int i = 0; i < SteelRibbon.Nodes; i++) { int a = i / 4 * 4, b = Mathf.Min(a + 4, SteelRibbon.Nodes - 1); if (i != a && i != b) _blade.Ground[i] = Mathf.Lerp(_blade.Ground[a], _blade.Ground[b], (i - a) / (float)(b - a)); }
        }
        float Height(Vector3 p, float feet)
        {
            var from = new Vector3(p.x, Mathf.Max(p.y, feet) + 0.35f, p.z); int n = Physics.RaycastNonAlloc(from, Vector3.down, Under, 3f, ~0, QueryTriggerInteraction.Ignore); float best = float.MinValue; for (int i = 0; i < n; i++) if (!(Under[i].collider is CharacterController) && !Under[i].collider.GetComponentInParent<Person>() && Under[i].point.y > best) best = Under[i].point.y; return best > float.MinValue ? best : feet - 3f;
        }

        // Walls, vehicles, trees: what a node would pass through stops it, and steel rings on it.
        void Clash()
        {
            if (Striking < 0 && _blade.TipSpeed < 1.5f) return; for (int i = 4; i < SteelRibbon.Nodes; i += 2)
            {
                Vector3 go = _blade.At[i] - _before[i]; float far = go.magnitude; if (far < 0.004f || !Physics.Raycast(_before[i], go / far, out RaycastHit hit, far, ~0, QueryTriggerInteraction.Ignore) || hit.collider is CharacterController || hit.collider.GetComponentInParent<Person>() || hit.collider.transform.IsChildOf(_walker.transform)) continue;
                float speed = _blade.Velocity[i].magnitude; _blade.Strike(i, hit.point + hit.normal * 0.006f, hit.normal); if (speed > ClashFrom && Time.time - _clashed > 0.15f) { _clashed = Time.time; EffectSounds.Play("Steel", hit.point, Mathf.InverseLerp(ClashFrom, 30f, speed) * 0.7f + 0.2f, 3f, 0.12f); }
            }
        }

        // The blade is heard when it goes fastest: once a stroke, once a turn of the whirl.
        void Sing() { float tip = _blade.TipSpeed; if (tip > 11f && tip < _tipBefore && Time.time - _sang > 0.24f) { _sang = Time.time; EffectSounds.Play("Whoosh", _blade.At[SteelRibbon.Nodes - 1], Mathf.InverseLerp(6f, 32f, tip), 3f, 0.14f); } _tipBefore = tip; }
    }
}
