using Idukki.Audio;
using Idukki.Cameras;
using Idukki.Combat;
using Idukki.Core;
using Idukki.People;
using Idukki.Rules.Body;
using Idukki.Rules.Water;
using Idukki.Vehicles;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Player
{
    /// <summary>
    /// The player's visible body. On foot it stands where the player is and walks or runs in step with how fast they move; at the wheel it sits in the
    /// driver's seat holding the steering wheel at nine and three (or the handlebar's grips), fingers closed, and the hands go round with the rim as far as
    /// arms comfortably can. Through the driver's own eyes the body stays (arms on the wheel, knees below) and only the head is taken away, so the camera
    /// never looks out from inside a face; on foot through the player's own eyes he sees himself from the neck down. Which way he faces, how his movements
    /// begin and the way into a seat are rules (Rules/Body); how he dives and comes ashore, too (Rules/Water).
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class PlayerBody : MonoBehaviour
    {
        const float MiddleHigh = 0.95f;
        const float LeansOffAWall = 20f;
        const float NeckTurns = 68f;

        static readonly int Speed = Animator.StringToHash("Speed");
        static readonly int Driving = Animator.StringToHash("Driving");
        static readonly int ActSpeed = Animator.StringToHash("ActSpeed");
        static readonly int DiveState = Animator.StringToHash(HeadFirst.Movement);

        [SerializeField] PlayerSession _player;
        [SerializeField] PlayerWalker _walker;
        [SerializeField] FollowCamera _vehicleCamera;
        [SerializeField] OnFootCamera _footCamera;
        [SerializeField] float _walkClipSpeed = 1.35f, _runClipSpeed = 4.2f;

        readonly SeatedPose _pose = new SeatedPose();
        readonly Facing _facing = new Facing();
        readonly IntoTheSeat _climb = new IntoTheSeat();
        readonly Landfall _landfall = new Landfall();
        readonly HeadFirst _dive = new HeadFirst();
        Animator _animator;
        FootPlacement _feet;
        HandGrip _leftGrip, _rightGrip;
        Transform _head, _climbAbout;
        Quaternion _climbTurn;
        VehicleController _seatedIn;
        VehicleCabin _cabin;
        GameObject _shade;
        string _act;
        float _leaning, _shownSpeed;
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
            _head = _animator.isHuman ? _animator.GetBoneTransform(HumanBodyBones.Head) : null;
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
            if (_climb.UnderWay) Climb(vehicle);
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
            if (!_climb.UnderWay) return;
            for (int g = 0; g < 4; g++)
            {
                var goal = (AvatarIKGoal)g;
                _animator.SetIKPositionWeight(goal, _animator.GetIKPositionWeight(goal) * _climb.Settled);
                _animator.SetIKRotationWeight(goal, _animator.GetIKRotationWeight(goal) * _climb.Settled);
            }
        }

        // Into another vehicle, or out of the one he sat in.
        void Change(VehicleController vehicle)
        {
            Transform about = vehicle ? vehicle.transform : _seatedIn ? _seatedIn.transform : null;
            _climb.Stop();
            if (about && Time.deltaTime > 0f && IntoTheSeat.IsSeen(Vector3.Distance(transform.position, about.position), about.up.y, Time.timeSinceLevelLoad))
            {
                _climbAbout = about;
                _climbTurn = Quaternion.Inverse(about.rotation) * transform.rotation;
                _climb.Begin(about.InverseTransformPoint(transform.position).ToRule());
                EffectSounds.Play("Step_Tarmac", transform.position, 0.5f, 2f);
            }

            _seatedIn = vehicle;
            _cabin = vehicle ? vehicle.GetComponent<VehicleCabin>() : null;
            _justStood = true;
            _animator.SetBool(Driving, vehicle);
        }

        void Sit(VehicleController vehicle)
        {
            if (_act != null) _animator.CrossFadeInFixedTime("Drive", 0.15f, 0);          // into a seat straight from a fall or a climb
            _act = null;
            transform.SetPositionAndRotation(vehicle.transform.TransformPoint(_cabin ? _cabin.BodySeat : Vector3.zero), vehicle.transform.rotation);
            if (_feet) _feet.Planted = false;
            Keep(0f, true);
            _animator.SetFloat(ActSpeed, 1f);
        }

        void Stand()
        {
            Act();
            Urumi urumi = Urumi.Instance;
            bool strikes = urumi && urumi.Aiming;
            Quaternion facing = Quaternion.Euler(0f, Heading() + (strikes ? urumi.Turn : 0f), 0f);
            Vector3 feet = _player.transform.position + Vector3.up * (strikes ? urumi.Lift : 0f);
            _leaning = Mathf.MoveTowards(_leaning, _walker.WallSide * LeansOffAWall, 140f * Time.deltaTime);
            float spin = Turned();
            float middle = spin != 0f ? MiddleHigh : 0f;          // round his own middle in a flip, tilted off the wall about his feet in a wall run
            Quaternion turned = facing * Quaternion.Euler(spin, 0f, _leaning);
            transform.SetPositionAndRotation(feet + Vector3.up * middle - turned * Vector3.up * middle, turned);
            if (SeenFromInside) transform.position -= facing * Vector3.forward * ShownMovement.BehindTheEye(_shownSpeed);
            bool lifted = urumi && urumi.Lift > 0f;
            if (_feet) _feet.Planted = _walker.Now is Doing.Walking or Doing.Landing && _walker.Grounded && !lifted;
            Keep(new Vector2(_walker.Velocity.x, _walker.Velocity.z).magnitude, false);
        }

        void Keep(float speed, bool seated)
        {
            _shownSpeed = Mathf.Lerp(_shownSpeed, speed, 1f - Mathf.Exp(-10f * Time.deltaTime));
            _animator.SetFloat(Speed, _shownSpeed);
            _animator.speed = seated ? 1f : ShownMovement.LegsGo(_shownSpeed, _walkClipSpeed, _runClipSpeed);
        }

        void Climb(VehicleController into)
        {
            if (!_climbAbout)
            {
                _climb.Stop();
                return;
            }

            Quaternion to = Quaternion.Inverse(_climbAbout.rotation) * transform.rotation;
            Vector3 at = _climb.Step(_climbAbout.InverseTransformPoint(transform.position).ToRule(), into, Time.deltaTime).ToEngine();
            transform.SetPositionAndRotation(_climbAbout.TransformPoint(at), _climbAbout.rotation * Quaternion.Slerp(_climbTurn, to, _climb.Share));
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

            bool sword = Urumi.Instance && Urumi.Instance.Drawn, fists = Fists.Instance && Fists.Instance.Aiming;
            if (sword || fists) _rightGrip.Close(1f);
            if (fists && !sword) _leftGrip.Close(1f);
        }

        // The head and everything on it (hair, eyes, teeth) shrinks to a point at the neck when the view is from inside it. Nothing animates a bone's size, so
        // it is put back by hand. His shadow keeps its head.
        void LookOut(VehicleController vehicle)
        {
            if (!_head) return;
            bool drivers = vehicle && _vehicleCamera && _vehicleCamera.enabled && _vehicleCamera.CurrentView == FollowCamera.View.Driver;
            SeenFromInside = !vehicle && _footCamera && _footCamera.enabled && !_footCamera.ThirdPerson;
            Headless = drivers || SeenFromInside;
            _head.localScale = Headless ? Vector3.one * 0.0001f : Vector3.one;
            if (SeenFromInside && !_shade) MakeShade();
            if (!_shade) return;
            _shade.SetActive(SeenFromInside);
            _shade.transform.SetPositionAndRotation(_head.position + transform.up * 0.10f + transform.forward * 0.02f, transform.rotation);
        }

        void MakeShade()
        {
            _shade = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            DestroyImmediate(_shade.GetComponent<Collider>());
            _shade.name = "Head Shadow";
            _shade.transform.SetParent(_head.parent, false);
            _shade.transform.localScale = new Vector3(0.17f, 0.25f, 0.21f);
            _shade.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        }

        // How far his body is turned forward: a flip's turn, or a dive's, which follows his flight.
        float Turned()
        {
            Vector3 going = _walker.Velocity;
            bool flies = _walker.Now is Doing.Jumping or Doing.Falling;
            float along = new Vector2(going.x, going.z).magnitude, deep = WaterAround.DepthAhead(_walker.transform.position, going);
            float flight = _dive.Step(Time.deltaTime, flies, along, going.y, deep, _walker.Spin, MovementShown.Share(_animator, DiveState));
            return _dive.Turn(Time.deltaTime, _walker.Now == Doing.Swimming, _walker.SwimPitch, flight);
        }

        // Which movement the body makes. Null is the locomotion: walking, jogging, running and standing.
        void Act()
        {
            string wanted = Wanted();
            if (wanted != _act) _animator.CrossFadeInFixedTime(wanted ?? "Locomotion", ShownMovement.Fade(_act, wanted), 0, ShownMovement.BeginsAt(wanted));
            _act = wanted;
            _animator.SetFloat(ActSpeed, ShownMovement.Plays(wanted, _walker.ClimbSeconds, _walker.Velocity.magnitude));
        }

        string Wanted()
        {
            string moves = _walker.Now switch
            {
                Doing.Jumping => "JumpStart",
                Doing.Falling => "Fall",
                Doing.Landing => "Land",
                Doing.Rolling => "Roll",
                Doing.Climbing => "Climb",
                Doing.Pushing => "Push",
                Doing.Flipping => "FlipLoop",
                Doing.Sliding => "Slide",
                Doing.Swimming => Rules.Water.Strokes.Now(new Vector2(_walker.Velocity.x, _walker.Velocity.z).magnitude, _walker.Under),
                _ => null,
            };

            // A dive in place of a jump, and getting his feet under him in place of a walk, where the rules of the water say so.
            moves = _landfall.Step(Time.deltaTime, _walker.Now == Doing.Swimming, _walker.WaterDepth, _dive.Now(moves));
            if (moves != null) return moves;
            string sword = Urumi.Instance ? Urumi.Instance.Clip : null;
            return sword ?? (Fists.Instance ? Fists.Instance.Clip : null);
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
                Strikes = (Urumi.Instance && Urumi.Instance.Aiming) || (Fists.Instance && Fists.Instance.Aiming),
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
