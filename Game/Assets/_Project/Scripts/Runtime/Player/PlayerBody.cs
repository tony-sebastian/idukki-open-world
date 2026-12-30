using Idukki.Cameras;
using Idukki.Vehicles;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>
    /// The player's visible body. On foot it stands where the player is and walks or runs in step with how fast they move; at the wheel
    /// it sits in the driver's seat holding the steering wheel at nine and three (or the handlebar's grips), fingers closed, and the hands go round with the rim as far as arms
    /// comfortably can. Through the driver's own eyes the body stays (arms on the wheel, knees below) and only the head is taken away,
    /// so the camera never looks out from inside a face; on foot through the player's own eyes he sees himself from the neck down.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class PlayerBody : MonoBehaviour
    {
        static readonly int Speed = Animator.StringToHash("Speed"), Driving = Animator.StringToHash("Driving"), ActSpeed = Animator.StringToHash("ActSpeed");

        [SerializeField] PlayerSession _player;
        [SerializeField] PlayerWalker _walker;
        [SerializeField] FollowCamera _vehicleCamera;
        [SerializeField] OnFootCamera _footCamera;
        [SerializeField] float _walkClipSpeed = 1.35f, _runClipSpeed = 4.2f;

        [SerializeField] Vector3 _gripCurl = new Vector3(58f, 72f, 38f);       // degrees each finger joint closes to hold a rim or a grip: knuckle, middle, tip
        static readonly HumanBodyBones[] FingerBones =
        {
            HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftIndexIntermediate, HumanBodyBones.LeftIndexDistal, HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftMiddleIntermediate, HumanBodyBones.LeftMiddleDistal,
            HumanBodyBones.LeftRingProximal, HumanBodyBones.LeftRingIntermediate, HumanBodyBones.LeftRingDistal, HumanBodyBones.LeftLittleProximal, HumanBodyBones.LeftLittleIntermediate, HumanBodyBones.LeftLittleDistal,
            HumanBodyBones.RightIndexProximal, HumanBodyBones.RightIndexIntermediate, HumanBodyBones.RightIndexDistal, HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightMiddleIntermediate, HumanBodyBones.RightMiddleDistal,
            HumanBodyBones.RightRingProximal, HumanBodyBones.RightRingIntermediate, HumanBodyBones.RightRingDistal, HumanBodyBones.RightLittleProximal, HumanBodyBones.RightLittleIntermediate, HumanBodyBones.RightLittleDistal,
        };
        Transform[] _fingers; Transform _leftHand, _rightHand; float _holding;

        int _placed; People.HandGrip _leftGrip, _rightGrip;
        Animator _animator; Renderer[] _renderers; Transform _head; VehicleController _seatedIn; VehicleCabin _cabin; SteeringWheel _steering; readonly People.SeatedPose _pose = new People.SeatedPose(); string _act; float _leaning; GameObject _shade; bool _hidden, _headless, _justStood = true, _facing; float _shownSpeed, _heading, _turning; Idukki.People.FootPlacement _feet;

        public bool SeatedAtTheWheel => _seatedIn;
        public bool Drawn => true;
        /// <summary>True while the view is through his own eyes on foot: his hair and eyes are left out, the rest of him is there to look down on.</summary>
        public bool SeenFromInside => _hidden;
        /// <summary>True while the head is taken away because the view is from inside it.</summary>
        public bool Headless => _headless;

        /// <summary>Where a wrist goes to hold a steering wheel's rim (see <see cref="SteeringWheel.RimGrip"/>).</summary>
        public static Vector3 Grip(bool left, float wheelAngle, float follow, float radius, float towardsDriver) => SteeringWheel.RimGrip(left, wheelAngle, follow, radius, towardsDriver);

        public void Configure(PlayerSession player, PlayerWalker walker, FollowCamera vehicleCamera, OnFootCamera footCamera, float walkClipSpeed, float runClipSpeed)
        {
            _player = player; _walker = walker; _vehicleCamera = vehicleCamera; _footCamera = footCamera; _walkClipSpeed = walkClipSpeed; _runClipSpeed = runClipSpeed;
        }

        void Awake() { _animator = GetComponent<Animator>(); _feet = GetComponent<Idukki.People.FootPlacement>(); _renderers = GetComponentsInChildren<Renderer>(); _head = _animator.isHuman ? _animator.GetBoneTransform(HumanBodyBones.Head) : null;
            if (_animator.isHuman)
            {
                _fingers = new Transform[FingerBones.Length]; for (int i = 0; i < _fingers.Length; i++) _fingers[i] = _animator.GetBoneTransform(FingerBones[i]);
                _leftHand = _animator.GetBoneTransform(HumanBodyBones.LeftHand); _rightHand = _animator.GetBoneTransform(HumanBodyBones.RightHand);
            }
        }

        /// <summary>How closed the hands are, 0 (open, as animated) to 1 (holding the wheel or the grips).</summary>
        public float Holding => _holding;

        // Closes the fingers round whatever the hands are on. The clips carry no finger movement, so this turns each joint towards the
        // palm after the animation has run. Every joint must be there: a hand with a finger missing is left as it is.
        void CloseHands(float amount, int firstHand = 0)
        {
            if (_fingers == null || !_leftHand || !_rightHand) return;
            for (int hand = firstHand; hand < 2; hand++)
            {
                int first = hand * 12; bool whole = true; for (int i = 0; i < 12; i++) if (!_fingers[first + i]) whole = false;
                if (!whole) continue;
                Transform wrist = hand == 0 ? _leftHand : _rightHand;
                // The back of the hand: across the knuckles (little finger to index) crossed with along the hand, mirrored for the left.
                Vector3 back = Vector3.Cross(_fingers[first].position - _fingers[first + 9].position, _fingers[first + 3].position - wrist.position).normalized * (hand == 1 ? 1f : -1f);
                for (int finger = 0; finger < 4; finger++)
                    for (int joint = 0; joint < 3; joint++)
                    {
                        Transform bone = _fingers[first + finger * 3 + joint]; Transform next = joint < 2 ? _fingers[first + finger * 3 + joint + 1] : bone.childCount > 0 ? bone.GetChild(0) : null;
                        Vector3 along = next ? (next.position - bone.position).normalized : bone.parent ? (bone.position - bone.parent.position).normalized : Vector3.forward;
                        Vector3 axis = Vector3.Cross(along, -back); if (axis.sqrMagnitude < 1e-6f) continue;
                        bone.rotation = Quaternion.AngleAxis(_gripCurl[joint] * amount, axis.normalized) * bone.rotation;
                    }
            }
        }

        void LateUpdate()
        {
            if (!_player) return;
            VehicleController vehicle = _player.Vehicle;
            if (vehicle != _seatedIn)
            {
                // He climbs in from where he stands, over the sill and into the seat, and out the same way: the body takes a moment for what the controls do at once.
                Transform about = vehicle ? vehicle.transform : _seatedIn ? _seatedIn.transform : null; _climbs = 1f; if (about && (transform.position - about.position).sqrMagnitude < 4.5f * 4.5f && Time.timeSinceLevelLoad > 1f && about.up.y > 0.6f && Time.deltaTime > 0f) { _climbs = 0f; _climbFrom = about.InverseTransformPoint(transform.position); _climbTurn = Quaternion.Inverse(about.rotation) * transform.rotation; _climbAbout = about; Audio.EffectSounds.Play("Step_Tarmac", transform.position, 0.5f, 2f); }
                _seatedIn = vehicle; _justStood = true; _animator.SetBool(Driving, vehicle);
                _cabin = vehicle ? vehicle.GetComponent<VehicleCabin>() : null; _steering = _cabin ? _cabin.Steering : null;
            }
            Act(vehicle);
            if (vehicle) transform.SetPositionAndRotation(vehicle.transform.TransformPoint(_cabin ? _cabin.BodySeat : Vector3.zero), vehicle.transform.rotation);
            else
            {
                Quaternion facing = Quaternion.Euler(0f, Heading(), 0f); _leaning = Mathf.MoveTowards(_leaning, _walker ? _walker.WallSide * 20f : 0f, 140f * Time.deltaTime); float spin = _walker ? Turned() : 0f; Vector3 feet = _player.transform.position; Combat.Urumi urumi = Combat.Urumi.Instance; if (urumi && urumi.Aiming) { facing *= Quaternion.Euler(0f, urumi.Turn, 0f); feet += Vector3.up * urumi.Lift; }
                if (spin != 0f || _leaning != 0f) { Quaternion turned = facing * Quaternion.Euler(spin, 0f, _leaning); Vector3 middle = feet + Vector3.up * (spin != 0f ? 0.95f : 0f); transform.SetPositionAndRotation(middle - turned * Vector3.up * (spin != 0f ? 0.95f : 0f), turned); }        // round his own middle in a flip, tilted off the wall in a wall run
                else transform.SetPositionAndRotation(feet, facing);
                // Through his own eyes: the body stands a little behind the eye, so that looking down he sees his chest, arms and feet and never the inside of a face.
                if (_hidden) transform.position -= facing * Vector3.forward * Mathf.Lerp(0.15f, 0.26f, Mathf.InverseLerp(1.5f, 4.5f, _shownSpeed));
            }
            if (_climbs < 1f) Climb(vehicle);
            if (_feet) _feet.Planted = !vehicle && _walker && _walker.Now is Doing.Walking or Doing.Landing && _walker.Grounded && !(Combat.Urumi.Instance && Combat.Urumi.Instance.Lift > 0f);

            // The clips were captured at their own speeds; between and beyond them the animation is played faster or slower so the feet keep up with the ground.
            float speed = vehicle || !_walker ? 0f : new Vector2(_walker.Velocity.x, _walker.Velocity.z).magnitude;
            _shownSpeed = Mathf.Lerp(_shownSpeed, speed, 1f - Mathf.Exp(-10f * Time.deltaTime)); _animator.SetFloat(Speed, _shownSpeed);
            _animator.speed = vehicle ? 1f : _shownSpeed > _runClipSpeed ? _shownSpeed / _runClipSpeed : _shownSpeed > 0.2f && _shownSpeed < _walkClipSpeed * 0.75f ? Mathf.Max(0.6f, _shownSpeed / (_walkClipSpeed * 0.75f)) : 1f;

            bool driversEyes = vehicle && _vehicleCamera && _vehicleCamera.enabled && _vehicleCamera.CurrentView == FollowCamera.View.Driver;
            bool walkersEyes = !vehicle && _footCamera && _footCamera.enabled && !_footCamera.ThirdPerson;
            // The head and everything on it (hair, eyes, teeth) shrinks to a point at the neck. Nothing animates a bone's size, so it is put back by hand.
            _holding = Mathf.MoveTowards(_holding, vehicle && _steering && _climbs > 0.7f ? 1f : 0f, Time.deltaTime * 4f); if (_holding > 0.01f) { _leftGrip ??= new People.HandGrip(_animator, false); _rightGrip ??= new People.HandGrip(_animator, true); People.SeatedPose.Hold(_leftGrip, _rightGrip, _cabin, _holding); } else if (Combat.Urumi.Instance && Combat.Urumi.Instance.Drawn) CloseHands(1f, 1); else if (Combat.Fists.Instance && Combat.Fists.Instance.Aiming) CloseHands(1f);
            bool inside = driversEyes || walkersEyes; if (_head && (inside || _headless)) { _headless = inside; _head.localScale = inside ? Vector3.one * 0.0001f : Vector3.one; }
            if (_shade && _hidden) _shade.transform.SetPositionAndRotation(_head.position + transform.up * 0.10f + transform.forward * 0.02f, transform.rotation);
            if (walkersEyes != _hidden)
            {
                _hidden = walkersEyes;
                if (_hidden && !_shade && _head) { _shade = GameObject.CreatePrimitive(PrimitiveType.Sphere); DestroyImmediate(_shade.GetComponent<Collider>()); _shade.name = "Head Shadow"; _shade.transform.SetParent(_head.parent, false); _shade.transform.localScale = new Vector3(0.17f, 0.25f, 0.21f); _shade.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly; }          // his shadow keeps its head
                if (_shade) _shade.SetActive(_hidden);
            }
        }

        float _climbs = 1f; Vector3 _climbFrom; Quaternion _climbTurn; Transform _climbAbout;
        /// <summary>True while he is on his way into or out of a seat.</summary>
        public bool Climbing => _climbs < 1f;

        void Climb(VehicleController into)
        {
            if (!_climbAbout) { _climbs = 1f; return; } _climbs = Mathf.MoveTowards(_climbs, 1f, Time.deltaTime / (into ? 0.8f : 0.6f)); float t = Mathf.SmoothStep(0f, 1f, _climbs), u = 1f - t;
            Vector3 to = _climbAbout.InverseTransformPoint(transform.position), inside = into ? to : _climbFrom, outside = into ? _climbFrom : to; float side = Mathf.Sign(outside.x == 0f ? 1f : outside.x); var sill = new Vector3(side * Mathf.Max(0.75f, Mathf.Abs(inside.x) + 0.35f), inside.y + 0.32f, inside.z + 0.05f);
            Vector3 at = u * u * _climbFrom + 2f * u * t * sill + t * t * to; Quaternion turn = Quaternion.Slerp(_climbTurn, Quaternion.Inverse(_climbAbout.rotation) * transform.rotation, t); transform.SetPositionAndRotation(_climbAbout.TransformPoint(at), _climbAbout.rotation * turn);
        }

        readonly Rules.Water.Landfall _landfall = new Rules.Water.Landfall(); readonly Rules.Water.HeadFirst _dive = new Rules.Water.HeadFirst();

        // A dive in place of a jump, and getting his feet under him in place of a walk, where the rules of the water say so (Rules/Water).
        string InTheWater(string wanted) => _landfall.Step(Time.deltaTime, _walker.Now == Doing.Swimming, _walker.WaterDepth, _dive.Now(wanted));

        static readonly int DiveState = Animator.StringToHash(Rules.Water.HeadFirst.Movement);

        // How far his body is turned forward: a flip's turn, or a dive's, which follows his flight.
        float Turned()
        {
            Vector3 going = _walker.Velocity;
            float flight = _dive.Step(Time.deltaTime, _walker.Now is Doing.Jumping or Doing.Falling, new Vector2(going.x, going.z).magnitude, going.y, WaterAround.DepthAhead(_walker.transform.position, going), _walker.Spin, MovementShown.Share(_animator, DiveState));
            return _dive.Turn(Time.deltaTime, _walker.Now == Doing.Swimming, _walker.SwimPitch, flight);
        }

        // Which movement the body makes. Walking, jogging, running and standing are one blend by speed; everything else is a clip of its own.
        void Act(VehicleController vehicle)
        {
            string wanted = vehicle || !_walker ? null : InTheWater(_walker.Now switch
            {
                Doing.Jumping => "JumpStart", Doing.Falling => "Fall", Doing.Landing => "Land", Doing.Rolling => "Roll", Doing.Climbing => "Climb", Doing.Pushing => "Push", Doing.Flipping => "FlipLoop", Doing.Sliding => "Slide",
                Doing.Swimming => Rules.Water.Strokes.Now(new Vector2(_walker.Velocity.x, _walker.Velocity.z).magnitude, _walker.Under), _ => null,
            });
            if (wanted == null && !vehicle && Combat.Urumi.Instance && Combat.Urumi.Instance.Clip != null) wanted = Combat.Urumi.Instance.Clip;
            if (wanted == null && !vehicle && Combat.Fists.Instance) wanted = Combat.Fists.Instance.Clip;
            if (vehicle && _act != null) { _animator.CrossFadeInFixedTime("Drive", 0.15f, 0); _act = null; }        // into a seat straight from a fall or a climb
            if (wanted != _act)
            {
                // A jump's wind-up is skipped: the feet have already left the ground.
                if (wanted != null) _animator.CrossFadeInFixedTime(wanted, wanted is "Climb" or "JumpStart" or "Land" or "FlipLoop" or "Slide" or "Guard" or "Punch" or "Jab" or "Dive" ? 0.08f : 0.18f, 0, wanted == "JumpStart" ? 0.22f : 0f);
                else if (!vehicle) _animator.CrossFadeInFixedTime("Locomotion", _act is "Roll" or "Land" ? 0.25f : 0.18f, 0);
                _act = wanted;
            }
            _animator.SetFloat(ActSpeed, wanted switch { "Climb" => 0.667f / Mathf.Max(0.2f, _walker.ClimbSeconds), "JumpStart" => 1.5f, "Land" => 1.4f, "Roll" => 1.45f, "FlipLoop" => 1.2f, "Punch" or "Jab" => 1.55f, "Swim" or "SwimUnder" => Mathf.Clamp(_walker.Velocity.magnitude / 1.1f, 0.7f, 1.5f), _ => 1f });
        }

        // A person turns to walk where they are going; they do not slide sideways facing the camera. Standing still they keep the way they last faced.
        float Heading()
        {
            float view = _player.transform.eulerAngles.y; Vector3 going = _walker ? _walker.Velocity : Vector3.zero; going.y = 0f; float dt = Time.deltaTime;
            if (_justStood || (_walker && _placed != _walker.Placed)) { _justStood = false; if (_walker) _placed = _walker.Placed; _turning = 0f; return _heading = view; }
            if (_walker && _walker.Now == Doing.Pushing) return _heading = view;
            if (_walker && _walker.Now == Doing.Climbing) going = _walker.Climbing;
            if (Combat.Urumi.Instance && Combat.Urumi.Instance.Aiming || Combat.Fists.Instance && Combat.Fists.Instance.Aiming) return _heading = Mathf.SmoothDampAngle(_heading, view, ref _turning, 0.07f, 1400f, dt);          // he strikes at what he looks at
            if (going.sqrMagnitude > 0.09f) { float wanted = Mathf.Atan2(going.x, going.z) * Mathf.Rad2Deg; return _heading = Mathf.SmoothDampAngle(_heading, wanted, ref _turning, 0.13f, 720f, dt); }
            // Standing, he stays as he stands while the view goes all the way round him, so that his face can be seen. Only through his own eyes the body has to come along.
            if (_footCamera && _footCamera.enabled && _footCamera.ThirdPerson) { _facing = false; _turning = 0f; return _heading; }
            if (Mathf.Abs(Mathf.DeltaAngle(_heading, view)) > 75f) _facing = true;
            if (_facing) { _heading = Mathf.SmoothDampAngle(_heading, view, ref _turning, 0.22f, 260f, dt); if (Mathf.Abs(Mathf.DeltaAngle(_heading, view)) < 6f) _facing = false; }
            return _heading;
        }

        // He looks where the player looks, as far as a neck turns; looked at from in front he minds the road.
        float? Looks() { if (!_vehicleCamera || !_vehicleCamera.enabled) return null; float yaw = _vehicleCamera.LookYaw; return Mathf.Abs(yaw) < 100f ? Mathf.Clamp(yaw, -68f, 68f) : (float?)null; }

        void OnAnimatorIK(int layer)
        {
            if (_seatedIn && _cabin) { _pose.Apply(_animator, transform, _seatedIn, _cabin, Looks()); if (_climbs < 1f) for (int g = 0; g < 4; g++) { var goal = (AvatarIKGoal)g; float w = Mathf.InverseLerp(0.55f, 1f, _climbs); _animator.SetIKPositionWeight(goal, _animator.GetIKPositionWeight(goal) * w); _animator.SetIKRotationWeight(goal, _animator.GetIKRotationWeight(goal) * w); } } else People.SeatedPose.Release(_animator);
        }
    }
}
