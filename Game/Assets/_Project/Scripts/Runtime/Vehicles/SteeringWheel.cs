using UnityEngine;

namespace Idukki.Vehicles
{
    /// <summary>
    /// Turns the steering wheel the driver sees by what the front wheels are actually doing, through the steering box's ratio: the
    /// wheel in the cabin and the wheels on the road can never disagree. Sits on the wheel object, whose local Z axis is the column.
    /// </summary>
    public sealed class SteeringWheel : MonoBehaviour
    {
        [SerializeField] VehicleController _vehicle;
        [SerializeField] float _ratio = 15f;          // degrees of steering wheel per degree of road wheel (about 3.5 turns lock to lock)

        Quaternion _rest;

        public void Configure(VehicleController vehicle) => _vehicle = vehicle;

        /// <summary>Steering wheel angle in degrees for a road wheel angle; positive is clockwise as the driver sees it (a right turn).</summary>
        public static float WheelAngle(float roadWheelDegrees, float ratio) => roadWheelDegrees * ratio;

        void Awake() => _rest = transform.localRotation;

        void LateUpdate()
        {
            if (_vehicle) transform.localRotation = _rest * Quaternion.Euler(0f, 0f, -WheelAngle(_vehicle.SteerAngle, _ratio));
        }
    }
}
