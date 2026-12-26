using UnityEngine;

namespace Idukki.Vehicles
{
    /// <summary>Four-wheel-drive vehicle on WheelColliders: engine torque, speed-sensitive steering, brakes, wheel visuals.</summary>
    [RequireComponent(typeof(Rigidbody), typeof(VehicleInput))]
    public sealed class VehicleController : MonoBehaviour
    {
        [Header("Wheels (front-left, front-right, rear-left, rear-right)")]
        [SerializeField] WheelCollider[] _wheels = new WheelCollider[4];
        [SerializeField] Transform[] _wheelVisuals = new Transform[4];

        [Header("Tuning")]
        [SerializeField] float _motorTorque = 1700f;
        [SerializeField] float _brakeTorque = 4500f;
        [SerializeField] float _maxSteerAngle = 34f;
        [SerializeField] float _topSpeedKmh = 85f;
        [SerializeField] Vector3 _centerOfMass = new Vector3(0f, -0.45f, 0.1f);

        Rigidbody _body; VehicleInput _input;

        public float SpeedKmh => _body ? _body.linearVelocity.magnitude * 3.6f : 0f;

        public void Configure(WheelCollider[] wheels, Transform[] visuals) { _wheels = wheels; _wheelVisuals = visuals; }

        void Awake() { _body = GetComponent<Rigidbody>(); _input = GetComponent<VehicleInput>(); _body.centerOfMass = _centerOfMass; }

        void FixedUpdate()
        {
            float throttle = _input.Throttle, steer = _input.Steer, kmh = SpeedKmh;
            float angle = _maxSteerAngle * Mathf.Lerp(1f, 0.35f, kmh / _topSpeedKmh) * steer;
            _wheels[0].steerAngle = angle; _wheels[1].steerAngle = angle;

            float forward = Vector3.Dot(_body.linearVelocity, transform.forward);
            bool reversingAgainstMotion = (throttle > 0.05f && forward < -1f) || (throttle < -0.05f && forward > 1f);
            float torque = (kmh > _topSpeedKmh || reversingAgainstMotion) ? 0f : throttle * _motorTorque;
            float brake = _input.Handbrake ? _brakeTorque : reversingAgainstMotion ? _brakeTorque * 0.7f : Mathf.Abs(throttle) < 0.05f ? 300f : 0f;
            foreach (var w in _wheels) { w.motorTorque = torque; w.brakeTorque = brake; }
        }

        void Update()
        {
            for (int i = 0; i < _wheels.Length; i++)
            {
                _wheels[i].GetWorldPose(out Vector3 p, out Quaternion q);
                _wheelVisuals[i].SetPositionAndRotation(p, q);
            }
            if (_input.ResetPressedThisFrame) Recover();
        }

        /// <summary>Puts the vehicle upright where it is, for when it rolls over or gets stuck.</summary>
        public void Recover()
        {
            transform.SetPositionAndRotation(transform.position + Vector3.up * 1.5f, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
            _body.linearVelocity = Vector3.zero; _body.angularVelocity = Vector3.zero;
        }
    }
}
