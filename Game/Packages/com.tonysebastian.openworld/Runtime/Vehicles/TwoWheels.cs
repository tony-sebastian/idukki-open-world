using OpenWorld.Rules.Vehicles;
using UnityEngine;

namespace OpenWorld.Vehicles
{
    /// <summary>
    /// The parts of a vehicle on two wheels that others have not: what holds it up (the rule: Rules/Vehicles/Balance), the fork that gives with the front
    /// wheel, and the stand. The wheels, the engine and the steering are VehicleController's, as in every other vehicle.
    /// </summary>
    [RequireComponent(typeof(VehicleController), typeof(Rigidbody))]
    public sealed class TwoWheels : MonoBehaviour
    {
        const float Swings = 260f; // degrees a second, the stand

        [SerializeField]
        WheelCollider _front;

        [SerializeField]
        Transform _legs; // slide in the fork, along its own axis; the front wheel hangs in them

        [SerializeField]
        Transform _frontWheel;

        [SerializeField]
        Transform _stand;

        [SerializeField]
        Collider _foot; // of the stand: what the machine rests on. Under way it is not there

        [SerializeField]
        float _standUp = 82f;

        // How hard it is to turn with a man on it, about its breadth, height and length, in kg m2. By its narrow boxes alone it would spin like a stick.
        static readonly Vector3 s_turns = new Vector3(32f, 28f, 12f);
        const float FeetHold = 9f; // against turning on the spot, a second

        readonly Balance _balance = new Balance();
        VehicleController _it;
        Rigidbody _body;
        Vector3 _legsRest;
        float _wheelRest;
        float _spun;
        float _stands;

        /// <summary>1 while the rider's feet are on the ground, 0 on the rests.</summary>
        public float FeetDown => _balance.FeetDown;

        /// <summary>How far it leans, in degrees; right is more than nothing.</summary>
        public float Lean => Mathf.Asin(Mathf.Clamp(-transform.right.y, -1f, 1f)) * Mathf.Rad2Deg;

        public void Configure(WheelCollider front, Transform legs, Transform frontWheel, Transform stand, Collider foot)
        {
            _front = front;
            _legs = legs;
            _frontWheel = frontWheel;
            _stand = stand;
            _foot = foot;
        }

        void Awake()
        {
            _it = GetComponent<VehicleController>();
            _body = GetComponent<Rigidbody>();
            _body.inertiaTensorRotation = Quaternion.identity;
            _body.inertiaTensor = s_turns;
            _legsRest = _legs.localPosition;
            _wheelRest = _front.transform.localPosition.y - _front.suspensionDistance * (1f - _front.suspensionSpring.targetPosition);
        }

        void FixedUpdate()
        {
            Vector3 ahead = transform.forward;
            float speed = Vector3.Dot(_body.linearVelocity, ahead);
            float bend = Balance.ForTheBend(speed, _it.SteerAngle, _it.Wheelbase);
            float turning = -Vector3.Dot(_body.angularVelocity, ahead);
            float push = _balance.Step(_it.Occupied, speed, bend, Lean, turning, _front.isGrounded, _foot.enabled, Time.fixedDeltaTime);
            if (!_body.IsSleeping())
            {
                // It tips over the line on which its tyres stand, not about its own middle: the middle goes aside with it. Left to the tyres' grip alone
                // that has to come through in one step, and it began to shake itself to pieces.
                float high = _front.isGrounded ? _body.centerOfMass.y - (_wheelRest - _front.radius) : 0f;
                _body.AddTorque(-ahead * push, ForceMode.Acceleration);
                _body.AddForce(transform.right * (push * high), ForceMode.Acceleration);
                Rest();
            }
        }

        // What he does with the stand, and his feet when they are down: they do not let it turn on the spot.
        void Rest()
        {
            _foot.enabled = _balance.StandDown && _stands <= 0f;
            float spins = Vector3.Dot(_body.angularVelocity, transform.up);
            _body.AddTorque(transform.up * (-spins * FeetHold * _balance.FeetDown), ForceMode.Acceleration);
        }

        void Update()
        {
            _front.GetWorldPose(out Vector3 at, out _);
            float up = transform.InverseTransformPoint(at).y - _wheelRest;
            _legs.localPosition =
                _legsRest + _legs.localRotation * Vector3.up * (up / Mathf.Max(0.5f, (_legs.localRotation * Vector3.up).y));
            _spun = Mathf.Repeat(_spun + _front.rpm * 6f * Time.deltaTime, 360f);
            _frontWheel.localRotation = Quaternion.Inverse(_legs.localRotation) * Quaternion.Euler(_spun, 0f, 0f);
            _stands = Mathf.MoveTowards(_stands, _balance.StandDown ? 0f : _standUp, Swings * Time.deltaTime);
            _stand.localRotation = Quaternion.Euler(_stands, 0f, 0f);
        }
    }
}
