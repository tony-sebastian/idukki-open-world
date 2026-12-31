using Idukki.Cameras;
using Idukki.People;
using Idukki.Rules.Body;
using Idukki.Rules.OnFoot;
using Idukki.Vehicles;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>
    /// The player's visible body. On foot it stands where the player is and walks or runs in step with how fast they move; at the wheel it sits in the
    /// driver's seat holding the steering wheel at nine and three (or the handlebar's grips), fingers closed, and the hands go round with the rim as far as
    /// arms comfortably can. Through the driver's own eyes the body stays (arms on the wheel, knees below) and only the head is taken away, so the camera
    /// never looks out from inside a face; on foot through the player's own eyes he sees himself from the neck down. Which way he faces, how his movements
    /// begin and the way into a seat are rules (Rules/Body); how he dives and comes ashore, too (Rules/Water). Its parts are in BodyParts.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class PlayerBody : MonoBehaviour
    {
        const float MiddleHigh = 0.95f;
        const float LeansOffAWall = 20f;
        const float NeckTurns = 68f;

        static readonly int Speed = Animator.StringToHash("Speed");
        static readonly int Driving = Animator.StringToHash("Driving");

        [SerializeField] PlayerSession _player;
        [SerializeField] PlayerWalker _walker;
        [SerializeField] FollowCamera _vehicleCamera;
        [SerializeField] OnFootCamera _footCamera;
        [SerializeField] float _walkClipSpeed = 1.35f;
        [SerializeField] float _runClipSpeed = 4.2f;

        readonly SeatedPose _pose = new SeatedPose();
        readonly Facing _facing = new Facing();
        Animator _animator;
        FootPlacement _feet;
        HandGrip _leftGrip;
        HandGrip _rightGrip;
        HeadOutOfSight _head;
        WayIntoASeat _climb;
        MovementOnFoot _moves;
        VehicleController _seatedIn;
        VehicleCabin _cabin;
        float _leaning;
        float _shownSpeed;
        bool _justStood = true;
        int _placed;

        public bool SeatedAtTheWheel => _seatedIn;

        /// <summary>True while the view is through his own eyes on foot: his hair and eyes are left out, the rest of him is there to look down on.</summary>
        public bool SeenFromInside { get; private set; }

        /// <summary>True while the head is taken away because the view is from inside it.</summary>
        public bool Headless { get; private set; }

        /// <summary>How closed the hands are, 0 (open, as animated) to 1 (holding the wheel or the grips).</summary>
        public float Holding { get; private set; }

        /// <summary>True while he is on his way into or out of a seat.</summary>
        public bool Climbing => _climb.UnderWay;

        /// <summary>Where a wrist goes to hold a steering wheel's rim (see <see cref="SteeringWheel.RimGrip"/>).</summary>
        public static Vector3 Grip(bool left, float wheelAngle, float follow, float radius, float towardsDriver)
        {
            return SteeringWheel.RimGrip(left, wheelAngle, follow, radius, towardsDriver);
        }

        public void Configure(PlayerSession player, PlayerWalker walker, FollowCamera vehicleCamera, OnFootCamera footCamera, float walkClipSpeed, float runClipSpeed)
        {
            _player = player;
            _walker = walker;
            _vehicleCamera = vehicleCamera;
            _footCamera = footCamera;
            _walkClipSpeed = walkClipSpeed;
            _runClipSpeed = runClipSpeed;
        }

        void Awake()
        {
            _animator = GetComponent<Animator>();
            _feet = GetComponent<FootPlacement>();
            _head = new HeadOutOfSight(_animator);
            _climb = new WayIntoASeat(transform);
            _moves = new MovementOnFoot(_animator, _walker);
            _leftGrip = new HandGrip(_animator, false);
            _rightGrip = new HandGrip(_animator, true);
        }

        void LateUpdate()
        {
            if (!_player || !_walker) return;
            VehicleController vehicle = _player.Vehicle;
            if (vehicle != _seatedIn) Change(vehicle);
            if (vehicle) Sit(vehicle);
            else Stand();
            _climb.Step(vehicle, Time.deltaTime);
            Hold(vehicle);
            LookOut(vehicle);
        }

        void OnAnimatorIK(int layer)
        {
            if (!_seatedIn || !_cabin)
            {
                SeatedPose.Release(_animator);
                return;
            }

            _pose.Apply(_animator, transform, _seatedIn, _cabin, Looks());
            _climb.LoosenHandsAndFeet(_animator);
        }

        // Into another vehicle, or out of the one he sat in.
        void Change(VehicleController vehicle)
        {
            VehicleController about = vehicle ? vehicle : _seatedIn;
            _climb.Begin(about ? about.transform : null);
            _seatedIn = vehicle;
            _cabin = vehicle ? vehicle.GetComponent<VehicleCabin>() : null;
            _justStood = true;
            _animator.SetBool(Driving, vehicle);
        }

        void Sit(VehicleController vehicle)
        {
            _moves.Sits();
            transform.SetPositionAndRotation(vehicle.transform.TransformPoint(_cabin ? _cabin.BodySeat : Vector3.zero), vehicle.transform.rotation);
            if (_feet) _feet.Planted = false;
            Keep(0f, true);
        }

        void Stand()
        {
            _moves.Step(Time.deltaTime);
            float lift = InHisHands.Lift;
            Quaternion facing = Quaternion.Euler(0f, Heading() + InHisHands.Turn, 0f);
            Vector3 feet = _player.transform.position + Vector3.up * lift;
            _leaning = Mathf.MoveTowards(_leaning, _walker.WallSide * LeansOffAWall, 140f * Time.deltaTime);
            float spin = _moves.Turned(Time.deltaTime);
            float middle = spin != 0f ? MiddleHigh : 0f;          // round his own middle in a flip, tilted off the wall about his feet in a wall run
            Quaternion turned = facing * Quaternion.Euler(spin, 0f, _leaning);
            transform.SetPositionAndRotation(feet + Vector3.up * middle - turned * Vector3.up * middle, turned);
            if (SeenFromInside) transform.position -= facing * Vector3.forward * ShownMovement.BehindTheEye(_shownSpeed);
            if (_feet) _feet.Planted = _walker.Now is Doing.Walking or Doing.Landing && _walker.Grounded && lift <= 0f;
            Keep(new Vector2(_walker.Velocity.x, _walker.Velocity.z).magnitude, false);
        }

        void Keep(float speed, bool seated)
        {
            _shownSpeed = Mathf.Lerp(_shownSpeed, speed, 1f - Mathf.Exp(-10f * Time.deltaTime));
            _animator.SetFloat(Speed, _shownSpeed);
            _animator.speed = seated ? 1f : ShownMovement.LegsGo(_shownSpeed, _walkClipSpeed, _runClipSpeed);
        }

        void Hold(VehicleController vehicle)
        {
            bool wheel = vehicle && _cabin && _cabin.Steering && _climb.HandsAreThere;
            Holding = Mathf.MoveTowards(Holding, wheel ? 1f : 0f, Time.deltaTime * 4f);
            if (Holding > 0.01f)
            {
                SeatedPose.Hold(_leftGrip, _rightGrip, _cabin, Holding);
                return;
            }

            if (InHisHands.FistRight) _rightGrip.Close(1f);
            if (InHisHands.FistLeft) _leftGrip.Close(1f);
        }

        void LookOut(VehicleController vehicle)
        {
            bool drivers = vehicle && _vehicleCamera && _vehicleCamera.enabled && _vehicleCamera.CurrentView == FollowCamera.View.Driver;
            SeenFromInside = !vehicle && _footCamera && _footCamera.enabled && !_footCamera.ThirdPerson;
            Headless = drivers || SeenFromInside;
            _head.Show(Headless, SeenFromInside);
        }

        float Heading()
        {
            Vector3 going = _walker.Now == Doing.Climbing ? _walker.Climbing : _walker.Velocity;
            going.y = 0f;
            var sight = new FacingSight
            {
                View = _player.transform.eulerAngles.y,
                Going = Mathf.Atan2(going.x, going.z) * Mathf.Rad2Deg,
                Goes = going.sqrMagnitude > 0.09f,
                SetDown = _justStood || _placed != _walker.Placed,
                Pushes = _walker.Now == Doing.Pushing,
                Strikes = InHisHands.Strikes,
                SeenFromOutside = _footCamera && _footCamera.enabled && _footCamera.ThirdPerson,
            };
            _justStood = false;
            _placed = _walker.Placed;
            return _facing.Step(sight, Time.deltaTime);
        }

        // He looks where the player looks, as far as a neck turns; looked at from in front he minds the road.
        float? Looks()
        {
            if (!_vehicleCamera || !_vehicleCamera.enabled) return null;
            float yaw = _vehicleCamera.LookYaw;
            return Mathf.Abs(yaw) < 100f ? Mathf.Clamp(yaw, -NeckTurns, NeckTurns) : null;
        }
    }
}
