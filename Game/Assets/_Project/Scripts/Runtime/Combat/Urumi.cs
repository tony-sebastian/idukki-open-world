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
    /// The urumi, the flexible sword of kalaripayattu: four thin steel blades from one grip, worn round the waist like a belt. Drawn and put away with one key; each
    /// stroke follows on the last if it comes in time: across, back across, and a full turn that reaches all round and takes heads. The blades are ropes that
    /// remember their spring: gravity, the hand and their own stiffness move them. What they do to people is <see cref="Person.Struck"/>.
    /// </summary>
    [DefaultExecutionOrder(60)]          // after the body has been posed for the frame
    public sealed class Urumi : MonoBehaviour
    {
        const int Blades = 4, Nodes = 15; const float Length = 1.55f, Reach = 2.25f, Width = 0.021f, ChainWithin = 0.55f;

        /// <summary>One stroke: its clip, how long it takes, when in it the blades bite, how far round they reach (degrees either side of straight ahead).</summary>
        readonly struct Stroke { public readonly string Clip; public readonly float Lasts, From, To, Arc, Speed; public readonly bool Beheads; public Stroke(string clip, float lasts, float from, float to, float arc, float speed, bool beheads) { Clip = clip; Lasts = lasts; From = from; To = to; Arc = arc; Speed = speed; Beheads = beheads; } }
        static readonly Stroke[] Strokes = { new Stroke("SlashA", 0.52f, 0.10f, 0.34f, 80f, 0.8f, false), new Stroke("SlashB", 0.58f, 0.12f, 0.38f, 85f, 0.86f, false), new Stroke("SlashC", 1.15f, 0.25f, 0.75f, 180f, 1.7f, true) };

        [SerializeField] PlayerSession _player; [SerializeField] PlayerWalker _walker; [SerializeField] PlayerBody _body; [SerializeField] Material _steel, _grip; [SerializeField] GameObject _bloodPrefab; [SerializeField] Material _stain, _flesh;

        public static Urumi Instance { get; private set; }
        public bool Drawn { get; private set; }
        /// <summary>The stroke being made, 0 to 2, or -1.</summary>
        public int Striking { get; private set; } = -1;
        /// <summary>The clip the body should play now, or null.</summary>
        public string Clip => Striking >= 0 ? Strokes[Striking].Clip : null;
        public float ClipSpeed => Striking >= 0 ? Strokes[Striking].Speed : 1f;
        /// <summary>Somebody was cut: who, and whether it killed him.</summary>
        public static event Action<Person, bool> Cut;
        /// <summary>Where the tips of the blades are. For tests.</summary>
        public float FurthestTip { get { float d = 0f; for (int b = 0; b < Blades; b++) d = Mathf.Max(d, Vector3.Distance(_at[b, Nodes - 1], _hand.position)); return d; } }

        Transform _hand, _hips; Mesh _mesh; MeshRenderer _blades; GameObject _hilt, _belt; readonly Vector3[,] _at = new Vector3[Blades, Nodes], _was = new Vector3[Blades, Nodes]; readonly Vector3[] _v = new Vector3[Blades * Nodes * 2], _n = new Vector3[Blades * Nodes * 2]; float _time, _since = 9f; int _next; bool _again; readonly HashSet<Person> _done = new HashSet<Person>(); GameControls _controls;

        public void Configure(PlayerSession player, PlayerWalker walker, PlayerBody body, Material steel, Material grip, GameObject blood, Material stain, Material flesh) { _player = player; _walker = walker; _body = body; _steel = steel; _grip = grip; _bloodPrefab = blood; _stain = stain; _flesh = flesh; }

        void Awake() { Instance = this; _controls = GameControls.Instance; Gore.Use(_bloodPrefab, _stain, _flesh); }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            var animator = _body.GetComponent<Animator>(); _hand = animator.GetBoneTransform(HumanBodyBones.RightHand); _hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            _mesh = new Mesh { name = "Urumi blades" }; _mesh.MarkDynamic(); var tris = new List<int>(); var uv = new Vector2[_v.Length];
            for (int b = 0; b < Blades; b++) for (int i = 0; i < Nodes; i++) { int o = (b * Nodes + i) * 2; uv[o] = new Vector2(0f, i * 0.25f); uv[o + 1] = new Vector2(1f, i * 0.25f); if (i < Nodes - 1) tris.AddRange(new[] { o, o + 2, o + 1, o + 1, o + 2, o + 3 }); }
            _mesh.vertices = _v; _mesh.uv = uv; _mesh.SetTriangles(tris, 0); var go = new GameObject("Urumi"); go.AddComponent<MeshFilter>().sharedMesh = _mesh; _blades = go.AddComponent<MeshRenderer>(); _blades.sharedMaterial = _steel;
            _hilt = Part("Grip", PrimitiveType.Cylinder, _hand, new Vector3(0.026f, 0.055f, 0.026f), _grip); GameObject guard = Part("Guard", PrimitiveType.Sphere, _hilt.transform, new Vector3(3.6f, 0.35f, 2.6f), _steel); guard.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            _belt = new GameObject("Urumi Belt"); _belt.transform.SetParent(_body.transform, false); _spine = animator.GetBoneTransform(HumanBodyBones.Neck); _belt.AddComponent<MeshFilter>(); _belt.AddComponent<MeshRenderer>().sharedMaterial = _steel; Show(false);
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
        Transform _spine; bool _fitted; float _standing;

        void Show(bool drawn)
        {
            Drawn = drawn; _blades.enabled = drawn; _hilt.SetActive(drawn); _belt.SetActive(!drawn); Striking = -1; _next = 0; if (!drawn) return;
            for (int b = 0; b < Blades; b++) for (int i = 0; i < Nodes; i++) _at[b, i] = _was[b, i] = Hilt() + Vector3.down * (Length * i / (Nodes - 1));
        }

        Vector3 Hilt() => _hilt.transform.position + Out() * 0.06f;
        Vector3 Out() => _hilt.transform.up;

        /// <summary>Takes it from the waist, or puts it back.</summary>
        public void Draw(bool drawn) { if (drawn == Drawn) return; Show(drawn); EffectSounds.Play("Steel", _hand.position, 0.55f, 2f); }

        void Update()
        {
            bool free = _player && _player.Current == PlayerSession.Mode.OnFoot && !Core.GameState.MenuOpen && _walker.enabled && Time.timeScale > 0f;
            if (!free || _walker.Now is Doing.Swimming or Doing.Climbing or Doing.Pushing) { if (Drawn && !(_player && _player.Current == PlayerSession.Mode.OnFoot)) Show(false); Striking = -1; return; }
            if (_controls.Weapon.WasPressedThisFrame()) Draw(!Drawn); if (!Drawn) return;
            bool asked = _controls.Strike.WasPressedThisFrame(); _since += Time.deltaTime; if (_since > ChainWithin && Striking < 0) _next = 0;
            if (Striking < 0) { if (asked) Begin(); return; }
            _time += Time.deltaTime; Stroke s = Strokes[Striking]; if (asked && _time > s.Lasts * 0.3f) _again = true; if (_time >= s.From && _time <= s.To) Bite(s, Mathf.InverseLerp(s.From, s.To, _time)); if (_time < s.Lasts) return;
            Striking = -1; _since = 0f; if (_again) Begin();
        }

        void Begin() { Striking = _next; _next = (_next + 1) % Strokes.Length; _time = 0f; _again = false; _done.Clear(); EffectSounds.Play("Whoosh", _hand.position, Strokes[Striking].Beheads ? 1f : 0.8f, 3f, 0.12f); }

        // The blades sweep from one side to the other: whoever they reach at that moment is cut, once a stroke, if nothing solid stands between.
        void Bite(Stroke s, float swept)
        {
            Vector3 centre = _walker.transform.position + Vector3.up * 1.15f, ahead = _body.transform.forward; bool round = s.Arc >= 180f; float side = Striking == 1 ? -1f : 1f, edge = Mathf.Lerp(-s.Arc, s.Arc, swept) * side;
            for (int i = Person.All.Count - 1; i >= 0; i--)
            {
                Person p = Person.All[i]; if (!p || p.IsChild || p.Dead || _done.Contains(p)) continue; Vector3 to = p.transform.position + Vector3.up * 1.15f - centre; float high = to.y; to.y = 0f; if (to.magnitude > Reach || Mathf.Abs(high) > 1.1f) continue;
                float angle = Vector3.SignedAngle(ahead, to, Vector3.up); if (Mathf.Abs(angle) > s.Arc + 6f || (side > 0f ? angle > edge + 12f : angle < edge - 12f)) continue;
                if (Physics.Raycast(centre, to.normalized, out RaycastHit wall, to.magnitude - 0.3f, ~0, QueryTriggerInteraction.Ignore) && !wall.collider.GetComponentInParent<Person>() && !wall.collider.transform.IsChildOf(_walker.transform)) continue;
                _done.Add(p); Vector3 way = Vector3.Cross(Vector3.up, to.normalized) * side; bool dies = p.Struck(centre, way, s.Beheads); EffectSounds.Play("Cut", p.transform.position + Vector3.up * 1.2f, 1f, 3f, 0.1f); Cut?.Invoke(p, dies);
            }
        }

        void LateUpdate()
        {
            if (!_hand) return; if (!Drawn) { if (_belt.activeSelf) Fasten(); return; }
            // The grip lies across the palm; the blades leave it past the thumb.
            Transform thumb = _hand.childCount > 0 ? _hand.GetChild(0) : null; Vector3 along = (_hand.position - _hand.parent.position).normalized, across = Vector3.ProjectOnPlane(_body.transform.up, along); if (across.sqrMagnitude < 0.01f) across = _body.transform.forward; across = Vector3.Slerp(across.normalized, along, 0.45f).normalized;
            _hilt.transform.position = _hand.position + along * 0.085f; _hilt.transform.rotation = Quaternion.FromToRotation(Vector3.up, across); Vector3 lossy = _hand.lossyScale; _hilt.transform.localScale = new Vector3(0.026f / lossy.x, 0.055f / lossy.y, 0.026f / lossy.z);
            float dt = Mathf.Min(Time.deltaTime, 0.05f); if (dt <= 0f) return; int steps = Mathf.Clamp(Mathf.CeilToInt(dt / 0.008f), 1, 6); float h = dt / steps, link = Length / (Nodes - 1); Vector3 root = Hilt(), way = Out(), right = Vector3.Cross(way, _body.transform.forward).normalized; bool swings = Striking >= 0;
            Vector3 middle = _walker.transform.position + Vector3.up * 1.1f; float ground = _walker.transform.position.y + 0.02f, spring = swings ? 0.10f : 0.0012f;        // stiff enough in a stroke to stand out, soft enough at rest to hang to the ground
            for (int step = 0; step < steps; step++)
                for (int b = 0; b < Blades; b++)
                {
                    Vector3 fan = (way + right * ((b - 1.5f) * 0.10f)).normalized; _at[b, 0] = root; _at[b, 1] = root + fan * link;
                    for (int i = 2; i < Nodes; i++)
                    {
                        Vector3 p = _at[b, i], moved = (p - _was[b, i]) * (swings ? 0.992f : 0.95f); _was[b, i] = p; p += Vector3.ClampMagnitude(moved, 0.30f) + Vector3.down * (9.81f * h * h); if (swings) { Vector3 away = p - middle; away.y *= 0.3f; p += away.normalized * (140f * h * h); }        // a stroke throws them outwards
                        Vector3 straight = _at[b, i - 1] + (_at[b, i - 1] - _at[b, i - 2]); p = Vector3.Lerp(p, straight, spring * (1f - 0.7f * i / Nodes)); p = _at[b, i - 1] + (p - _at[b, i - 1]).normalized * link; if (p.y < ground) p.y = ground; _at[b, i] = p;
                    }
                }
            Vector3 eye = Camera.main ? Camera.main.transform.position : middle + Vector3.back;
            for (int b = 0; b < Blades; b++) for (int i = 0; i < Nodes; i++)
                { Vector3 dir = (_at[b, Mathf.Min(i + 1, Nodes - 1)] - _at[b, Mathf.Max(i - 1, 0)]).normalized, wide = Vector3.Cross(dir, eye - _at[b, i]).normalized * (Width * 0.5f * (i == Nodes - 1 ? 0.25f : 1f)); int o = (b * Nodes + i) * 2; _v[o] = _at[b, i] - wide; _v[o + 1] = _at[b, i] + wide; _n[o] = _n[o + 1] = Vector3.Cross(wide, dir).normalized; }
            _mesh.vertices = _v; _mesh.normals = _n; _mesh.bounds = new Bounds(middle, Vector3.one * 6f);
        }
    }
}
