using Idukki.Rules.Home;
using OpenWorld.Cameras;
using OpenWorld.Controls;
using OpenWorld.Core;
using OpenWorld.Player;
using OpenWorld.Rules.OnFoot;
using OpenWorld.Rules.Vehicles;
using OpenWorld.Vehicles;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>
    /// Where the player is: at the wheel or on foot. It owns getting in and out, hands the cameras and controls to whichever applies,
    /// tells the player's health what the body is going through, and puts the player back somewhere safe after a knock-out. This
    /// object's position is always the player's position, in a vehicle or out of it. When he may get in or out, and which place counts as
    /// safe, and who is switched on, are rules (Rules/Vehicles: Boarding, Alighting; Rules/Home: SafeGround; Rules/OnFoot: InCharge). Its parts are in
    /// SessionParts.
    /// </summary>
    [RequireComponent(typeof(PlayerWalker), typeof(PlayerHealth), typeof(CharacterController))]
    public sealed partial class PlayerSession : MonoBehaviour
    {
        [SerializeField]
        VehicleController _vehicle;

        [SerializeField]
        FollowCamera _followCamera;

        [SerializeField]
        OnFootCamera _footCamera;

        readonly LastSafePlace _safe = new LastSafePlace();
        PlayerWalker _walker;
        PlayerHealth _health;
        CharacterController _body;
        GameControls _controls;
        PlayersVehicle _his;
        WakingUp _waking;
        DoorOut _door;
        PushingUpright _pushing;
        readonly GettingOn _on = new GettingOn();
        LeavingIt _leaving;
        ComingOff _off;
        bool _suspended;

        public enum Mode
        {
            Driving,
            OnFoot,
        }

        [AutoStaticsCleanup]
        public static PlayerSession Instance { get; private set; }

        public Mode Current { get; private set; } = Mode.Driving;

        /// <summary>The vehicle the player is driving; null on foot.</summary>
        public VehicleController Vehicle => Current == Mode.Driving ? His : null;

        /// <summary>On foot: the vehicle whose door is within reach, the nearest if there are several; otherwise null.</summary>
        public VehicleController Nearby { get; private set; }

        /// <summary>The vehicle he had at the start of the game: his own.</summary>
        public VehicleController FirstVehicle => _vehicle;

        /// <summary>True when the player is on foot and close enough to a vehicle to get in.</summary>
        public bool CanGetIn => Offer == AtTheDoor.GetIn;

        /// <summary>True when the vehicle within reach lies on its side or roof and can be pushed back onto its wheels.</summary>
        public bool CanRight => Offer == AtTheDoor.SetUpright;

        /// <summary>True while the player is pushing a vehicle over.</summary>
        public bool Righting => _pushing is { Goes: true };

        /// <summary>He sits in one. He is never locked in: out of one that goes or flies he leaps.</summary>
        public bool CanGetOut => Vehicle;

        // Before play, in the editor and its tests, the one he will start with.
        VehicleController His => _his == null ? _vehicle : _his.It;

        AtTheDoor Offer
        {
            get
            {
                if (Righting || !FindNearby())
                {
                    return AtTheDoor.Nothing;
                }

                return Boarding.Offer(PlayersVehicle.Usable(Nearby), VehicleRighting.Overturned(Nearby), _walker.Now == Doing.Walking);
            }
        }

        public void Configure(VehicleController vehicle, FollowCamera followCamera, OnFootCamera footCamera)
        {
            _vehicle = vehicle;
            _followCamera = followCamera;
            _footCamera = footCamera;
        }

        /// <summary>Pushes the overturned vehicle within reach back onto its wheels. False if there is none.</summary>
        public bool PushUpright()
        {
            if (!CanRight)
            {
                return false;
            }

            StartCoroutine(_pushing.Push(Nearby));
            return true;
        }

        /// <summary>
        /// Leaves the vehicle in the way there is now: steps out, swims out, or leaps off with its speed. False only where there is no room at all.
        /// </summary>
        public bool GetOut()
        {
            return CanGetOut && _leaving.Goes(_his);
        }

        /// <summary>
        /// Gets into the vehicle whose door is within reach. With <paramref name="fromAnywhere"/> and nothing within reach, gets back
        /// into the last vehicle driven wherever it is.
        /// </summary>
        public bool GetIn(bool fromAnywhere = false)
        {
            if (Current != Mode.OnFoot)
            {
                return false;
            }

            VehicleController target = FindNearby();
            if (!target && fromAnywhere)
            {
                target = _his.It;
            }

            return PlayersVehicle.Usable(target) && GetInto(_on.Asks(target));
        }

        /// <summary>Puts the player at the controls of a particular vehicle from wherever they are (a mission, a recovery, a test).</summary>
        public bool GetInto(VehicleController vehicle)
        {
            if (!vehicle)
            {
                return false;
            }

            _his.Take(vehicle);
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
            _safe.Remember(feet, heading);
            Apply();
        }

        /// <summary>Takes the cameras and controls away from the player (god mode) or gives them back.</summary>
        public void Suspend(bool suspended)
        {
            _suspended = suspended;
            Apply();
        }

        void Awake()
        {
            Instance = this;
            _walker = GetComponent<PlayerWalker>();
            _health = GetComponent<PlayerHealth>();
            _body = GetComponent<CharacterController>();
            _controls = GameControls.Instance;
            _door = new DoorOut(_body);
            _pushing = new PushingUpright(_walker, Stand);
            _leaving = new LeavingIt(_door, _walker, StandAt);
            _off = new ComingOff(_door, _walker, StandAt);
            _his = new PlayersVehicle(gameObject, _followCamera, _health.ForgetMotion);
            _his.Take(_vehicle);
            _waking = new WakingUp(_walker, _safe);
            _health.KnockedOut += Apply;
            _health.Restored += ReturnToSafety;
            Him.IsHere(this);
        }

        void Start() => Apply();

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            Him.IsGone(this);
            _his.Leave();
        }

        void Update()
        {
            if (Vehicle)
            {
                transform.SetPositionAndRotation(_his.SeatInTheWorld, Quaternion.Euler(0f, _his.Heading, 0f));
                _walker.Breathes(Alighting.HeadIsUnder(WaterAround.Under(transform.position)), Time.deltaTime);
            }

            _off.Step(_his, Vehicle, Time.deltaTime);
            FindNearby();
            GetInto(_on.Now(Nearby));
            if (InCharge.MayGetInOrOut(_suspended, GameState.MenuOpen, _health.IsDown, Righting))
            {
                InOrOut(_controls.EnterExit.WasPressedThisFrame(), _controls.EnterExit.IsPressed());
            }
        }

        void InOrOut(bool pressed, bool holds)
        {
            if (Current == Mode.Driving)
            {
                _leaving.Asked(_his, pressed, holds, Time.deltaTime);
            }
            else if (pressed && !PushUpright())
            {
                GetIn();
            }
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            VehicleController drives = Vehicle;
            if (drives)
            {
                _health.FeelVehicle(_his.Body.linearVelocity, dt);
            }

            _safe.Step(IsSafe(drives), _health.IsDown, drives ? drives.transform : transform, dt);
        }

        bool IsSafe(VehicleController drives)
        {
            if (drives)
            {
                return SafeGround.AtTheWheel(drives.AllWheelsGrounded, drives.transform.up.y);
            }

            return SafeGround.OnFoot(_walker.Grounded, _walker.WaterDepth);
        }

        VehicleController FindNearby() => Nearby = Current == Mode.OnFoot ? VehicleDoors.Nearest(transform.position) : null;

        void Stand(Vector3 at, Vector3 facing)
        {
            _body.enabled = false;
            transform.SetPositionAndRotation(at, Quaternion.LookRotation(facing));
            _body.enabled = Current == Mode.OnFoot;
        }

        void Apply()
        {
            bool driving = Current == Mode.Driving;
            var now = new InCharge(driving, _suspended, _health.IsDown);
            _controls.Mode = driving ? ControlContext.Driving : ControlContext.OnFoot;
            _his.Answers(now.Wheel);
            _body.enabled = now.Body;
            _walker.enabled = now.Legs;
            Switch(_followCamera, now.RoadCamera);
            Switch(_footCamera, now.FootCamera);
        }

        static void Switch(Behaviour part, bool on)
        {
            if (part)
            {
                part.enabled = on;
            }
        }

        void ReturnToSafety()
        {
            _waking.Up(Vehicle);
            Apply();
        }
    }
}
