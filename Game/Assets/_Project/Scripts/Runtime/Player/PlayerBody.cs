using Idukki.Cameras;
using Idukki.Vehicles;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>
    /// The player's visible body. On foot it stands where the player is and walks or runs in step with how fast they move; at the wheel
    /// it sits in the driver's seat holding the steering wheel at nine and three (or the handlebar's grips), fingers closed, and the hands go round with the rim as far as arms
    /// comfortably can. Through the driver's own eyes the body stays (arms on the wheel, knees below) and only the head is taken away,
    /// so the camera never looks out from inside a face; on foot through the player's own eyes only the shadow is drawn.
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

        Animator _animator; Renderer[] _renderers; Transform _head; VehicleController _seatedIn; VehicleCabin _cabin; SteeringWheel _steering; float _pedal, _glance; string _act; bool _hidden, _headless, _justStood = true, _facing; float _shownSpeed, _heading, _turning; Idukki.People.FootPlacement _feet;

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
        void CloseHands(float amount)
        {
            if (_fingers == null || !_leftHand || !_rightHand) return;
            for (int hand = 0; hand < 2; hand++)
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
                _seatedIn = vehicle; _justStood = true; _animator.SetBool(Driving, vehicle);
                _cabin = vehicle ? vehicle.GetComponent<VehicleCabin>() : null; _steering = _cabin ? _cabin.Steering : null;
            }
            Act(vehicle);
            if (vehicle) transform.SetPositionAndRotation(vehicle.transform.TransformPoint(_cabin ? _cabin.BodySeat : Vector3.zero), vehicle.transform.rotation);
            else transform.SetPositionAndRotation(_player.transform.position, Quaternion.Euler(0f, Heading(), 0f));
            if (_feet) _feet.Planted = !vehicle && _walker && _walker.Now is Doing.Walking or Doing.Landing && _walker.Grounded;

            // The clips were captured at their own speeds; between and beyond them the animation is played faster or slower so the feet keep up with the ground.
            float speed = vehicle || !_walker ? 0f : new Vector2(_walker.Velocity.x, _walker.Velocity.z).magnitude;
            _shownSpeed = Mathf.Lerp(_shownSpeed, speed, 1f - Mathf.Exp(-10f * Time.deltaTime)); _animator.SetFloat(Speed, _shownSpeed);
            _animator.speed = vehicle ? 1f : _shownSpeed > _runClipSpeed ? _shownSpeed / _runClipSpeed : _shownSpeed > 0.2f && _shownSpeed < _walkClipSpeed * 0.75f ? Mathf.Max(0.6f, _shownSpeed / (_walkClipSpeed * 0.75f)) : 1f;

            bool driversEyes = vehicle && _vehicleCamera && _vehicleCamera.enabled && _vehicleCamera.CurrentView == FollowCamera.View.Driver;
            bool walkersEyes = !vehicle && _footCamera && _footCamera.enabled && !_footCamera.ThirdPerson;
            // The head and everything on it (hair, eyes, teeth) shrinks to a point at the neck. Nothing animates a bone's size, so it is put back by hand.
            _holding = Mathf.MoveTowards(_holding, vehicle && _steering ? 1f : 0f, Time.deltaTime * 4f); if (_holding > 0.01f) CloseHands(_holding);
            if (_head && (driversEyes || _headless)) { _headless = driversEyes; _head.localScale = driversEyes ? Vector3.one * 0.0001f : Vector3.one; }
            if (walkersEyes != _hidden)
            {
                _hidden = walkersEyes;
                foreach (Renderer r in _renderers) r.shadowCastingMode = _hidden ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
            }
        }

        // Which movement the body makes. Walking, jogging, running and standing are one blend by speed; everything else is a clip of its own.
        void Act(VehicleController vehicle)
        {
            string wanted = vehicle || !_walker ? null : _walker.Now switch
            {
                Doing.Jumping => "JumpStart", Doing.Falling => "Fall", Doing.Landing => "Land", Doing.Rolling => "Roll", Doing.Climbing => "Climb", Doing.Pushing => "Push",
                Doing.Swimming => new Vector2(_walker.Velocity.x, _walker.Velocity.z).magnitude > 0.3f ? "Swim" : "Tread", _ => null,
            };
            if (vehicle && _act != null) { _animator.CrossFadeInFixedTime("Drive", 0.15f, 0); _act = null; }        // into a seat straight from a fall or a climb
            if (wanted != _act)
            {
                // A jump's wind-up is skipped: the feet have already left the ground.
                if (wanted != null) _animator.CrossFadeInFixedTime(wanted, wanted is "Climb" or "JumpStart" or "Land" ? 0.08f : 0.18f, 0, wanted == "JumpStart" ? 0.22f : 0f);
                else if (!vehicle) _animator.CrossFadeInFixedTime("Locomotion", _act is "Roll" or "Land" ? 0.25f : 0.18f, 0);
                _act = wanted;
            }
            _animator.SetFloat(ActSpeed, wanted switch { "Climb" => 0.667f / Mathf.Max(0.2f, _walker.ClimbSeconds), "JumpStart" => 1.5f, "Land" => 1.4f, "Roll" => 1.45f, "Swim" => Mathf.Clamp(_walker.Velocity.magnitude / 1.1f, 0.7f, 1.5f), _ => 1f });
        }

        // A person turns to walk where they are going; they do not slide sideways facing the camera. Standing still they keep the way they
        // last faced until the view has gone well round, and then turn after it.
        float Heading()
        {
            float view = _player.transform.eulerAngles.y; Vector3 going = _walker ? _walker.Velocity : Vector3.zero; going.y = 0f; float dt = Time.deltaTime;
            if (_justStood) { _justStood = false; return _heading = view; }
            if (_walker && _walker.Now == Doing.Pushing) return _heading = view;
            if (_walker && _walker.Now == Doing.Climbing) going = _walker.Climbing;
            if (going.sqrMagnitude > 0.09f) { float wanted = Mathf.Atan2(going.x, going.z) * Mathf.Rad2Deg; return _heading = Mathf.SmoothDampAngle(_heading, wanted, ref _turning, 0.13f, 720f, dt); }
            if (Mathf.Abs(Mathf.DeltaAngle(_heading, view)) > 75f) _facing = true;
            if (_facing) { _heading = Mathf.SmoothDampAngle(_heading, view, ref _turning, 0.22f, 260f, dt); if (Mathf.Abs(Mathf.DeltaAngle(_heading, view)) < 6f) _facing = false; }
            return _heading;
        }

        // Feet on the floor and the pedals of this vehicle, never through them, whatever the clip was recorded on. The right foot goes down with
        // the accelerator. The eyes are on the road, a little into the bend.
        void SeatedLegsAndEyes()
        {
            Transform car = _seatedIn.transform; float dt = Time.deltaTime; _pedal = Mathf.MoveTowards(_pedal, _seatedIn.Throttle01, dt * 5f); _glance = Mathf.Lerp(_glance, _seatedIn.SteerAngle, 1f - Mathf.Exp(-5f * dt));
            foreach (bool left in new[] { true, false })
            {
                AvatarIKGoal goal = left ? AvatarIKGoal.LeftFoot : AvatarIKGoal.RightFoot; AvatarIKHint knee = left ? AvatarIKHint.LeftKnee : AvatarIKHint.RightKnee; Vector3 ankle = _cabin.Foot(left, out float toes); if (!left) toes -= 14f * _pedal;
                _animator.SetIKPositionWeight(goal, 1f); _animator.SetIKPosition(goal, car.TransformPoint(ankle)); _animator.SetIKRotationWeight(goal, 1f); _animator.SetIKRotation(goal, car.rotation * Quaternion.Euler(-toes, left ? -8f : 8f, 0f));
                Vector3 seat = _cabin.BodySeat; _animator.SetIKHintPositionWeight(knee, 0.9f); _animator.SetIKHintPosition(knee, car.TransformPoint(new Vector3(Mathf.Lerp(seat.x, ankle.x, 1.25f), ankle.y + 0.7f, ankle.z + 0.15f)));
            }
            _animator.SetLookAtWeight(1f, 0f, 0.85f, 0f, 0.55f); _animator.SetLookAtPosition(car.TransformPoint(_cabin.DriverEye + Quaternion.Euler(3f, _glance * 0.8f, 0f) * Vector3.forward * 20f));
        }

        // Hands on the steering wheel or the handlebar, wherever the vehicle says they go (SteeringWheel.GripWorld).
        void OnAnimatorIK(int layer)
        {
            float weight = _seatedIn && _steering ? 1f : 0f;
            _animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, weight); _animator.SetIKPositionWeight(AvatarIKGoal.RightHand, weight);
            _animator.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, weight * 0.6f); _animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, weight * 0.6f);
            if (weight <= 0f) { _animator.SetLookAtWeight(0f); return; }
            SeatedLegsAndEyes();
            _animator.SetIKPosition(AvatarIKGoal.LeftHand, _steering.GripWorld(true)); _animator.SetIKPosition(AvatarIKGoal.RightHand, _steering.GripWorld(false));
            // Elbows out and down, as they hang when holding a wheel, not tucked into the ribs.
            _animator.SetIKHintPosition(AvatarIKHint.LeftElbow, transform.TransformPoint(new Vector3(-0.42f, 0.72f, -0.03f))); _animator.SetIKHintPosition(AvatarIKHint.RightElbow, transform.TransformPoint(new Vector3(0.42f, 0.72f, -0.03f)));
        }
    }
}
