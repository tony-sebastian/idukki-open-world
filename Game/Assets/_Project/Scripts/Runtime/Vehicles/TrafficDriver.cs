using Idukki.Rules.Vehicles;
using UnityEngine;

namespace Idukki.Vehicles
{
    /// <summary>
    /// Drives a vehicle along the roads as people here do: keeps left, slows for bends, does not run into what is ahead, sounds the horn at whoever
    /// stands in the way. It works the same pedals and wheel as the player, so the vehicle weighs, climbs, slides and crashes like his.
    /// How he drives is the rules' (AtTheWheel, Patience); the road before him is <see cref="RoadAhead"/>.
    /// </summary>
    [RequireComponent(typeof(VehicleController), typeof(VehicleInput))]
    public sealed class TrafficDriver : MonoBehaviour
    {
        const float SeesEvery = 0.12f, HuntKmh = 58f, RouteEvery = 2.5f;

        [SerializeField] GameObject _driver, _onFoot;       // the body in the seat, and the same person standing
        [SerializeField] float _cruiseKmh = 34f, _halfLength = 1.8f, _halfWidth = 0.8f;
        [SerializeField] bool _bus;

        readonly RaycastHit[] _seen = new RaycastHit[12];
        readonly BusService _service = new BusService();
        VehicleController _vehicle;
        VehicleInput _input;
        Rigidbody _body;
        RoadAhead _road;
        Patience _patience = new Patience();
        Vector3 _spot;
        float _look, _clear = 99f, _route, _turned;
        bool _meets, _parked;

        public float NeedsHalfWidth => _bus ? 2.7f : 2.2f;

        /// <summary>Standing at a bus stop.</summary>
        public bool AtStop => _service.AtStop;

        public bool Driving => _driver && _driver.activeSelf;

        /// <summary>Seconds it has been trying to go and not moving.</summary>
        public float StuckFor => _patience.StuckFor;

        /// <summary>How far he is off the line he means to keep, in metres. For tests.</summary>
        public float OffLine => _road.Off(transform.position);

        public bool Lost => _road.Count < 4;

        /// <summary>What he is about, in a line. For tests.</summary>
        public string State => $"at {transform.position:0}, {_vehicle.SpeedKmh:0} km/h, {_road.Count} points ahead, off his line by {OffLine:0.0} m, "
            + $"clear for {_clear:0.0} m{(_meets ? " and meets somebody" : "")}, blocked {_patience.BlockedFor:0.0} s, stuck {StuckFor:0.0} s, "
            + $"backs {_patience.Backs}, over {_patience.Over:0.0}, at the edge {_patience.Edge:0.0}, heading {transform.eulerAngles.y:0}, spot {_spot:0} at {_turned:0} degrees";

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
            _patience = new Patience();
            _road.Over = _road.Edge = 0f;
            _road.Begin(at, towards, seed);
            _clear = 99f;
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
            var player = Player.PlayerSession.Instance;
            float side = player && transform.InverseTransformPoint(player.transform.position).x > 0f ? -1f : 1f;
            Vector3 beside = transform.TransformPoint(new Vector3(side * (_halfWidth + 0.9f), 0f, 0f));
            if (_onFoot) Instantiate(_onFoot, beside, Quaternion.Euler(0f, transform.eulerAngles.y + side * -90f, 0f));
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
        }

        void FixedUpdate()
        {
            if (_parked) _input.Drive(0f, 0f, true, false);
            else if (_input.Autopilot && _road.Count >= 2) Drive(Time.fixedDeltaTime);
        }

        void Drive(float dt)
        {
            float speed = Vector3.Dot(_body.linearVelocity, transform.forward);
            KnowTheRoad(dt);
            Vector3 to = Aim(speed);
            float steer = AtTheWheel.Steer(_turned, to.magnitude, _vehicle.Wheelbase, _vehicle.LockNow), wanted = Wanted(dt);
            if (AtStop)
            {
                _patience.Waits();
                _input.Drive(0f, steer, true, false);
                return;
            }

            _look -= dt;
            if (_look <= 0f) See(speed);
            wanted = Mathf.Min(wanted, AtTheWheel.ToStandWithin(_clear - AtTheWheel.Gap));
            _patience.Step(dt, _clear, _meets, speed, _turned, to.magnitude);
            _road.Over = _patience.Over;
            _road.Edge = _patience.Edge;
            if (_patience.Backs) _input.Drive(-0.6f, -steer, false, false);
            else _input.Drive(AtTheWheel.Pedal(wanted, speed), steer, AtTheWheel.Stands(wanted, speed), _patience.Hoots);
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
            if (Hunting == null || _road.Count < 6) _road.GoOn();
        }

        // The spot on the lane he steers for, further off the faster he goes; from him to it, on the level.
        Vector3 Aim(float speed)
        {
            Vector3 me = transform.position, nose = transform.forward;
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
            if (Hunting is { } prey) wanted = Mathf.Min(wanted, AtTheWheel.BehindHisMan(Vector2.Distance(new Vector2(prey.x, prey.z), new Vector2(me.x, me.z))));
            bool ends = Hunting == null ? _road.Ends : _road.Count < 6;
            if (ends) wanted = Mathf.Min(wanted, AtTheWheel.ToStandWithin(Vector3.Distance(me, _road.Point(_road.Count - 1)) - 4f));
            return _bus ? Mathf.Min(wanted, _service.Speed(transform, _vehicle.SpeedKmh, dt)) : wanted;
        }

        // The nearest thing in the way within stopping distance. The road itself and what grows beside it do not count.
        void See(float speed)
        {
            _look = SeesEvery;
            _clear = 99f;
            _meets = false;
            Vector3 from = transform.TransformPoint(new Vector3(0f, 0.35f, _halfLength * 0.5f)), way = _spot - transform.position;
            way.y = transform.forward.y * way.magnitude;
            float far = AtTheWheel.Looks(speed, _halfLength);
            int n = Physics.SphereCastNonAlloc(from, _halfWidth * 0.8f, way.normalized, _seen, far, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                // Walls and trees are beside the road, and his line keeps him off them.
                Rigidbody other = _seen[i].collider.attachedRigidbody;
                bool moves = other ? other != _body : _seen[i].collider is CharacterController;
                if (!moves || _seen[i].distance <= 0f || _seen[i].normal.y > 0.5f) continue;
                float along = other && !other.isKinematic ? Vector3.Dot(other.linearVelocity, transform.forward) : 0f;
                float gap = _seen[i].distance - _halfLength * 0.5f + Mathf.Max(0f, along) * 0.8f;
                if (gap >= _clear) continue;
                _clear = gap;
                _meets = other && ComesTowards(other);
            }
        }

        // Somebody drives it, the other way. One that is parked facing him is only a thing.
        bool ComesTowards(Rigidbody other)
        {
            bool driven = other.TryGetComponent(out VehicleInput input) && input.enabled;
            return driven && Vector3.Dot(other.transform.forward, transform.forward) < -0.3f;
        }
    }
}
