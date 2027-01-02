using UnityEngine;

namespace OpenWorld.Vehicles
{
    /// <summary>
    /// Where a person fits in a vehicle: the driver's seat, where the driver's eyes are, which side the driver steps out on, what the
    /// hands hold, and how far back the outside camera sits. Everything that puts the player in "a vehicle" reads it from here, so a
    /// jeep with its driver on the right and an auto rickshaw with its driver in the middle need no special cases anywhere else.
    /// All positions are in the vehicle's own space (x right, y up, z forward).
    /// </summary>
    public sealed class VehicleCabin : MonoBehaviour
    {
        [SerializeField]
        Vector3 _seatPoint = new Vector3(0.36f, 0.2f, -0.2f);

        [SerializeField]
        Vector3 _bodySeat = new Vector3(0.36f, -0.11f, -0.22f);

        [SerializeField]
        Vector3 _driverEye = new Vector3(0.36f, 0.88f, -0.22f);

        [SerializeField]
        float _doorSide = 1.45f;

        [SerializeField]
        float _chaseDistance = 7.5f;

        [SerializeField]
        float _chasePivotHeight = 1.3f;

        [SerializeField]
        SteeringWheel _steering;

        [SerializeField]
        Vector3 _passengerSeat = new Vector3(-0.36f, -0.11f, -0.22f);

        [Header("Feet: ankles on the floor and pedals, and the height of the floor")]
        [SerializeField]
        Vector3 _leftFoot = new Vector3(0.20f, 0.155f, 0.22f);

        [Header("Feet: ankles on the floor and pedals, and the height of the floor")]
        [SerializeField]
        Vector3 _rightFoot = new Vector3(0.50f, 0.165f, 0.26f);

        [SerializeField]
        float _leftToesUp = 12f;

        [SerializeField]
        float _rightToesUp = 32f;

        [SerializeField]
        float _floor = 0.06f;

        [SerializeField]
        float _bowed; // degrees he bends forward from the hips

        [SerializeField]
        bool _astride;

        /// <summary>Where the player "is" while driving: the middle of the driver's chest, more or less.</summary>
        public Vector3 SeatPoint => _seatPoint;

        /// <summary>Where a seated body's own origin (the ground under its feet when standing) goes so that its hips are on the cushion.</summary>
        public Vector3 BodySeat => _bodySeat;

        /// <summary>The picture is seen from its driver's eye now: whoever keeps the camera says so.</summary>
        public bool LookedOutOf { get; set; }

        public Vector3 DriverEye => _driverEye;

        /// <summary>The same for a passenger, on the kerb side.</summary>
        public Vector3 PassengerSeat => _passengerSeat;

        public void ConfigurePassenger(Vector3 seat) => _passengerSeat = seat;

        /// <summary>Sideways distance from the centre line to where the driver stands after stepping out; positive is the side tried first.</summary>
        public float DoorSide => _doorSide;
        public float ChaseDistance => _chaseDistance;
        public float ChasePivotHeight => _chasePivotHeight;

        /// <summary>The steering wheel or handlebar the driver holds.</summary>
        public SteeringWheel Steering => _steering;

        /// <summary>How far he bends forward from the hips to reach what he holds, in degrees: on a motorcycle the bar lies far before him.</summary>
        public float Bowed => _bowed;

        /// <summary>He sits with a leg on either side.</summary>
        public bool Astride => _astride;

        /// <param name="bowed">How far he bends forward to the bar, in degrees.</param>
        public void ConfigureAstride(float bowed)
        {
            _astride = true;
            _bowed = bowed;
        }

        /// <summary>Height of the cabin floor. Nothing of a seated person may be below it.</summary>
        public float Floor => _floor;

        /// <summary>Where a seated driver's ankle goes, and how far the toes point up (degrees): the left foot rests, the right one works the pedals.</summary>
        public Vector3 Foot(bool left, out float toesUp)
        {
            toesUp = left ? _leftToesUp : _rightToesUp;
            return left ? _leftFoot : _rightFoot;
        }

        public void ConfigureFeet(Vector3 left, float leftToesUp, Vector3 right, float rightToesUp, float floor)
        {
            _leftFoot = left;
            _leftToesUp = leftToesUp;
            _rightFoot = right;
            _rightToesUp = rightToesUp;
            _floor = floor;
        }

        public void Configure(
            Vector3 seatPoint,
            Vector3 bodySeat,
            Vector3 driverEye,
            float doorSide,
            float chaseDistance,
            float chasePivotHeight,
            SteeringWheel steering
        )
        {
            _seatPoint = seatPoint;
            _bodySeat = bodySeat;
            _driverEye = driverEye;
            _doorSide = doorSide;
            _chaseDistance = chaseDistance;
            _chasePivotHeight = chasePivotHeight;
            _steering = steering;
        }
    }
}
