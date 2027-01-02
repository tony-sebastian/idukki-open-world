using OpenWorld.Core;
using OpenWorld.Rules.Vehicles;
using UnityEngine;

namespace OpenWorld.Vehicles
{
    /// <summary>
    /// Drives a vehicle along the roads as people here do: keeps left, slows for bends, does not run into what is ahead, sounds the horn at whoever
    /// stands in the way. It works the same pedals and wheel as the player, so the vehicle weighs, climbs, slides and crashes like his.
    /// How he drives is the rules' (AtTheWheel, Patience); the road before him is <see cref="RoadAhead"/>.
    /// </summary>
    [RequireComponent(typeof(VehicleController), typeof(VehicleInput))]
    public sealed class TrafficDriver : MonoBehaviour
    {
        const float SeesEvery = 0.12f;
        const float HuntKmh = 58f;
        const float RouteEvery = 2.5f;

        [SerializeField]
        GameObject _driver;

        [SerializeField]
        GameObject _onFoot; // the body in the seat, and the same person standing

        [SerializeField]
        float _cruiseKmh = 34f;

        [SerializeField]
        float _halfLength = 1.8f;

        [SerializeField]
        float _halfWidth = 0.8f;

        [SerializeField]
        bool _bus;

        readonly BusService _service = new BusService();
        VehicleController _vehicle;
        VehicleInput _input;
        Rigidbody _body;
        RoadAhead _road;
        EyesAhead _eyes;
        HeComesToIt _heComes;
        Patience _patience = new Patience();
        Vector3 _spot;
        float _look;
        float _route;
        float _turned;
        bool _parked;

        public float NeedsHalfWidth => _bus ? 2.7f : 2.2f;

        /// <summary>Standing at a bus stop.</summary>
        public bool AtStop => _service.AtStop;

        public bool Driving => _driver && _driver.activeSelf;

        /// <summary>Seconds it has been trying to go and not getting on, backing off and trying again included.</summary>
        public float StuckFor => _patience.NowhereFor;

        /// <summary>How far he is off the line he means to keep, in metres. For tests.</summary>
        public float OffLine => _road.Off(transform.position);

        /// <summary>The spot on his lane so many metres on. For tests.</summary>
        public Vector3 LaneAhead(float metres) => _road.Spot(transform.position, metres);

        public bool Lost => _road.Count < 4;

        /// <summary>What he is about, in a line. For tests.</summary>
        public string State =>
            $"at {transform.position:0}, {_vehicle.SpeedKmh:0} km/h, {_road.Count} points ahead, off his line by {OffLine:0.0} m, "
            + $"clear for {_eyes.Clear:0.0} m before {_eyes.Before}{(_eyes.Meets ? ", who meets him" : "")}, "
            + $"blocked {_patience.BlockedFor:0.0} s, stuck {StuckFor:0.0} s, "
            + $"backs {_patience.Backs}, over {_patience.Over:0.0}, at the edge {_patience.Edge:0.0}, heading "
            + $"{transform.eulerAngles.y:0}, spot {_spot:0} at {_turned:0} degrees";

        /// <summary>Whom he is after, if anybody: he then takes the shortest way there, and faster than others drive.</summary>
        public Vector3? Hunting { get; set; }

        /// <summary>A bus: keeps to roads wide enough for it and stops at the shelters.</summary>
        public void MakeBus() => _bus = true;

        /// <summary>Stops where he is, and nobody sits in it any more.</summary>
        public void Park()
        {
            _driver.SetActive(false);
            _parked = true;
        }

        public void Configure(GameObject driver, GameObject onFoot, float cruiseKmh, float halfLength, float halfWidth)
        {
            _driver = driver;
            _onFoot = onFoot;
            _cruiseKmh = cruiseKmh;
            _halfLength = halfLength;
            _halfWidth = halfWidth;
        }

        /// <summary>Sets off from a point of the road towards the next one.</summary>
        public void SetOff(int at, int towards, int seed)
        {
            _patience = new Patience(Temper.Of(seed, _bus));
            _road.Over = _road.Edge = 0f;
            _road.Begin(at, towards, seed);
            _eyes.Forget();
            Quaternion heading = Quaternion.LookRotation(_road.Point(1) - _road.Point(0));
            float floor = GetComponent<VehicleCabin>().Floor < 0f ? 0.45f : 0.62f;
            _vehicle.Teleport(_road.Lane(0) + heading * Vector3.up * floor, heading);
            _driver.SetActive(true);
            _input.Autopilot = true;
            _input.enabled = true;
            _body.linearVelocity = heading * Vector3.forward * (_cruiseKmh / 3.6f * 0.6f);
        }

        /// <summary>He gets out on the side away from the player and leaves it to him.</summary>
        public void GiveUp()
        {
            float side = Him.Here != null && transform.InverseTransformPoint(Him.Here.At).x > 0f ? -1f : 1f;
            Vector3 beside = transform.TransformPoint(new Vector3(side * (_halfWidth + 0.9f), 0f, 0f));
            if (_onFoot)
            {
                Instantiate(_onFoot, beside, Quaternion.Euler(0f, transform.eulerAngles.y + side * -90f, 0f));
            }

            _driver.SetActive(false);
            _input.Autopilot = false;
            _input.enabled = false;
            enabled = false;
        }

        void Awake()
        {
            _vehicle = GetComponent<VehicleController>();
            _input = GetComponent<VehicleInput>();
            _body = GetComponent<Rigidbody>();
            _road = new RoadAhead(_halfWidth);
            _eyes = new EyesAhead(_body, _halfLength, _halfWidth);
            _heComes = new HeComesToIt(transform, _halfLength, _halfWidth);
        }

        void FixedUpdate()
        {
            if (_parked)
            {
                _input.Drive(0f, 0f, true, false);
            }
            else if (_input.Autopilot && _road.Count >= 2)
            {
                Drive(Time.fixedDeltaTime);
            }
        }

        void Drive(float dt)
        {
            float speed = Vector3.Dot(_body.linearVelocity, transform.forward);
            KnowTheRoad(dt);
            Vector3 to = Aim(speed);
            float steer = AtTheWheel.Steer(_turned, to.magnitude, _vehicle.Wheelbase, _vehicle.LockNow);
            float wanted = Wanted(dt);
            if (AtStop || (Hunting == null && _heComes.Waits(speed, dt)))
            {
                _patience.Waits();
                _input.Drive(0f, steer, true, false);
                return;
            }

            _look -= dt;
            if (_look <= 0f)
            {
                _look = SeesEvery;
                Looks(speed);
            }

            wanted = Mathf.Min(wanted, _patience.AtMost, AtTheWheel.ToStandWithin(_eyes.Clear - AtTheWheel.Gap));
            _patience.Step(dt, _eyes.Clear, _eyes.Meets, speed, _turned, to.magnitude);
            _eyes.AskForRoom(_patience.Hoots);
            _road.Over = _patience.Over;
            _road.Edge = _patience.Edge;
            _input.Drive(
                _patience.Pedal(wanted, speed),
                _patience.Backs ? -steer : steer,
                _patience.Stands(wanted, speed),
                _patience.Hoots
            );
        }

        void Looks(float speed)
        {
            _eyes.Look(_spot, _road.Spot(transform.position, AtTheWheel.Looks(speed, _halfLength)), speed);
            _patience.Somebody = _eyes.Somebody;
            _patience.Shovable = _eyes.Shovable;
            if (speed < 1f)
            {
                _patience.RoomBehind = _eyes.RoomBehind();
                _patience.OtherSideFree = _eyes.OtherSideFree();
            }
        }

        void KnowTheRoad(float dt)
        {
            _route -= dt;
            if (Hunting is { } him && _route <= 0f)
            {
                _route = RouteEvery;
                _road.Follow(him, transform, _vehicle.SpeedKmh);
            }

            _road.Pass(transform.position);
            if (Hunting == null || _road.Count < 6)
            {
                _road.GoOn();
            }
        }

        // The spot on the lane he steers for, further off the faster he goes; from him to it, on the level.
        Vector3 Aim(float speed)
        {
            Vector3 me = transform.position;
            Vector3 nose = transform.forward;
            _spot = _road.Spot(me, AtTheWheel.Reach(speed));
            var to = new Vector3(_spot.x - me.x, 0f, _spot.z - me.z);
            _turned = Vector3.SignedAngle(new Vector3(nose.x, 0f, nose.z), to, Vector3.up);
            return to;
        }

        // How fast he would like to be: the bends, the end of the road, the man he is after, the next stop.
        float Wanted(float dt)
        {
            Vector3 me = transform.position;
            float wanted = (Hunting != null ? HuntKmh : _cruiseKmh) / 3.6f * Mathf.Lerp(1f, VehicleSpec.ClimbSpeed, _vehicle.ClimbHelp);
            wanted = Mathf.Min(wanted, _road.ForTheBends(), AtTheWheel.WhileTurning(_turned));
            if (Hunting is { } prey)
            {
                wanted = Mathf.Min(wanted, AtTheWheel.BehindHisMan(Vector2.Distance(new Vector2(prey.x, prey.z), new Vector2(me.x, me.z))));
            }

            bool ends = Hunting == null ? _road.Ends : _road.Count < 6;
            if (ends)
            {
                wanted = Mathf.Min(wanted, AtTheWheel.ToStandWithin(Vector3.Distance(me, _road.Point(_road.Count - 1)) - 4f));
            }

            return _bus ? Mathf.Min(wanted, _service.Speed(transform, _vehicle.SpeedKmh, dt)) : wanted;
        }
    }
}
