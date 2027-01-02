using OpenWorld.Rules.People;
using OpenWorld.World;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OpenWorld.People
{
    /// <summary>
    /// What everybody in these hills has with him from June to November, as it is seen: raised and then opened, folded and then lowered, carried by its middle,
    /// or standing before his knees in a vehicle. The clip under it goes on walking. Added by <see cref="Person"/> to whoever is out in the rain; what it is to
    /// be is a rule (Rules/People/UmbrellaHabit).
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed partial class Umbrella : MonoBehaviour
    {
        const float FarFrom = 22f; // metres: from here on no rib can be told
        const float Sways = 2.2f; // degrees, in the wind
        const float GrownUp = 0.957f; // Unity's size of the man the movements are from
        const float FoldedCloth = 0.02f; // as thick as it is where he holds it, folded
        const float SoleUnderTheAnkle = 0.085f;

        UmbrellaShape _kind;
        Animator _animator;
        Person _he;
        HandGrip _grip;
        Transform _whole;
        MeshRenderer _handle;
        Transform _steel;
        MeshRenderer _roof;
        MeshFilter _roofShape;
        Material[] _near;
        Material[] _far;
        Transform _hand;
        Transform _foot;
        UmbrellaIs _is;
        float _size;
        readonly UmbrellaMotion _motion = new UmbrellaMotion();
        bool _simple;

        /// <summary>What all of them are made of.</summary>
        [AutoStaticsCleanup]
        public static IUmbrellaCloth From { get; set; }

        /// <summary>How far it is open, 0 to 1.</summary>
        public float Open => _motion.Open;

        /// <summary>Whether it can be seen: in his hand, and he himself is drawn and on his feet.</summary>
        public bool Shown => _whole.gameObject.activeSelf;

        /// <summary>Up, folded in his hand, or away.</summary>
        public void Be(UmbrellaIs now) => _is = now;

        void Awake()
        {
            _animator = GetComponent<Animator>();
            _he = GetComponent<Person>();
            _hand = _animator.GetBoneTransform(HumanBodyBones.RightHand);
            _foot = _animator.GetBoneTransform(HumanBodyBones.RightFoot);
            _size = _animator.humanScale / GrownUp;
            _grip = new HandGrip(_animator, true);
            _kind = UmbrellaHabit.HasTheLongOne(_he.Voice, _he.IsOld, _he.IsWoman || _he.IsChild)
                ? UmbrellaShape.Long
                : UmbrellaShape.Short;
            _whole = new GameObject("Umbrella").transform;
            _whole.SetParent(transform, false);
            _whole.localScale = Vector3.one * Mathf.Lerp(1f, _size, 0.7f); // a child has a child's
            IUmbrellaCloth has = From;
            Material cloth = has?.Cloth(name.GetHashCode() ^ GetEntityId().GetHashCode(), _he.IsChild);
            _near = new[] { cloth, has?.Steel };
            _far = new[] { cloth };
            _roof = Part("Cloth", _kind.Roof, _near);
            _roofShape = _roof.GetComponent<MeshFilter>();
            _steel = Part("Steel", _kind.Steel, has?.Steel).transform;
            _handle = Part("Handle", _kind.Handle, has?.Handle);
            _whole.gameObject.SetActive(false);
        }

        void OnAnimatorIK(int layer)
        {
            if (_motion.Raised <= 0f)
            {
                return;
            }

            float much = Mathf.SmoothStep(0f, 1f, _motion.Raised);
            _animator.SetIKPositionWeight(AvatarIKGoal.RightHand, much);
            _animator.SetIKPosition(AvatarIKGoal.RightHand, transform.TransformPoint(new Vector3(0.17f, 1.17f, 0.24f) * _size));
            _animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, much * 0.7f);
            _animator.SetIKHintPosition(AvatarIKHint.RightElbow, transform.TransformPoint(new Vector3(0.42f, 0.95f, -0.05f) * _size));
        }

        void LateUpdate()
        {
            _motion.Step(Time.deltaTime, _is, _he.Seated);
            bool there = _motion.Held && _hand && _he.Shown && !_he.Down && !_he.Dead;
            if (Shown != there)
            {
                _whole.gameObject.SetActive(there);
            }

            if (!there)
            {
                return;
            }

            Simplify(InView.Away(transform.position));
            Hold();
        }

        void Hold()
        {
            _grip.Turn(transform.TransformDirection(new Vector3(-0.8f, 0.1f, 0.6f)), Vector3.up, _motion.Raised, 80f);
            _grip.HoldOnTo(Mathf.Lerp(FoldedCloth, UmbrellaShape.Grip, _motion.Raised), 1f);
            Vector3 palm = _grip.InTheFist;
            // Leaning a little back over the shoulder, so that it covers head and back.
            float gust = (Mathf.PerlinNoise(Time.time * 1.7f, _he.Voice * 3.1f) - 0.5f) * 2f * Sways;
            Quaternion over = transform.rotation * Quaternion.Euler(-9f + gust, 0f, 7f + gust * 0.6f);
            Quaternion low = Lowered();
            Quaternion lies = Quaternion.Slerp(low, over, Mathf.SmoothStep(0f, 1f, _motion.Raised));
            Vector3 at = palm + lies * Vector3.down * (Mathf.Lerp(_kind.HeldAt, _kind.HandOn, _motion.Raised) * _whole.localScale.y);
            if (_he.Seated)
            {
                float floor = _foot.position.y - SoleUnderTheAnkle;
                at = new Vector3(palm.x, Mathf.Max(floor + _kind.Folded * _whole.localScale.y, palm.y), palm.z);
            }

            _whole.SetPositionAndRotation(at, lies);
            float open = Mathf.SmoothStep(0f, 1f, Open);
            _roof.transform.localPosition = Vector3.up * (_kind.Shaft * _kind.Slid(open));
            _roof.transform.localScale = _kind.Spread(open);
            _steel.localScale = new Vector3(1f, _kind.Slid(open), 1f);
        }

        // Folded: beside his leg with the tip forward and down; in a vehicle on its tip before his knees.
        Quaternion Lowered()
        {
            Vector3 tip = _he.Seated ? Vector3.down : _grip.ThumbSide + Vector3.down * 0.3f;
            return Quaternion.LookRotation(transform.right, tip);
        }

        // Somebody so far off has a cloth of a few dozen triangles and no ribs.
        void Simplify(float away)
        {
            _roof.shadowCastingMode = Attention.CastsAShadow(away)
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
            bool simple = away > FarFrom;
            if (simple == _simple)
            {
                return;
            }

            _simple = simple;
            _handle.enabled = !simple;
            _roofShape.sharedMesh = simple ? _kind.FarOff : _kind.Roof;
            _roof.sharedMaterials = simple ? _far : _near;
        }

        MeshRenderer Part(string part, Mesh mesh, params Material[] materials)
        {
            var go = new GameObject(part);
            go.transform.SetParent(_whole, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var seen = go.AddComponent<MeshRenderer>();
            seen.sharedMaterials = materials;
            return seen;
        }

        void OnDestroy()
        {
            if (_whole)
            {
                Destroy(_whole.gameObject);
            }
        }
    }
}
