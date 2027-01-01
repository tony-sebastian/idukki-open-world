using Idukki.World;
using UnityEngine;

namespace Idukki.People
{
    /// <summary>
    /// What everybody in these hills has with him from June to November. Put up when it rains, taken down when it stops. The right hand holds it before the
    /// chest; the clip under it goes on walking. Added by <see cref="Person"/> to whoever is out in the rain.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class Umbrella : MonoBehaviour
    {
        const float OpensIn = 0.7f;

        Animator _animator;
        HandGrip _grip;
        Transform _whole;
        Transform _cloth;
        Transform _hand;
        bool _wanted;

        /// <summary>How far it is open, 0 to 1.</summary>
        public float Open { get; private set; }

        Vector3 Palm => _hand.position + (_hand.childCount > 0 ? (_hand.GetChild(0).position - _hand.position) * 0.7f : Vector3.zero);

        public void Want(bool up) => _wanted = up;

        void Awake()
        {
            _animator = GetComponent<Animator>();
            _hand = _animator.GetBoneTransform(HumanBodyBones.RightHand);
            _grip = new HandGrip(_animator, true);
            _whole = new GameObject("Umbrella").transform;
            _whole.SetParent(transform, false);
            Passersby has = Passersby.Instance;
            Material cloth = has ? has.Cloth(name.GetHashCode() ^ GetEntityId().GetHashCode()) : null;
            _cloth = Part("Cloth", UmbrellaShape.Roof, cloth, has ? has.Steel : null);
            Part("Stick", UmbrellaShape.Stick, has ? has.Steel : null, has ? has.Handle : null);
            _whole.gameObject.SetActive(false);
        }

        void OnAnimatorIK(int layer)
        {
            if (Open <= 0f)
            {
                return;
            }

            float much = Mathf.SmoothStep(0f, 1f, Open);
            _animator.SetIKPositionWeight(AvatarIKGoal.RightHand, much);
            _animator.SetIKPosition(AvatarIKGoal.RightHand, transform.TransformPoint(new Vector3(0.17f, 1.17f, 0.24f)));
            _animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, much * 0.7f);
            _animator.SetIKHintPosition(AvatarIKHint.RightElbow, transform.TransformPoint(new Vector3(0.42f, 0.95f, -0.05f)));
        }

        void LateUpdate()
        {
            Open = Mathf.MoveTowards(Open, _wanted ? 1f : 0f, Time.deltaTime / OpensIn);
            bool there = Open > 0f;
            if (_whole.gameObject.activeSelf != there)
            {
                _whole.gameObject.SetActive(there);
            }

            if (there && _hand)
            {
                Hold();
            }
        }

        // Leaning a little back over the shoulder, so that it covers head and back.
        void Hold()
        {
            _grip.Turn(transform.TransformDirection(new Vector3(-0.8f, 0.1f, 0.6f)), Vector3.up, Open, 80f);
            _grip.Close(Open);
            Quaternion lean = transform.rotation * Quaternion.Euler(-9f, 0f, 7f);
            _whole.SetPositionAndRotation(Palm + lean * Vector3.down * 0.05f, lean);
            float wide = Mathf.Lerp(0.12f, 1f, Mathf.SmoothStep(0f, 1f, Open));
            _cloth.localPosition = Vector3.up * UmbrellaShape.Shaft;
            _cloth.localScale = new Vector3(wide, Mathf.Lerp(3.2f, 1f, wide), wide);
        }

        Transform Part(string part, Mesh mesh, params Material[] materials)
        {
            var go = new GameObject(part);
            go.transform.SetParent(_whole, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = materials;
            return go.transform;
        }
    }
}
