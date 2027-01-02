using OpenWorld.Cameras;
using OpenWorld.People;
using OpenWorld.Player;
using OpenWorld.Rules.Body;
using OpenWorld.Rules.OnFoot;
using OpenWorld.Vehicles;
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

        static readonly int Speed = Animator.StringToHash("Speed");
        static readonly int Driving = Animator.StringToHash("Driving");

        [SerializeField]
        PlayerSession _player;

        [SerializeField]
        PlayerWalker _walker;

        [SerializeField]
        FollowCamera _vehicleCamera;

        [SerializeField]
        OnFootCamera _footCamera;

        [SerializeField]
        float _walkClipSpeed = 1.35f;

        [SerializeField]
        float _runClipSpeed = 4.2f;

        readonly SeatedPose _pose = new SeatedPose();
        readonly Facing _facing = new Facing();
        Animator _animator;
        FootPlacement _feet;
        float _legs;
        HandsAtWork _hands;
        ThroughHisEyes _eyes;
        WayIntoASeat _climb;
        MovementOnFoot _moves;
        VehicleController _seatedIn;
        VehicleCabin _cabin;
        Pose _carWas; // when he was last put into it
        float _leaning;
        float _shownSpeed;
        bool _justStood = true;
        int _placed;

        public bool SeatedAtTheWheel => _seatedIn;

        /// <summary>With a leg on either side, as on a motorcycle.</summary>
        public bool SeatedAstride => _seatedIn && _cabin && _cabin.Astride;

        /// <summary>True while the view is through his own eyes on foot: his hair and eyes are left out, the rest of him is there to look down on.</summary>
        public bool SeenFromInside => _eyes?.OnFoot ?? false;

        /// <summary>True while the head is taken away because the view is from inside it.</summary>
        public bool Headless => _eyes?.Headless ?? false;

        /// <summary>How closed the hands are, 0 (open, as animated) to 1 (holding the wheel or the grips).</summary>
        public float Holding => _hands?.Holding ?? 0f;

        /// <summary>True while he is on his way into or out of a seat.</summary>
        public bool Climbing => _climb.UnderWay;

        /// <summary>Where a wrist goes to hold a steering wheel's rim (see <see cref="SteeringWheel.RimGrip"/>).</summary>
        public static Vector3 Grip(bool left, float wheelAngle, float follow, float radius, float towardsDriver)
        {
            return SteeringWheel.RimGrip(left, wheelAngle, follow, radius, towardsDriver);
        }

        public void Configure(
            PlayerSession player,
            PlayerWalker walker,
            FollowCamera vehicleCamera,
            OnFootCamera footCamera,
            float walkClipSpeed,
            float runClipSpeed
        )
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
            _legs = LegLength.Of(_animator);
            _eyes = new ThroughHisEyes(_animator, _vehicleCamera, _footCamera);
            _hands = new HandsAtWork(_animator);
            _climb = new WayIntoASeat(transform);
            _moves = new MovementOnFoot(_animator, _walker);
        }

        void LateUpdate()
        {
            if (!_player || !_walker)
            {
                return;
            }

            VehicleController vehicle = _player.Vehicle;
            if (vehicle != _seatedIn)
            {
                Change(vehicle);
            }

            if (vehicle)
            {
                Sit(vehicle);
            }
            else
            {
                Stand();
            }

            _climb.Step(vehicle, Time.deltaTime);
            _hands.Step(_cabin, _climb.HandsAreThere, Time.deltaTime);
            _eyes.Step(vehicle);
        }

        void OnAnimatorIK(int layer)
        {
            if (!_seatedIn || !_cabin)
            {
                SeatedPose.Release(_animator);
                return;
            }

            _pose.Apply(_animator, transform, _seatedIn, _cabin, _eyes.Turned, _carWas);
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
            _carWas = new Pose(vehicle.transform.position, vehicle.transform.rotation);
            transform.SetPositionAndRotation(
                vehicle.transform.TransformPoint(_cabin ? _cabin.BodySeat : Vector3.zero),
                vehicle.transform.rotation
            );
            if (_feet)
            {
                _feet.Planted = false;
            }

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
            float middle = spin != 0f ? MiddleHigh : 0f; // round his own middle in a flip, tilted off the wall about his feet in a wall run
            Quaternion turned = facing * Quaternion.Euler(spin, 0f, _leaning);
            transform.SetPositionAndRotation(feet + Vector3.up * middle - turned * Vector3.up * middle, turned);
            if (SeenFromInside)
            {
                transform.position -= facing * Vector3.forward * ShownMovement.BehindTheEye(_shownSpeed);
            }

            if (_feet)
            {
                _feet.Planted = _walker.Now is Doing.Walking or Doing.Landing && _walker.Grounded && lift <= 0f;
            }

            Keep(new Vector2(_walker.Velocity.x, _walker.Velocity.z).magnitude, false);
        }

        void Keep(float speed, bool seated)
        {
            _shownSpeed = Mathf.Lerp(_shownSpeed, speed, 1f - Mathf.Exp(-10f * Time.deltaTime));
            (float clip, float rate) = StepsAtSpeed.For(_shownSpeed, _walkClipSpeed, _runClipSpeed, _legs);
            _animator.SetFloat(Speed, clip);
            _animator.speed = seated ? 1f : rate;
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
                SeenFromOutside = _eyes.FromOutside,
            };
            _justStood = false;
            _placed = _walker.Placed;
            return _facing.Step(sight, Time.deltaTime);
        }
    }
}
