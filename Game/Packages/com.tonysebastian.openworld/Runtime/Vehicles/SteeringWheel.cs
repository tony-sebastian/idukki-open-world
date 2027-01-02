using UnityEngine;

namespace OpenWorld.Vehicles
{
    /// <summary>
    /// Turns what the driver holds (a steering wheel, or a handlebar and the fork under it) by what the steered wheels are actually
    /// doing, so the controls in the cabin and the wheels on the road can never disagree. It also says where the driver's hands go.
    /// A steering wheel sits on a column and turns about its own Z axis through the steering box's ratio; its rim slides through the
    /// hands on a big turn. A handlebar turns about the upright axis one for one, and the hands stay on its grips.
    /// </summary>
    public sealed class SteeringWheel : MonoBehaviour
    {
        [SerializeField]
        VehicleController _vehicle;

        [SerializeField]
        float _ratio = 15f; // degrees here per degree of road wheel (a jeep's steering box: about 3.5 turns lock to lock)

        [SerializeField]
        Vector3 _axis = Vector3.forward;

        [SerializeField]
        float _sense = -1f; // a wheel facing the driver turns clockwise (negative about its Z) for a right turn

        [Header("Where the hands go")]
        [SerializeField]
        bool _gripsTurnWithIt; // handlebar grips; false for a rim that slides through the hands

        [SerializeField]
        Vector3 _rightGrip = new Vector3(0.2f, 0f, -0.045f); // handlebar: the right wrist, in this object's space

        [SerializeField]
        float _gripRadius = 0.2f;

        [SerializeField]
        float _gripTowardsDriver = 0.075f;

        [SerializeField]
        float _handsFollow = 55f; // rim: see RimGrip

        static readonly Vector3 s_fromTheWrist = new Vector3(0f, 0.0095f, 0.0695f); // to the middle of the rubber (Tools/blender/make_auto.py)

        Quaternion _rest;

        public void Configure(VehicleController vehicle) => _vehicle = vehicle;

        public void ConfigureRim(float radius) => _gripRadius = radius;

        /// <summary>Sets this up as a handlebar (or anything else that turns one for one about the upright axis).</summary>
        /// <param name="axis">What it turns about, if not the upright: the head of a motorcycle leans back.</param>
        public void ConfigureHandlebar(VehicleController vehicle, Vector3 rightGrip, Vector3? axis = null)
        {
            _vehicle = vehicle;
            _ratio = 1f;
            _axis = axis ?? Vector3.up;
            _sense = 1f;
            _gripsTurnWithIt = true;
            _rightGrip = rightGrip;
        }

        /// <summary>Steering wheel angle in degrees for a road wheel angle; positive is clockwise as the driver sees it (a right turn).</summary>
        public static float WheelAngle(float roadWheelDegrees, float ratio) => roadWheelDegrees * ratio;

        /// <summary>
        /// Where a wrist goes to hold a steering wheel's rim at nine or three, in the column's space (wheel in the XY plane, facing the
        /// driver along -Z). The hands go round with the rim for <paramref name="follow"/> degrees and then let it slide.
        /// </summary>
        public static Vector3 RimGrip(bool left, float wheelAngle, float follow, float radius, float towardsDriver)
        {
            float turn = Mathf.Clamp(-wheelAngle, -follow, follow); // the wheel object turns by minus the clockwise angle about its Z
            return Quaternion.Euler(0f, 0f, turn) * new Vector3(left ? -radius : radius, 0f, -towardsDriver);
        }

        /// <summary>Where the driver's left or right wrist should be, in the world, right now.</summary>
        public Vector3 GripWorld(bool left)
        {
            if (_gripsTurnWithIt)
            {
                return transform.TransformPoint(left ? new Vector3(-_rightGrip.x, _rightGrip.y, _rightGrip.z) : _rightGrip);
            }

            Transform column = transform.parent ? transform.parent : transform;
            return column.TransformPoint(
                RimGrip(left, _vehicle ? WheelAngle(_vehicle.SteerAngle, _ratio) : 0f, _handsFollow, _gripRadius, _gripTowardsDriver)
            );
        }

        /// <summary>The middle of what he holds there: of the rim itself, or of the rubber on the bar.</summary>
        public Vector3 Held(bool left)
        {
            if (_gripsTurnWithIt)
            {
                Vector3 middle = _rightGrip + s_fromTheWrist;
                return transform.TransformPoint(left ? new Vector3(-middle.x, middle.y, middle.z) : middle);
            }

            Transform column = transform.parent ? transform.parent : transform;
            return column.TransformPoint(
                RimGrip(left, _vehicle ? WheelAngle(_vehicle.SteerAngle, _ratio) : 0f, _handsFollow, _gripRadius, 0f)
            );
        }

        /// <summary>How the hand lies there: which way the fingers reach over the rim or the grip, and which way the thumb's side looks (along the rim,
        /// upwards; on a handlebar inwards).</summary>
        /// <summary>Bars that are held like a bicycle's, not a rim.</summary>
        public bool GripsTurn => _gripsTurnWithIt;

        public void GripLie(bool left, out Vector3 fingers, out Vector3 thumb)
        {
            if (_gripsTurnWithIt)
            { // On an auto the left grip is the gear change: the hand twists it, up to its stop and back.
                float change = left && _vehicle ? _vehicle.Changing * 32f : 0f;
                _twist = Mathf.MoveTowards(_twist, change, 260f * Time.deltaTime);
                fingers = transform.TransformDirection(Quaternion.Euler(left ? _twist : 0f, 0f, 0f) * new Vector3(0f, 0.15f, 1f));
                thumb = transform.TransformDirection(new Vector3(left ? 0.92f : -0.92f, -0.04f, 0.38f)); // along the rubber, inwards
                return;
            }
            Transform column = transform.parent ? transform.parent : transform;
            float turn = Mathf.Clamp(-(_vehicle ? WheelAngle(_vehicle.SteerAngle, _ratio) : 0f), -_handsFollow, _handsFollow);
            Quaternion on = column.rotation * Quaternion.Euler(0f, 0f, turn);
            fingers = on * new Vector3(left ? 0.25f : -0.25f, 0.1f, 1f);
            thumb = on * Vector3.up;
        }

        float _twist;

        void Awake() => _rest = transform.localRotation;

        void LateUpdate()
        {
            if (_vehicle)
            {
                transform.localRotation = _rest * Quaternion.AngleAxis(_sense * WheelAngle(_vehicle.SteerAngle, _ratio), _axis);
            }
        }
    }
}
