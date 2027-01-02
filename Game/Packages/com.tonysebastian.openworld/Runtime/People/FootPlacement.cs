using UnityEngine;

namespace OpenWorld.People
{
    /// <summary>
    /// Puts a walking or standing person's feet on the ground that is really there. The movement was captured on a flat floor; on a
    /// slope or a step each foot is raised or lowered to the ground under it, turned to lie along it, and the hips sink enough for the
    /// lower leg to reach. Works for any Humanoid whose controller has its IK pass switched on.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class FootPlacement : MonoBehaviour
    {
        const float Reach = 0.38f;
        const float KneeHeight = 0.5f;
        const float SlopeLimit = 40f;

        /// <summary>Off while seated, swimming or in the air: then the clip has the last word.</summary>
        public bool Planted { get; set; } = true;

        /// <summary>Degrees his feet point further out than in the captured movement (Rules/People/WayOfWalking).</summary>
        public float ToesOut { get; set; }

        /// <summary>How far the hips have been lowered, in metres.</summary>
        public float Sink => -_hips;

        [SerializeField]
        bool _onASeat;

        /// <summary>For somebody sat on a bench: his feet still go to the floor, but his hips stay where the seat has them.</summary>
        public void StayOnTheSeat() => _onASeat = true;

        static readonly RaycastHit[] Hits = new RaycastHit[8];
        Animator _animator;
        float _weight;
        float _hips;
        readonly float[] _offset = new float[2];
        readonly Vector3[] _normal = { Vector3.up, Vector3.up };

        void Awake() => _animator = GetComponent<Animator>();

        void OnAnimatorIK(int layer)
        {
            float dt = Time.deltaTime;
            _weight = Mathf.MoveTowards(_weight, Planted ? 1f : 0f, dt * 5f);
            if (_weight <= 0f)
            {
                _hips = 0f;
                return;
            }
            float ground = transform.position.y;
            float lowest = 0f;
            float ease = 1f - Mathf.Exp(-14f * dt);
            for (int i = 0; i < 2; i++)
            {
                AvatarIKGoal goal = i == 0 ? AvatarIKGoal.LeftFoot : AvatarIKGoal.RightFoot;
                Vector3 foot = _animator.GetIKPosition(goal);
                bool found = Below(foot, ground, out float height, out Vector3 normal);
                _offset[i] = Mathf.Lerp(_offset[i], found ? height - ground : 0f, ease);
                _normal[i] = Vector3.Slerp(_normal[i], found ? normal : Vector3.up, ease);
                foot.y += _offset[i];
                lowest = Mathf.Min(lowest, _offset[i]);
                _animator.SetIKPositionWeight(goal, _weight);
                _animator.SetIKPosition(goal, foot);
                _animator.SetIKRotationWeight(goal, _weight);
                Quaternion outwards = Quaternion.AngleAxis(i == 0 ? -ToesOut : ToesOut, Vector3.up);
                _animator.SetIKRotation(goal, Quaternion.FromToRotation(Vector3.up, _normal[i]) * outwards * _animator.GetIKRotation(goal));
            }
            _hips = Mathf.Lerp(_hips, _onASeat ? 0f : lowest, ease);
            _animator.bodyPosition += Vector3.up * (_hips * _weight);
        }

        // The highest solid ground near foot level under a point; vehicles and people are not ground.
        static bool Below(Vector3 foot, float level, out float height, out Vector3 normal)
        {
            height = level;
            normal = Vector3.up;
            bool found = false;
            int n = Physics.RaycastNonAlloc(
                new Vector3(foot.x, level + KneeHeight, foot.z),
                Vector3.down,
                Hits,
                KneeHeight + Reach,
                ~0,
                QueryTriggerInteraction.Ignore
            );
            for (int i = 0; i < n; i++)
            {
                RaycastHit hit = Hits[i];
                if (
                    hit.collider.attachedRigidbody
                    || hit.collider is CharacterController
                    || Vector3.Angle(hit.normal, Vector3.up) > SlopeLimit
                )
                {
                    continue;
                }

                if (!found || hit.point.y > height)
                {
                    height = hit.point.y;
                    normal = hit.normal;
                    found = true;
                }
            }
            return found;
        }
    }
}
