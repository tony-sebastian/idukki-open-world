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
        /// <summary>Where a seated driver's feet-level origin goes, in the vehicle's space (right-hand drive): hips on the cushion, back to the backrest.</summary>
        public static readonly Vector3 SeatInVehicle = new Vector3(0.36f, -0.11f, -0.22f);
        [SerializeField] float _gripRadius = 0.2f;          // wrist's distance from the hub: just outside the rim, so the fingers lie over it
        [SerializeField] float _gripTowardsDriver = 0.045f; // the wrist sits this far on the driver's side of the rim
        [SerializeField] float _handsFollowWheel = 55f;     // degrees the hands go round with the rim before it slides through them

        Animator _animator; Renderer[] _renderers; Transform _column, _head; VehicleController _seatedIn; bool _hidden, _headless; float _shownSpeed;

        public bool SeatedAtTheWheel => _seatedIn;
        public bool Drawn => !_hidden;
        /// <summary>True while the head is taken away because the view is from inside it.</summary>
        public bool Headless => _headless;

        /// <summary>Where a wrist goes to hold the rim, in the steering column's space (wheel in the XY plane, facing the driver along -Z).</summary>
        public static Vector3 Grip(bool left, float wheelAngle, float follow, float radius, float towardsDriver)
        {
            float turn = Mathf.Clamp(-wheelAngle, -follow, follow);          // the wheel object turns by minus the clockwise angle about its Z
            return Quaternion.Euler(0f, 0f, turn) * new Vector3(left ? -radius : radius, 0f, -towardsDriver);
        }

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
                var wheel = vehicle ? vehicle.GetComponentInChildren<SteeringWheel>() : null; _column = wheel ? wheel.transform.parent : null;
            }
            if (vehicle) transform.SetPositionAndRotation(vehicle.transform.TransformPoint(SeatInVehicle), vehicle.transform.rotation);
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

        // Hands on the wheel, at nine and three on the rim. They go round with it for small corrections and let it slide through
        // on a big turn, which is how a driver's hands stay uncrossed without animating a hand-over-hand shuffle.
        void OnAnimatorIK(int layer)
        {
            float weight = _seatedIn && _column ? 1f : 0f;
            _animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, weight); _animator.SetIKPositionWeight(AvatarIKGoal.RightHand, weight);
            if (weight <= 0f) return;
            float wheelAngle = SteeringWheel.WheelAngle(_seatedIn.SteerAngle, 15f);
            _animator.SetIKPosition(AvatarIKGoal.LeftHand, _column.TransformPoint(Grip(true, wheelAngle, _handsFollowWheel, _gripRadius, _gripTowardsDriver)));
            _animator.SetIKPosition(AvatarIKGoal.RightHand, _column.TransformPoint(Grip(false, wheelAngle, _handsFollowWheel, _gripRadius, _gripTowardsDriver)));
            // Elbows out and down, as they hang when holding a wheel, not tucked into the ribs.
            _animator.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, 0.6f); _animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, 0.6f);
            _animator.SetIKHintPosition(AvatarIKHint.LeftElbow, _column.TransformPoint(new Vector3(-0.42f, -0.28f, -0.40f))); _animator.SetIKHintPosition(AvatarIKHint.RightElbow, _column.TransformPoint(new Vector3(0.42f, -0.28f, -0.40f)));
        }
    }
}
