using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Combat
{
    /// <summary>
    /// The swordsman's body from the hips up: turns the trunk, takes the hand where <see cref="UrumiForm"/> wants it with a bent elbow, and turns the wrist so that the grip points
    /// the way the blade is to go, as far as a wrist can. Works on top of whatever the animation has done this frame. Also says where his own limbs are, for the blade to slide off.
    /// </summary>
    public sealed class UrumiRig
    {
        readonly Transform _body, _hips, _neck, _head, _upper, _lower, _hand, _index, _middle, _little; readonly Transform[] _spine; readonly Transform[] _posts; readonly Dictionary<int, (Vector3 a, Vector3 b)> _before = new Dictionary<int, (Vector3, Vector3)>(); Vector3 _edge, _lastWay;

        public Transform Hand => _hand; public Transform Hips => _hips; public Transform Neck => _neck;

        public UrumiRig(Animator a, Transform body)
        {
            _body = body; Transform B(HumanBodyBones b) => a.GetBoneTransform(b); _hips = B(HumanBodyBones.Hips); _neck = B(HumanBodyBones.Neck); _head = B(HumanBodyBones.Head); _upper = B(HumanBodyBones.RightUpperArm); _lower = B(HumanBodyBones.RightLowerArm); _hand = B(HumanBodyBones.RightHand); _index = B(HumanBodyBones.RightIndexProximal); _middle = B(HumanBodyBones.RightMiddleProximal); _little = B(HumanBodyBones.RightLittleProximal);
            var s = new List<Transform>(); foreach (HumanBodyBones b in new[] { HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest }) if (B(b)) s.Add(B(b)); _spine = s.ToArray();
            _posts = new[] { _hips, _neck, _head, null, B(HumanBodyBones.LeftUpperLeg), B(HumanBodyBones.LeftFoot), B(HumanBodyBones.RightUpperLeg), B(HumanBodyBones.RightFoot), B(HumanBodyBones.LeftUpperArm), B(HumanBodyBones.LeftHand) };
        }

        /// <summary>Which way the blade points out of the hand as the animation has it: across the palm, forwards and clear of his legs.</summary>
        Vector3 Carried() { Vector3 fore = (_hand.position - _lower.position).normalized, thumb = Thumbwards(); return (Vector3.Slerp(thumb, fore, 0.35f) + _body.right * 0.55f).normalized; }
        Vector3 Thumbwards() => _index && _little ? (_index.position - _little.position).normalized : _body.forward;
        Vector3 Along() => ((_middle ? _middle.position : _hand.position + (_hand.position - _lower.position)) - _hand.position).normalized;

        /// <summary>Poses him; <paramref name="much"/> 0 leaves the animation alone, 1 is all the form's. Returns the grip for the blade.</summary>
        public SteelRibbon.Grip Pose(UrumiForm.Pose pose, float much, float seconds)
        {
            Quaternion facing = Quaternion.Euler(0f, _body.eulerAngles.y, 0f); foreach (Transform s in _spine) s.rotation = Quaternion.AngleAxis(pose.Twist * much / _spine.Length, _body.up) * s.rotation;
            Vector3 way = Carried(), fore;
            if (much > 0.001f)
            {
                float reach = Vector3.Distance(_upper.position, _lower.position) + Vector3.Distance(_lower.position, _hand.position); Vector3 want = _upper.position + facing * Vector3.ClampMagnitude(pose.Hand, reach * 0.985f), at = Vector3.Lerp(_hand.position, want, much);
                Vector3 out_ = pose.Hand.x < 0f ? new Vector3(0.75f, -0.75f, 0.35f) : new Vector3(0.55f, -0.8f, -0.45f); Reach(at, facing * out_); fore = (_hand.position - _lower.position).normalized;
                Vector3 go = Vector3.Slerp(way, facing * pose.Way, much).normalized; float open = Vector3.Angle(fore, go); if (open < 28f || open > 128f) { Vector3 axis = Vector3.Cross(fore, go); if (axis.sqrMagnitude < 1e-5f) axis = Vector3.Cross(fore, _body.up); go = Quaternion.AngleAxis(Mathf.Clamp(open, 28f, 128f), axis.normalized) * fore; } way = go;
                Vector3 along = Along(), thumb = Vector3.ProjectOnPlane(Thumbwards(), along).normalized, toThumb = Vector3.Slerp(thumb, go, much), toAlong = Vector3.ProjectOnPlane(fore, toThumb); if (toAlong.sqrMagnitude > 1e-4f && thumb.sqrMagnitude > 0.1f) _hand.rotation = Quaternion.LookRotation(toAlong.normalized, toThumb) * Quaternion.Inverse(Quaternion.LookRotation(Vector3.ProjectOnPlane(along, thumb).normalized, thumb)) * _hand.rotation;
            }
            fore = (_hand.position - _lower.position).normalized; Vector3 fist = _hand.position + Along() * 0.075f;
            // The edge leads: it faces the way the grip is turning, and at rest the way the knuckles do.
            Vector3 turning = seconds > 0f && _lastWay != Vector3.zero ? Vector3.ProjectOnPlane(way - _lastWay, way) / seconds : Vector3.zero; _lastWay = way; float fast = Mathf.InverseLerp(1.5f, 6f, turning.magnitude); Vector3 edge = Vector3.Lerp(Vector3.ProjectOnPlane(fore, way).normalized, turning.normalized, fast); if (_edge == Vector3.zero) _edge = edge; if (Vector3.Dot(edge, _edge) < 0f) edge = -edge; _edge = Vector3.ProjectOnPlane(Vector3.Slerp(_edge, edge, 1f - Mathf.Exp(-14f * seconds)), way).normalized;
            return new SteelRibbon.Grip { At = fist + way * 0.065f, Way = way, Edge = _edge };
        }

        void Reach(Vector3 to, Vector3 elbow)
        {
            Vector3 a = _upper.position; float l1 = Vector3.Distance(a, _lower.position), l2 = Vector3.Distance(_lower.position, _hand.position), d = Mathf.Clamp(Vector3.Distance(a, to), 0.12f, (l1 + l2) * 0.995f); Vector3 dir = (to - a).normalized, bend = Vector3.ProjectOnPlane(elbow, dir).normalized; float x = (l1 * l1 - l2 * l2 + d * d) / (2f * d), y = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - x * x)); Vector3 joint = a + dir * x + bend * y;
            _upper.rotation = Quaternion.FromToRotation(_lower.position - a, joint - a) * _upper.rotation; _lower.rotation = Quaternion.FromToRotation(_hand.position - _lower.position, a + dir * d - _lower.position) * _lower.rotation;
        }

        /// <summary>His own trunk, head, legs and left arm, moving from where they were last frame.</summary>
        public void Own(List<SteelRibbon.Post> into)
        {
            void Add(int key, Vector3 a, Vector3 b, float r) { if (!_before.TryGetValue(key, out var was)) was = (a, b); into.Add(new SteelRibbon.Post { A = a, B = b, A0 = was.a, B0 = was.b, Radius = r, Man = -1 }); _before[key] = (a, b); }
            Add(0, _hips.position, _neck.position - _body.up * 0.12f, 0.155f); Add(1, _neck.position, _head.position + _body.up * 0.12f, 0.115f); for (int i = 4; i < 10; i += 2) if (_posts[i] && _posts[i + 1]) Add(i, _posts[i].position, _posts[i + 1].position, i == 8 ? 0.05f : 0.08f);
        }
    }

    /// <summary>
    /// Draws the blade: a strip with two bevels, bright where it catches the sun, and behind a fast stroke the sheet of light a blade leaves in the eye. A blade that crosses half a
    /// metre between two pictures would otherwise be seen jumping.
    /// </summary>
    public sealed class BladeLook
    {
        const int Across = 4, Trail = 24; const float Lingers = 0.024f; readonly Mesh _blade = new Mesh { name = "Urumi blade" }, _sheet = new Mesh { name = "Urumi sheen" }; readonly Vector3[] _v = new Vector3[SteelRibbon.Nodes * Across], _n = new Vector3[SteelRibbon.Nodes * Across];
        readonly Vector3[,] _past = new Vector3[Trail, SteelRibbon.Nodes]; readonly float[,] _speed = new float[Trail, SteelRibbon.Nodes]; readonly float[] _when = new float[Trail]; int _next, _count; float _now; readonly Vector3[] _sv = new Vector3[Trail * SteelRibbon.Nodes]; readonly Color[] _sc = new Color[Trail * SteelRibbon.Nodes]; public readonly GameObject Blade, Sheen;

        public BladeLook(Material steel, Material sheen)
        {
            _blade.MarkDynamic(); _sheet.MarkDynamic(); var t = new List<int>(); for (int i = 0; i + 1 < SteelRibbon.Nodes; i++) for (int k = 0; k < Across; k++) { int a = i * Across + k, b = i * Across + (k + 1) % Across; t.AddRange(new[] { a, b, a + Across, b, b + Across, a + Across }); } _blade.vertices = _v; _blade.uv = new Vector2[_v.Length]; _blade.SetTriangles(t, 0);
            t.Clear(); for (int s = 0; s + 1 < Trail; s++) for (int i = 0; i + 1 < SteelRibbon.Nodes; i++) { int a = s * SteelRibbon.Nodes + i; t.AddRange(new[] { a, a + 1, a + SteelRibbon.Nodes, a + 1, a + SteelRibbon.Nodes + 1, a + SteelRibbon.Nodes }); } _sheet.vertices = _sv; var uv = new Vector2[_sv.Length]; for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(0.5f, 0.5f); _sheet.uv = uv; _sheet.colors = _sc; _sheet.SetTriangles(t, 0);
            Blade = Thing("Urumi", _blade, steel); Sheen = Thing("Urumi Sheen", _sheet, sheen); Sheen.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        static GameObject Thing(string name, Mesh mesh, Material m) { var go = new GameObject(name); go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = m; return go; }
        public void Show(bool on) { Blade.SetActive(on); Sheen.SetActive(on); _count = 0; }

        /// <summary>Remembers where the blade is, <paramref name="before"/> seconds before the picture that comes next.</summary>
        public void Remember(SteelRibbon blade, float now, float before) { _when[_next] = now - before; for (int i = 0; i < SteelRibbon.Nodes; i++) { _past[_next, i] = blade.At[i]; _speed[_next, i] = blade.Velocity[i].magnitude; } _next = (_next + 1) % Trail; _count = Mathf.Min(_count + 1, Trail); _now = now; }

        public void Draw(SteelRibbon blade, Vector3 eye, Color light)
        {
            for (int i = 0; i < SteelRibbon.Nodes; i++)
            {
                Vector3 p = blade.At[i], along = (blade.At[Mathf.Min(i + 1, SteelRibbon.Nodes - 1)] - blade.At[Mathf.Max(i - 1, 0)]).normalized, edge = blade.Edge[i], flat = Vector3.Cross(edge, along).normalized; float left = (SteelRibbon.Nodes - 1 - i) / 3f, w = SteelRibbon.Width * 0.5f * Mathf.Clamp01(left + 0.12f), thick = Mathf.Max(0.0008f, (p - eye).magnitude * 0.0005f) * Mathf.Clamp01(left + 0.2f); int o = i * Across;          // never thinner than a pixel can show
                _v[o] = p - edge * w; _v[o + 1] = p + flat * thick; _v[o + 2] = p + edge * w; _v[o + 3] = p - flat * thick; _n[o] = -edge; _n[o + 1] = flat; _n[o + 2] = edge; _n[o + 3] = -flat;
            }
            _blade.vertices = _v; _blade.normals = _n; _blade.RecalculateBounds();
            for (int s = 0; s < Trail; s++)
            {
                int k = s < _count ? (_next - 1 - s + Trail * 2) % Trail : (_next - _count + Trail * 2) % Trail; float age = _count == 0 ? 9f : (_now - _when[k]) / Lingers; for (int i = 0; i < SteelRibbon.Nodes; i++) { int o = s * SteelRibbon.Nodes + i; _sv[o] = _count == 0 ? blade.At[i] : _past[k, i]; float a = Mathf.Clamp01(1f - age) * Mathf.InverseLerp(5f, 22f, _count == 0 ? 0f : _speed[k, i]) ; _sc[o] = new Color(light.r, light.g, light.b, a * a * 0.11f * (0.35f + 0.65f * i / SteelRibbon.Nodes)); }
            }
            _sheet.vertices = _sv; _sheet.colors = _sc; _sheet.RecalculateBounds();
        }
        public void Destroy() { if (Blade) Object.Destroy(Blade); if (Sheen) Object.Destroy(Sheen); }
    }
}
