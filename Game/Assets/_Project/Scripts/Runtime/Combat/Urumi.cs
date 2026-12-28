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
    /// The urumi, the flexible sword of kalaripayattu: one long blade of spring steel, worn round the waist like a belt. Drawn and put away with one key. A press of the strike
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

        UrumiRig _rig; readonly SteelRibbon _blade = new SteelRibbon(); BladeLook _look; GameObject _hilt, _belt; Transform _hand, _hips, _spine; readonly Vector3[] _before = new Vector3[SteelRibbon.Nodes]; readonly List<Person> _near = new List<Person>(); readonly Dictionary<Person, float> _cutAt = new Dictionary<Person, float>(); readonly Dictionary<Person, Vector3> _stood = new Dictionary<Person, Vector3>();
        float _time, _since = 9f, _much, _held, _clashed, _sang, _tipBefore; int _next; bool _again, _begun; UrumiForm.Pose _pose, _from; GameControls _controls; static readonly RaycastHit[] Under = new RaycastHit[8];

        public void Configure(PlayerSession player, PlayerWalker walker, PlayerBody body, Material steel, Material grip, Material sheen, GameObject blood, Material stain, Material flesh) { _player = player; _walker = walker; _body = body; _steel = steel; _grip = grip; _sheen = sheen; _bloodPrefab = blood; _stain = stain; _flesh = flesh; }

        void Awake() { Instance = this; _controls = GameControls.Instance; Gore.Use(_bloodPrefab, _stain, _flesh); }
        void OnDestroy() { if (Instance == this) Instance = null; _look?.Destroy(); }

        void Start()
        {
            var animator = _body.GetComponent<Animator>(); _rig = new UrumiRig(animator, _body.transform); _hand = _rig.Hand; _hips = _rig.Hips; _spine = _rig.Neck; _look = new BladeLook(_steel, _sheen); _pose = UrumiForm.Stroke(0, 0f);
            _hilt = Part("Grip", PrimitiveType.Cylinder, transform, new Vector3(0.026f, 0.055f, 0.026f), _grip); GameObject guard = Part("Guard", PrimitiveType.Sphere, _hilt.transform, new Vector3(2.6f, 0.22f, 1.6f), _steel); guard.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            _belt = new GameObject("Urumi Belt"); _belt.transform.SetParent(_body.transform, false); _belt.AddComponent<MeshFilter>(); _belt.AddComponent<MeshRenderer>().sharedMaterial = _steel; Show(false);
        }

        static GameObject Part(string name, PrimitiveType shape, Transform parent, Vector3 size, Material material) { GameObject g = GameObject.CreatePrimitive(shape); g.name = name; Destroy(g.GetComponent<Collider>()); g.transform.SetParent(parent, false); g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = material; return g; }

        // Worn: three turns of thin steel round the waist, on top of the clothes, following their shape.
        const int Around = 40;
        static Mesh Coil(float[] waist)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int turn = 0; turn < 3; turn++) for (int i = 0; i <= Around; i++) { float a = i * Mathf.PI * 2f / Around, r = waist[i % Around] + 0.004f + turn * 0.002f, y = (turn - 1) * 0.017f; foreach (float h in new[] { -0.0075f, 0.0075f }) v.Add(new Vector3(Mathf.Cos(a) * r, y + h, Mathf.Sin(a) * r)); if (i < Around) { int o = v.Count - 2; t.AddRange(new[] { o, o + 1, o + 2, o + 1, o + 3, o + 2 }); } }
            int n = v.Count; for (int i = 0; i < n; i++) v.Add(v[i]); int c = t.Count; for (int i = 0; i < c; i += 3) t.AddRange(new[] { t[i] + n, t[i + 2] + n, t[i + 1] + n }); var m = new Mesh { name = "Urumi coil" }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }

        // How far the clothes stand out from the middle of the waist, all the way round, at the height of the belt. Sleeves are not counted.
        float[] Waist()
        {
            var r = new float[Around]; var animator = _body.GetComponent<Animator>(); var arms = new List<Transform> { animator.GetBoneTransform(HumanBodyBones.LeftUpperArm), animator.GetBoneTransform(HumanBodyBones.RightUpperArm) };
            foreach (SkinnedMeshRenderer skin in _body.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!skin.sharedMesh || !skin.sharedMesh.isReadable) continue; var now = new Mesh(); skin.BakeMesh(now, true); Vector3[] v = now.vertices; BoneWeight[] w = skin.sharedMesh.boneWeights; Transform[] bones = skin.bones; var sleeve = new bool[bones.Length]; for (int i = 0; i < bones.Length; i++) sleeve[i] = bones[i] && arms.Exists(a => bones[i] == a || bones[i].IsChildOf(a)); Matrix4x4 to = _belt.transform.worldToLocalMatrix * skin.transform.localToWorldMatrix;
                for (int i = 0; i < v.Length; i++) { if (i < w.Length && sleeve[w[i].boneIndex0]) continue; Vector3 p = to.MultiplyPoint3x4(v[i]); if (Mathf.Abs(p.y) > 0.04f) continue; float d = new Vector2(p.x, p.z).magnitude; if (d > 0.27f) continue; int k = Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(p.z, p.x), Mathf.PI * 2f) / (Mathf.PI * 2f) * Around) % Around; r[k] = Mathf.Max(r[k], d); }
                Destroy(now);
            }
            for (int pass = 0; pass < Around && System.Array.Exists(r, x => x <= 0f); pass++) { var n = (float[])r.Clone(); for (int i = 0; i < Around; i++) if (r[i] <= 0f) n[i] = Mathf.Max(r[(i + 1) % Around], r[(i + Around - 1) % Around]); r = n; }
            if (r[0] <= 0f) return null;
            // Steel spans the hollows between folds: a pulled-tight band, never inside the cloth.
            var tight = new float[Around]; for (int i = 0; i < Around; i++) for (int k = -1; k <= 1; k++) tight[i] = Mathf.Max(tight[i], r[(i + k + Around) % Around]); return tight;
        }

        // The belt sits a hand above the hip joint and leans with the trunk, whatever way the bones' own axes point.
        void Fasten()
        {
            Vector3 up = (_spine.position - _hips.position).normalized, ahead = Vector3.ProjectOnPlane(_body.transform.forward, up).normalized; _belt.transform.SetPositionAndRotation(_hips.position + up * 0.06f, Quaternion.LookRotation(ahead, up));
            // Measured once, the first time he stands on his own feet.
            if (_fitted || _player.Current != PlayerSession.Mode.OnFoot || (_standing += Time.deltaTime) < 0.4f) return; float[] waist = Waist(); if (waist == null) return; _belt.GetComponent<MeshFilter>().sharedMesh = Coil(waist); _fitted = true;
        }
        bool _fitted; float _standing;

        void Show(bool drawn) { Drawn = drawn; _look.Show(drawn); _hilt.SetActive(drawn); _belt.SetActive(!drawn); Striking = -1; _next = 0; _much = 0f; _begun = false; Turn = Lift = 0f; }

        /// <summary>Takes it from the waist, or puts it back.</summary>
        public void Draw(bool drawn) { if (drawn == Drawn) return; Show(drawn); EffectSounds.Play("Steel", _hand.position, 0.55f, 2f); }

        void Update()
        {
            bool free = _player && _player.Current == PlayerSession.Mode.OnFoot && !Core.GameState.MenuOpen && _walker.enabled && Time.timeScale > 0f;
            if (!free || _walker.Now is Doing.Swimming or Doing.Climbing or Doing.Pushing) { if (Drawn && !(_player && _player.Current == PlayerSession.Mode.OnFoot)) Show(false); Striking = -1; Turn = Lift = 0f; return; }
            if (_controls.Weapon.WasPressedThisFrame()) Draw(!Drawn); if (!Drawn) return;
            bool asked = _controls.Strike.WasPressedThisFrame(), down = _controls.Strike.IsPressed(); _held = down ? _held + Time.deltaTime : 0f; _since += Time.deltaTime; if (_since > ChainWithin && Striking < 0) _next = 0;
            if (Striking < 0) { if (asked) Begin(_next); else return; }
            _time += Time.deltaTime; if (Striking == Whirling) { if (!down) { Striking = -1; _next = 0; } else if (asked) { } return; }
            float lasts = UrumiForm.Lasts[Striking]; if (asked && _time > lasts * 0.25f) _again = true; if (_time < lasts) return;
            bool on = _held > HeldFor; Striking = -1; _since = 0f; Turn = 0f; if (_again) Begin(_next); else if (on) Begin(Whirling);
        }

        void Begin(int which) { Striking = which; _next = which == Whirling ? 0 : (which + 1) % 3; _time = 0f; _again = false; _from = _pose; _from.Turn = 0f; _cutAt.Clear(); }

        void LateUpdate()
        {
            if (!_hand) return; if (!Drawn) { if (_belt.activeSelf) Fasten(); return; } float dt = Mathf.Min(Time.deltaTime, 0.05f); if (dt <= 0f) return; bool acts = Striking >= 0;
            if (acts) { UrumiForm.Pose p = Striking == Whirling ? UrumiForm.Whirl(_time * UrumiForm.Best.Rate) : UrumiForm.Stroke(Striking, _time); _pose = UrumiForm.Pose.Blend(_from, p, Mathf.SmoothStep(0f, 1f, _time / 0.12f)); } else _pose.Lift = 0f;
            Turn = acts ? _pose.Turn : 0f; Lift = acts ? _pose.Lift : 0f; _much = Mathf.MoveTowards(_much, acts ? 1f : 0f, dt / (acts ? 0.10f : 0.45f));
            SteelRibbon.Grip grip = _rig.Pose(_pose, Mathf.SmoothStep(0f, 1f, _much), dt); if (!_begun) { _blade.Posts.Clear(); _rig.Own(_blade.Posts); for (int i = 0; i < SteelRibbon.Nodes; i++) _blade.Ground[i] = _walker.transform.position.y; _blade.Begin(grip); _begun = true; }
            _hilt.transform.SetPositionAndRotation(grip.At - grip.Way * 0.06f, Quaternion.LookRotation(grip.Edge, grip.Way));
            _blade.Posts.Clear(); _rig.Own(_blade.Posts); People(acts); Floor(); for (int i = 0; i < SteelRibbon.Nodes; i++) _before[i] = _blade.At[i];
            _blade.Move(grip, dt, before => _look.Remember(_blade, Time.time, before)); foreach (SteelRibbon.Hit hit in _blade.Hits) Bite(_near[hit.Man], hit); Clash(); Sing();
            Camera eye = Camera.main; Light sun = RenderSettings.sun; Color light = sun ? Color.Lerp(RenderSettings.ambientLight, sun.color, 0.6f) * Mathf.Clamp(sun.intensity, 0.15f, 1f) : Color.gray; _look.Draw(_blade, eye ? eye.transform.position : transform.position, light);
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
