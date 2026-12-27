using Idukki.Vehicles;
using UnityEngine;

namespace Idukki.People
{
    /// <summary>Somebody other than the player at the controls of a vehicle: a body in its driver's seat, a child of the vehicle.</summary>
    [RequireComponent(typeof(Animator))]
    public sealed class SeatedDriver : MonoBehaviour
    {
        readonly SeatedPose _pose = new SeatedPose(); Animator _animator; VehicleController _vehicle; VehicleCabin _cabin;

        void Awake() { _animator = GetComponent<Animator>(); _vehicle = GetComponentInParent<VehicleController>(); _cabin = _vehicle.GetComponent<VehicleCabin>(); }
        void OnEnable() { _animator.SetBool("Driving", true); _animator.Play("Drive"); transform.SetLocalPositionAndRotation(_cabin.BodySeat, Quaternion.identity); }
        void OnAnimatorIK(int layer) => _pose.Apply(_animator, transform, _vehicle, _cabin);
    }
}
