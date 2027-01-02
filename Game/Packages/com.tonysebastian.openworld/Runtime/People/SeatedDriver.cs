using OpenWorld.Vehicles;
using UnityEngine;

namespace OpenWorld.People
{
    /// <summary>Somebody other than the player at the controls of a vehicle: a body in its driver's seat, a child of the vehicle.</summary>
    [RequireComponent(typeof(Animator))]
    public sealed class SeatedDriver : MonoBehaviour
    {
        readonly SeatedPose _pose = new SeatedPose();
        Animator _animator;
        VehicleController _vehicle;
        VehicleCabin _cabin;
        HandGrip _left;
        HandGrip _right;
        Renderer _seen;

        void Awake()
        {
            _animator = GetComponent<Animator>();
            _vehicle = GetComponentInParent<VehicleController>();
            _cabin = _vehicle.GetComponent<VehicleCabin>();
            _left = new HandGrip(_animator, false);
            _right = new HandGrip(_animator, true);
            _seen = GetComponentInChildren<SkinnedMeshRenderer>();
        }

        void OnEnable()
        {
            _animator.SetBool("Driving", true);
            _animator.Play("Drive");
            transform.SetLocalPositionAndRotation(_cabin.BodySeat, Quaternion.identity);
        }

        void OnAnimatorIK(int layer) => _pose.Apply(_animator, transform, _vehicle, _cabin);

        void LateUpdate()
        {
            Camera eye = Camera.main;
            if (_seen && _seen.isVisible && eye && (eye.transform.position - transform.position).sqrMagnitude < 25f * 25f)
            {
                SeatedPose.Hold(_left, _right, _cabin, 1f);
            }
        }
    }
}
