using Idukki.Cameras;
using Idukki.Vehicles;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>
    /// The player's visible body. On foot it stands where the player is and walks or runs in step with how fast they move; at the wheel
    /// it sits in the driver's seat holding the steering wheel at nine and three, and the hands go round with the rim as far as arms
    /// comfortably can. Through the driver's own eyes the body stays (arms on the wheel, knees below) and only the head is taken away,
    /// so the camera never looks out from inside a face; on foot through the player's own eyes only the shadow is drawn.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class PlayerBody : MonoBehaviour
    {
        static readonly int Speed = Animator.StringToHash("Speed"), Driving = Animator.StringToHash("Driving");

        [SerializeField] PlayerSession _player;
        [SerializeField] PlayerWalker _walker;
        [SerializeField] FollowCamera _vehicleCamera;
        [SerializeField] OnFootCamera _footCamera;
        [SerializeField] float _walkClipSpeed = 1.35f, _runClipSpeed = 4.2f;

        Animator _animator; Renderer[] _renderers; Transform _head; VehicleController _seatedIn; VehicleCabin _cabin; SteeringWheel _steering; bool _hidden, _headless; float _shownSpeed;

        public bool SeatedAtTheWheel => _seatedIn;
        public bool Drawn => !_hidden;
        /// <summary>True while the head is taken away because the view is from inside it.</summary>
        public bool Headless => _headless;

        /// <summary>Where a wrist goes to hold a steering wheel's rim (see <see cref="SteeringWheel.RimGrip"/>).</summary>
        public static Vector3 Grip(bool left, float wheelAngle, float follow, float radius, float towardsDriver) => SteeringWheel.RimGrip(left, wheelAngle, follow, radius, towardsDriver);

        public void Configure(PlayerSession player, PlayerWalker walker, FollowCamera vehicleCamera, OnFootCamera footCamera, float walkClipSpeed, float runClipSpeed)
        {
            _player = player; _walker = walker; _vehicleCamera = vehicleCamera; _footCamera = footCamera; _walkClipSpeed = walkClipSpeed; _runClipSpeed = runClipSpeed;
        }

        void Awake() { _animator = GetComponent<Animator>(); _renderers = GetComponentsInChildren<Renderer>(); _head = _animator.isHuman ? _animator.GetBoneTransform(HumanBodyBones.Head) : null; }

        void LateUpdate()
        {
            if (!_player) return;
            VehicleController vehicle = _player.Vehicle;
            if (vehicle != _seatedIn)
            {
                _seatedIn = vehicle; _animator.SetBool(Driving, vehicle);
                _cabin = vehicle ? vehicle.GetComponent<VehicleCabin>() : null; _steering = _cabin ? _cabin.Steering : null;
            }
            if (vehicle) transform.SetPositionAndRotation(vehicle.transform.TransformPoint(_cabin ? _cabin.BodySeat : Vector3.zero), vehicle.transform.rotation);
            else transform.SetPositionAndRotation(_player.transform.position, _player.transform.rotation);

            // The clips were captured at their own speeds; between and beyond them the animation is played faster or slower so the feet keep up with the ground.
            float speed = vehicle || !_walker ? 0f : new Vector2(_walker.Velocity.x, _walker.Velocity.z).magnitude;
            _shownSpeed = Mathf.Lerp(_shownSpeed, speed, 1f - Mathf.Exp(-10f * Time.deltaTime)); _animator.SetFloat(Speed, _shownSpeed);
            _animator.speed = vehicle ? 1f : _shownSpeed > _runClipSpeed ? _shownSpeed / _runClipSpeed : _shownSpeed > 0.2f && _shownSpeed < _walkClipSpeed * 0.75f ? Mathf.Max(0.6f, _shownSpeed / (_walkClipSpeed * 0.75f)) : 1f;

            bool driversEyes = vehicle && _vehicleCamera && _vehicleCamera.enabled && _vehicleCamera.CurrentView == FollowCamera.View.Driver;
            bool walkersEyes = !vehicle && _footCamera && _footCamera.enabled && !_footCamera.ThirdPerson;
            // The head and everything on it (hair, eyes, teeth) shrinks to a point at the neck. Nothing animates a bone's size, so it is put back by hand.
            if (_head && (driversEyes || _headless)) { _headless = driversEyes; _head.localScale = driversEyes ? Vector3.one * 0.0001f : Vector3.one; }
            if (walkersEyes != _hidden)
            {
                _hidden = walkersEyes;
                foreach (Renderer r in _renderers) r.shadowCastingMode = _hidden ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
            }
        }

        // Hands on the steering wheel or the handlebar, wherever the vehicle says they go (SteeringWheel.GripWorld).
        void OnAnimatorIK(int layer)
        {
            float weight = _seatedIn && _steering ? 1f : 0f;
            _animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, weight); _animator.SetIKPositionWeight(AvatarIKGoal.RightHand, weight);
            _animator.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, weight * 0.6f); _animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, weight * 0.6f);
            if (weight <= 0f) return;
            _animator.SetIKPosition(AvatarIKGoal.LeftHand, _steering.GripWorld(true)); _animator.SetIKPosition(AvatarIKGoal.RightHand, _steering.GripWorld(false));
            // Elbows out and down, as they hang when holding a wheel, not tucked into the ribs.
            _animator.SetIKHintPosition(AvatarIKHint.LeftElbow, transform.TransformPoint(new Vector3(-0.42f, 0.72f, -0.03f))); _animator.SetIKHintPosition(AvatarIKHint.RightElbow, transform.TransformPoint(new Vector3(0.42f, 0.72f, -0.03f)));
        }
    }
}
