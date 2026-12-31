using System.Collections;
using Idukki.Cameras;
using Idukki.Controls;
using Idukki.Core;
using Idukki.Rules.Home;
using Idukki.Rules.Vehicles;
using Idukki.Vehicles;
using Idukki.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Idukki.Player
{
    /// <summary>
    /// Where the player is: at the wheel or on foot. It owns getting in and out, hands the cameras and controls to whichever applies,
    /// tells the player's health what the body is going through, and puts the player back somewhere safe after a knock-out. This
    /// object's position is always the player's position, in a vehicle or out of it. When he may get in or out, and which place counts as
    /// safe, are rules (Rules/Vehicles: Boarding, Alighting; Rules/Home: SafeGround).
    /// </summary>
    [RequireComponent(typeof(PlayerWalker), typeof(PlayerHealth), typeof(CharacterController))]
    public sealed class PlayerSession : MonoBehaviour
    {
        const float PushSeconds = 2.8f;
        const float StepsUpIn = 0.35f;

        static readonly Vector3 DefaultSeat = new Vector3(0.36f, 0.2f, -0.2f);

        [SerializeField] VehicleController _vehicle;
        [SerializeField] FollowCamera _followCamera;
        [SerializeField] OnFootCamera _footCamera;

        readonly SafeGround _safeGround = new SafeGround();
        PlayerWalker _walker;
        PlayerHealth _health;
        CharacterController _body;
        GameControls _controls;
        Rigidbody _vehicleBody;
        VehicleInput _vehicleInput;
        VehicleCabin _cabin;
        bool _suspended;
        Vector3 _safePosition;
        float _safeHeading;
        bool _hasSafe;

        public enum Mode
        {
            Driving,
            OnFoot,
        }

        public static PlayerSession Instance { get; private set; }

        public Mode Current { get; private set; } = Mode.Driving;

        /// <summary>The vehicle the player is driving; null on foot.</summary>
        public VehicleController Vehicle => Current == Mode.Driving ? _vehicle : null;

        /// <summary>On foot: the vehicle whose door is within reach, the nearest if there are several; otherwise null.</summary>
        public VehicleController Nearby { get; private set; }

        /// <summary>The vehicle he had at the start of the game: his own.</summary>
        public VehicleController FirstVehicle { get; private set; }

        /// <summary>True when the player is on foot and close enough to a vehicle to get in.</summary>
        public bool CanGetIn => Offer == AtTheDoor.GetIn;

        /// <summary>True when the vehicle within reach lies on its side or roof and can be pushed back onto its wheels.</summary>
        public bool CanRight => Offer == AtTheDoor.SetUpright;

        /// <summary>True while the player is pushing a vehicle over.</summary>
        public bool Righting { get; private set; }

        public bool CanGetOut => Vehicle && Alighting.Can(_vehicle.SpeedKmh, WaterAround.Depth(_vehicle.transform.TransformPoint(new Vector3(DoorSide, 1.2f, Seat.z))));

        AtTheDoor Offer
        {
            get
            {
                if (Righting || !FindNearby()) return AtTheDoor.Nothing;
                return Boarding.Offer(Usable(Nearby), VehicleRighting.Overturned(Nearby), _walker.Now == Doing.Walking);
            }
        }

        Vector3 Seat => _cabin ? _cabin.SeatPoint : DefaultSeat;

        float DoorSide => _cabin ? _cabin.DoorSide : VehicleDoors.UsualSide;

        public void Configure(VehicleController vehicle, FollowCamera followCamera, OnFootCamera footCamera)
        {
            _vehicle = vehicle;
            _followCamera = followCamera;
            _footCamera = footCamera;
        }

        /// <summary>Pushes the overturned vehicle within reach back onto its wheels. False if there is none.</summary>
        public bool PushUpright()
        {
            if (!CanRight) return false;
            StartCoroutine(PushOver(Nearby));
            return true;
        }

        /// <summary>Steps out beside the driver's door if the vehicle is nearly stopped and there is room; false if not.</summary>
        public bool GetOut()
        {
            if (!CanGetOut) return false;
            bool upright = _vehicle.transform.up.y > 0.7f;
            float heading = _vehicle.transform.eulerAngles.y;
            foreach (Vector3 beside in VehicleDoors.WaysOut(_vehicle, DoorSide, Seat.z, upright))
            {
                if (!StandsThere(beside, upright, out Vector3 feet)) continue;
                Current = Mode.OnFoot;
                _walker.Teleport(feet, heading);
                Remember(feet, heading);
                Apply();
                return true;
            }

            return false;
        }

        /// <summary>
        /// Gets into the vehicle whose door is within reach. With <paramref name="fromAnywhere"/> and nothing within reach, gets back
        /// into the last vehicle driven wherever it is.
        /// </summary>
        public bool GetIn(bool fromAnywhere = false)
        {
            if (Current != Mode.OnFoot) return false;
            VehicleController target = FindNearby();
            if (!target && fromAnywhere) target = _vehicle;
            return target && Usable(target) && GetInto(target);
        }

        /// <summary>Puts the player at the controls of a particular vehicle from wherever they are (a mission, a recovery, a test).</summary>
        public bool GetInto(VehicleController vehicle)
        {
            if (!vehicle) return false;
            TurnOut(vehicle);
            Take(vehicle);
            Current = Mode.Driving;
            Nearby = null;
            _health.ForgetMotion();
            Apply();
            return true;
        }

        /// <summary>Puts the player on foot somewhere, wherever he was: at the start of the game, or after a cutscene.</summary>
        public void StandAt(Vector3 feet, float heading)
        {
            Current = Mode.OnFoot;
            Nearby = null;
            _walker.Teleport(feet, heading);
            Remember(feet, heading);
            Apply();
        }

        /// <summary>Takes the cameras and controls away from the player (god mode) or gives them back.</summary>
        public void Suspend(bool suspended)
        {
            _suspended = suspended;
            Apply();
        }

        // Not while it burns, and not once it is a wreck.
        static bool Usable(VehicleController v) => !v.TryGetComponent(out VehicleDamage damage) || (!damage.Wrecked && !damage.OnFire);

        // Whoever was driving gets out on the far side and is left standing there.
        static void TurnOut(VehicleController vehicle)
        {
            if (vehicle.TryGetComponent(out TrafficDriver other) && other.enabled) other.GiveUp();
        }

        void Awake()
        {
            FirstVehicle = _vehicle;
            Instance = this;
            _walker = GetComponent<PlayerWalker>();
            _health = GetComponent<PlayerHealth>();
            _body = GetComponent<CharacterController>();
            _controls = GameControls.Instance;
            VehicleController first = _vehicle;
            _vehicle = null;
            Take(first);
            _health.KnockedOut += Apply;
            _health.Restored += ReturnToSafety;
        }

        void Start() => Apply();

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_vehicle && _health) _vehicle.Repositioned -= _health.ForgetMotion;
        }

        void Update()
        {
            if (Vehicle) transform.SetPositionAndRotation(_vehicle.transform.TransformPoint(Seat), Quaternion.Euler(0f, _vehicle.transform.eulerAngles.y, 0f));
            FindNearby();
            bool free = !_suspended && !GameState.MenuOpen && !_health.IsDown && !Righting;
            if (!free || !_controls.EnterExit.WasPressedThisFrame()) return;
            if (Current == Mode.Driving) GetOut();
            else if (!PushUpright()) GetIn();
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            bool drives = Vehicle && _vehicleBody;
            if (drives) _health.FeelVehicle(_vehicleBody.linearVelocity, dt);
            bool safe = drives ? SafeGround.AtTheWheel(_vehicle.AllWheelsGrounded, _vehicle.transform.up.y) : Current == Mode.OnFoot && SafeGround.OnFoot(_walker.Grounded, _walker.WaterDepth);
            if (!_safeGround.Remembers(safe, _health.IsDown, dt)) return;
            Transform where = drives ? _vehicle.transform : transform;
            Remember(where.position, where.eulerAngles.y);
        }

        // Makes a vehicle the player's: its body, its controls and the camera that follows it. The one before is left standing.
        void Take(VehicleController vehicle)
        {
            if (vehicle == _vehicle) return;
            if (_vehicle) _vehicle.Repositioned -= _health.ForgetMotion;
            if (_vehicleInput) _vehicleInput.enabled = false;
            _vehicle = vehicle;
            _vehicleBody = vehicle ? vehicle.GetComponent<Rigidbody>() : null;
            _vehicleInput = vehicle ? vehicle.GetComponent<VehicleInput>() : null;
            _cabin = vehicle ? vehicle.GetComponent<VehicleCabin>() : null;
            if (!vehicle) return;
            BringAlong(vehicle);
            vehicle.Repositioned += _health.ForgetMotion;
            if (_followCamera) _followCamera.SetTarget(vehicle.transform);
        }

        // A vehicle that stood in a square of the world goes with him when he leaves it.
        void BringAlong(VehicleController vehicle)
        {
            if (vehicle.gameObject.scene == gameObject.scene || !Application.isPlaying) return;
            if (WorldStreamer.Instance) WorldStreamer.Instance.Took(vehicle);
            vehicle.transform.SetParent(null, true);
            SceneManager.MoveGameObjectToScene(vehicle.gameObject, gameObject.scene);
        }

        VehicleController FindNearby() => Nearby = Current == Mode.OnFoot ? VehicleDoors.Nearest(transform.position) : null;

        IEnumerator PushOver(VehicleController vehicle)
        {
            Righting = true;
            _walker.Push(true);
            Vector3 from = VehicleRighting.PushFrom(vehicle), start = transform.position, stand = VehicleRighting.Stand(vehicle, from);
            for (float t = 0f; t < StepsUpIn; t += Time.deltaTime)          // up to it, hands on
            {
                Stand(Vector3.Lerp(start, stand, t / StepsUpIn), -from);
                yield return null;
            }

            yield return VehicleRighting.Right(vehicle, PushSeconds, Stand);
            _walker.Push(false);
            Righting = false;
        }

        void Stand(Vector3 at, Vector3 facing)
        {
            _body.enabled = false;
            transform.SetPositionAndRotation(at, Quaternion.LookRotation(facing));
            _body.enabled = Current == Mode.OnFoot;
        }

        // Onto the ground beside the vehicle, or into the water it is in; and there must be room for him.
        bool StandsThere(Vector3 beside, bool upright, out Vector3 feet)
        {
            bool solid = Physics.Raycast(beside, Vector3.down, out RaycastHit ground, 4f, ~0, QueryTriggerInteraction.Ignore) && !ground.collider.attachedRigidbody;
            WayOut way = Alighting.At(solid, _vehicle.transform.position.y - ground.point.y, upright, WaterAround.Depth(beside));
            feet = way == WayOut.Swimming ? WaterAround.Afloat(beside) : ground.point + Vector3.up * 0.05f;
            if (way == WayOut.None) return false;
            Vector3 low = feet + Vector3.up * (_body.radius + 0.1f), high = feet + Vector3.up * (_body.height - _body.radius);
            return !Physics.CheckCapsule(low, high, _body.radius * 0.9f, ~0, QueryTriggerInteraction.Ignore);
        }

        void Remember(Vector3 position, float heading)
        {
            _safeGround.Remembered();
            _safePosition = position;
            _safeHeading = heading;
            _hasSafe = true;
        }

        // One place decides who is switched on, so the pieces can never disagree.
        void Apply()
        {
            bool live = !_suspended, awake = live && !_health.IsDown, driving = Current == Mode.Driving;
            _controls.Mode = driving ? ControlContext.Driving : ControlContext.OnFoot;
            if (_vehicleInput) _vehicleInput.enabled = awake && driving;
            _body.enabled = !driving;
            _walker.enabled = awake && !driving;
            if (_followCamera) _followCamera.enabled = live && driving;
            if (_footCamera) _footCamera.enabled = live && !driving;
        }

        void ReturnToSafety()
        {
            if (!WakesAtHome() && _hasSafe)
            {
                if (Vehicle) _vehicle.Teleport(_safePosition + Vector3.up * 0.4f, Quaternion.Euler(0f, _safeHeading, 0f));
                else _walker.Teleport(_safePosition + Vector3.up * 0.05f, _safeHeading);
            }

            Apply();
        }

        // His vehicle has gone up in flames round him: he wakes at home.
        bool WakesAtHome()
        {
            if (!Vehicle || Usable(_vehicle) || !HomeLife.Home() || !TryGetComponent(out HomeLife life)) return false;
            life.ComeOutOf(HomeLife.Home());
            life.BringVehicleHome();
            return true;
        }
    }
}
