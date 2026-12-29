using Idukki.World;
using UnityEngine;

namespace Idukki.People
{
    /// <summary>
    /// What everybody in these hills has with him from June to November. Put up when it rains, taken down when it stops. The right hand holds it before the chest; the clip under it goes on walking.
    /// Added by <see cref="Person"/> to whoever is out in the rain.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class Umbrella : MonoBehaviour
    {
        const int Ribs = 8; const float Radius = 0.52f, Shaft = 0.78f; static Mesh _roof, _stick;
        Animator _animator; Transform _whole, _cloth, _hand; float _up; bool _wanted; HandGrip _grip;

        /// <summary>How far it is open, 0 to 1.</summary>
        public float Open => _up;
        public void Want(bool up) => _wanted = up;

        void Awake()
        {
            _animator = GetComponent<Animator>(); _hand = _animator.GetBoneTransform(HumanBodyBones.RightHand); _grip = new HandGrip(_animator, true); if (!_roof) Make();
            Material cloth = Passersby.Instance ? Passersby.Instance.Cloth(name.GetHashCode() ^ GetEntityId().GetHashCode()) : null; _whole = new GameObject("Umbrella").transform; _whole.SetParent(transform, false);
            _cloth = Part("Cloth", _roof, cloth); Part("Stick", _stick, cloth); _whole.gameObject.SetActive(false);
        }

        Transform Part(string name, Mesh mesh, Material m) { var go = new GameObject(name); go.transform.SetParent(_whole, false); go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = m; return go.transform; }

        void OnAnimatorIK(int layer)
        {
            if (_up <= 0f) return; float w = Mathf.SmoothStep(0f, 1f, _up); Vector3 hold = transform.TransformPoint(new Vector3(0.17f, 1.17f, 0.24f)); _animator.SetIKPositionWeight(AvatarIKGoal.RightHand, w); _animator.SetIKPosition(AvatarIKGoal.RightHand, hold); _animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, w * 0.7f); _animator.SetIKHintPosition(AvatarIKHint.RightElbow, transform.TransformPoint(new Vector3(0.42f, 0.95f, -0.05f)));
        }

        void LateUpdate()
        {
            _up = Mathf.MoveTowards(_up, _wanted ? 1f : 0f, Time.deltaTime / 0.7f); bool there = _up > 0f; if (_whole.gameObject.activeSelf != there) _whole.gameObject.SetActive(there); if (!there || !_hand) return;
            // Leaning a little back over the shoulder, so that it covers head and back.
            _grip.Turn(transform.TransformDirection(new Vector3(-0.8f, 0.1f, 0.6f)), Vector3.up, _up, 80f); _grip.Close(_up); Vector3 palm = _hand.position + (_hand.childCount > 0 ? (_hand.GetChild(0).position - _hand.position) * 0.7f : Vector3.zero); Quaternion lean = transform.rotation * Quaternion.Euler(-9f, 0f, 7f);
            _whole.SetPositionAndRotation(palm + lean * Vector3.down * 0.05f, lean); float wide = Mathf.Lerp(0.12f, 1f, Mathf.SmoothStep(0f, 1f, _up)); _cloth.localPosition = Vector3.up * Shaft; _cloth.localScale = new Vector3(wide, Mathf.Lerp(3.2f, 1f, wide), wide);
        }

        // Eight panels, drawn tight between the ribs and scalloped at the rim; seen from above and from below.
        static void Make()
        {
            const int Rings = 5, Steps = Ribs * 4; var v = new Vector3[(Rings + 1) * (Steps + 1) * 2]; var tri = new System.Collections.Generic.List<int>(); int half = v.Length / 2;
            for (int r = 0; r <= Rings; r++) for (int s = 0; s <= Steps; s++)
            {
                float t = r / (float)Rings, a = s / (float)Steps * Mathf.PI * 2f, between = 1f - Mathf.Abs((s % 4) / 4f * 2f - 1f); if (s % 4 == 0) between = 0f; float out_ = Radius * t * (1f - 0.10f * between * t), y = -0.20f * t * t - 0.035f * between * t; v[r * (Steps + 1) + s] = v[half + r * (Steps + 1) + s] = new Vector3(Mathf.Cos(a) * out_, y, Mathf.Sin(a) * out_);
                if (r == Rings || s == Steps) continue; int i = r * (Steps + 1) + s, j = i + Steps + 1; tri.AddRange(new[] { i, i + 1, j, i + 1, j + 1, j }); tri.AddRange(new[] { half + i, half + j, half + i + 1, half + i + 1, half + j, half + j + 1 });
            }
            _roof = new Mesh { name = "Umbrella Cloth", hideFlags = HideFlags.HideAndDontSave, vertices = v, triangles = tri.ToArray() }; _roof.RecalculateNormals(); _roof.RecalculateBounds();
            var p = new Vector3[12]; var q = new System.Collections.Generic.List<int>(); for (int k = 0; k < 6; k++) { float a = k * Mathf.PI / 3f; p[k] = new Vector3(Mathf.Cos(a) * 0.006f, -0.06f, Mathf.Sin(a) * 0.006f); p[k + 6] = p[k] + Vector3.up * (Shaft + 0.10f); int n = (k + 1) % 6; q.AddRange(new[] { k, k + 6, n, n, k + 6, n + 6 }); }
            _stick = new Mesh { name = "Umbrella Stick", hideFlags = HideFlags.HideAndDontSave, vertices = p, triangles = q.ToArray() }; _stick.RecalculateNormals(); _stick.RecalculateBounds();
        }
    }
}
