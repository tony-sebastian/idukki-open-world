using Idukki.Core;
using Idukki.Rules.Look;
using Idukki.Vehicles;
using Idukki.World;
using UnityEngine;

namespace Idukki.Cameras
{
    /// <summary>
    /// Vehicle camera with two views, switched by the vehicle's view-toggle input: third-person chase and first-person driver's eye.
    /// The mouse (or right stick) looks around in both: it orbits the vehicle in chase view and turns the driver's head in driver view.
    /// Left alone for a moment while moving, the camera settles back behind the vehicle. Look and collision are separate steps: the
    /// orbit decides where the camera wants to be, then a sweep from the vehicle pulls it in front of anything in the way.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class FollowCamera : MonoBehaviour
    {
        public enum View
        {
            Chase,
            Driver,
        }

        [SerializeField]
        Transform _target;

        [Header("Look (mouse and right stick)")]
        [SerializeField]
        readonly float _mouseDegreesPerPixel = 0.11f;

        [SerializeField]
        readonly float _stickDegreesPerSecond = 140f;

        [Header("Chase view")]
        [SerializeField]
        float _distance = 7.5f;

        [Header("Chase view")]
        [SerializeField]
        float _pivotHeight = 1.3f;

        [SerializeField]
        readonly float _positionSmoothing = 6f;

        [SerializeField]
        readonly float _lookAhead = 4f;

        [SerializeField]
        readonly float _collisionRadius = 0.3f;

        [SerializeField]
        readonly float _minDistance = 1.4f;

        [Header("Driver view (right-hand drive)")]
        [SerializeField]
        Vector3 _driverEye = new Vector3(0.36f, 0.88f, -0.22f);

        [SerializeField]
        readonly float _headSmoothing = 14f;

        [Header("Field of view")]
        [SerializeField]
        readonly float _chaseFov = 58f;

        [Header("Field of view")]
        [SerializeField]
        readonly float _driverFov = 70f;

        [Header("Field of view")]
        [SerializeField]
        readonly float _speedFovGain = 9f;

        [Header("Field of view")]
        [SerializeField]
        readonly float _speedForFullGainKmh = 80f;

        readonly RaycastHit[] _hits = new RaycastHit[16];
        readonly EyesOnTheRoad _eyes = new EyesOnTheRoad();
        Camera _camera;
        VehicleInput _input;
        Rigidbody _body;
        Vector3 _heading = Vector3.forward;

        /// <summary>How far the view is turned to the right of the way the vehicle points, in degrees: the driver's head turns with it.</summary>
        public float LookYaw { get; private set; }

        public View CurrentView { get; private set; } = View.Chase;

        public void SetView(View view) => CurrentView = view;

        public void SetTarget(Transform target)
        {
            _target = target;
            _input = null;
            _body = null;
            if (!target)
            {
                return;
            }

            _input = target.GetComponent<VehicleInput>();
            _body = target.GetComponent<Rigidbody>();
            if (!target.TryGetComponent(out VehicleCabin cabin))
            {
                return; // each vehicle says where its driver's eyes are and how far back to stand
            }

            _driverEye = cabin.DriverEye;
            _distance = cabin.ChaseDistance;
            _pivotHeight = cabin.ChasePivotHeight;
        }

        void Awake()
        {
            _camera = GetComponent<Camera>();
            if (_target)
            {
                SetTarget(_target);
            }
        }

        static void OnDisable()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void LateUpdate()
        {
            if (!_target)
            {
                return;
            }
            // The pointer belongs to the camera while driving and to the menu while that is open.
            bool capture = !GameState.MenuOpen;
            Cursor.lockState = capture ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !capture;
            if (_input && _input.ToggleViewPressedThisFrame)
            {
                CurrentView = CurrentView == View.Chase ? View.Driver : View.Chase;
            }

            float dt = Time.deltaTime;
            Vector3 going = _body ? _body.linearVelocity : Vector3.zero;
            float fast = Mathf.Clamp01(going.magnitude * 3.6f / _speedForFullGainKmh);
            LookYaw = Mathf.DeltaAngle(_target.eulerAngles.y, transform.eulerAngles.y);
            Vector2 look = _input && capture ? Hand(dt) : Vector2.zero;
            _eyes.Hand(look.x, look.y, dt);
            if (CurrentView == View.Driver)
            {
                FromTheSeat(look, fast, dt);
            }
            else
            {
                FromBehind(look, going, fast, dt);
            }
        }

        // Mouse movement is already "this frame"; the stick is a rate. Both end up as degrees.
        Vector2 Hand(float dt)
        {
            Vector2 look =
                _input.MouseLook * (_mouseDegreesPerPixel * GameSettings.MouseSensitivity)
                + _input.StickLook * (_stickDegreesPerSecond * dt);
            if (GameSettings.InvertLookY)
            {
                look.y = -look.y;
            }

            return look;
        }

        void FromTheSeat(Vector2 look, float fast, float dt)
        {
            _eyes.TurnTheHead(look.x, look.y, dt);
            transform.position = _target.TransformPoint(_driverEye);
            Quaternion head = _target.rotation * Quaternion.Euler(_eyes.HeadPitch, _eyes.HeadYaw, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, head, EyesOnTheRoad.Ease(_headSmoothing, dt));
            Lens(0.08f, _driverFov + _speedFovGain * 0.5f * fast, dt);
        }

        void FromBehind(Vector2 look, Vector3 going, float fast, float dt)
        {
            Vector3 flat = WhereItGoes(going);
            _heading = Vector3.Slerp(_heading, flat, EyesOnTheRoad.Ease(4f, dt));
            _eyes.GoRound(look.x, look.y, going.magnitude * 3.6f, dt);
            float headingYaw = Mathf.Atan2(_heading.x, _heading.z) * Mathf.Rad2Deg;
            Vector3 back = Quaternion.Euler(_eyes.OrbitPitch, headingYaw + _eyes.OrbitYaw, 0f) * Vector3.back;
            Vector3 pivot = _target.position + Vector3.up * _pivotHeight;
            Vector3 wanted = pivot + back * Mathf.Max(_minDistance, Clear(pivot, back, _distance + 1.5f * fast));
            if (Ground.TryHeight(wanted, out float ground))
            {
                wanted.y = Mathf.Max(wanted.y, ground + 0.6f);
            }

            float follow = _eyes.Looking ? _positionSmoothing * 3f : _positionSmoothing; // answer the hand at once, trail the vehicle softly
            transform.position = Vector3.Lerp(transform.position, wanted, EyesOnTheRoad.Ease(follow, dt));
            Vector3 lookAt = pivot + flat * (_lookAhead * fast * _eyes.IntoTheRoad);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                Quaternion.LookRotation(lookAt - transform.position, Vector3.up),
                EyesOnTheRoad.Ease(12f, dt)
            );
            Lens(0.3f, _chaseFov + _speedFovGain * fast, dt);
        }

        // Follow where the vehicle is going, not only where it points, so slides and reversing read correctly.
        Vector3 WhereItGoes(Vector3 going)
        {
            Vector3 flat = Vector3.ProjectOnPlane(_target.forward, Vector3.up).normalized;
            going.y = 0f;
            bool forward = going.magnitude * 3.6f > 8f && Vector3.Dot(going, flat) > 0f;
            return forward ? Vector3.Slerp(flat, going.normalized, 0.35f) : flat;
        }

        // Sweeps from the vehicle towards the wanted spot and stops in front of the first thing that is not the vehicle.
        float Clear(Vector3 pivot, Vector3 back, float arm)
        {
            int count = Physics.SphereCastNonAlloc(pivot, _collisionRadius, back, _hits, arm, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                RaycastHit h = _hits[i];
                if (h.distance > 0f && !h.collider.transform.IsChildOf(_target))
                {
                    arm = Mathf.Min(arm, h.distance);
                }
            }

            return arm;
        }

        void Lens(float near, float fov, float dt)
        {
            _camera.nearClipPlane = near;
            _camera.fieldOfView = Mathf.Lerp(_camera.fieldOfView, fov, EyesOnTheRoad.Ease(3f, dt));
        }
    }
}
