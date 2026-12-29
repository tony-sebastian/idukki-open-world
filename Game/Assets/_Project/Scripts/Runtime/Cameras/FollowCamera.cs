using Idukki.Rendering;
using Idukki.Vehicles;
using Idukki.World;
using Idukki.Core;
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
        public enum View { Chase, Driver }

        [SerializeField] Transform _target;
        [Header("Look (mouse and right stick)")]
        [SerializeField] float _mouseDegreesPerPixel = 0.11f;
        [SerializeField] float _stickDegreesPerSecond = 140f;
        [SerializeField] float _recenterDelay = 2.2f, _recenterRate = 2.5f, _recenterAboveKmh = 5f;
        [Header("Chase view")]
        [SerializeField] float _distance = 7.5f, _pivotHeight = 1.3f, _restPitch = 13f, _minPitch = -8f, _maxPitch = 60f;
        [SerializeField] float _positionSmoothing = 6f, _lookAhead = 4f, _collisionRadius = 0.3f, _minDistance = 1.4f;
        [Header("Driver view (right-hand drive)")]
        [SerializeField] Vector3 _driverEye = new Vector3(0.36f, 0.88f, -0.22f);
        [SerializeField] float _headSmoothing = 14f, _headYawLimit = 120f, _headPitchUp = 35f, _headPitchDown = 40f;
        [Header("Field of view")]
        [SerializeField] float _chaseFov = 58f, _driverFov = 70f, _speedFovGain = 9f, _speedForFullGainKmh = 80f;

        readonly RaycastHit[] _hits = new RaycastHit[16];
        Camera _camera; VehicleInput _input; Rigidbody _body; Vector3 _heading = Vector3.forward;
        /// <summary>How far the view is turned to the right of the way the vehicle points, in degrees: the driver's head turns with it.</summary>
        public float LookYaw { get; private set; }
        float _orbitYaw, _orbitPitch, _headYaw, _headPitch, _lastLookTime = -100f;
        public View CurrentView { get; private set; } = View.Chase;

        public void SetView(View view) => CurrentView = view;

        public void SetTarget(Transform target)
        {
            _target = target; _input = target ? target.GetComponent<VehicleInput>() : null; _body = target ? target.GetComponent<Rigidbody>() : null;
            var cabin = target ? target.GetComponent<VehicleCabin>() : null;          // each vehicle says where its driver's eyes are and how far back to stand
            if (cabin) { _driverEye = cabin.DriverEye; _distance = cabin.ChaseDistance; _pivotHeight = cabin.ChasePivotHeight; }
        }

        void Awake() { _camera = GetComponent<Camera>(); _orbitPitch = _restPitch; if (_target) SetTarget(_target); }

        void OnDisable() { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }

        void LateUpdate()
        {
            if (!_target) return;
            // The pointer belongs to the camera while driving and to the menu while that is open.
            bool capture = !GameState.MenuOpen; Cursor.lockState = capture ? CursorLockMode.Locked : CursorLockMode.None; Cursor.visible = !capture;

            if (_input && _input.ToggleViewPressedThisFrame) CurrentView = CurrentView == View.Chase ? View.Driver : View.Chase;
            float kmh = _body ? _body.linearVelocity.magnitude * 3.6f : 0f, dt = Time.deltaTime;
            float speed01 = Mathf.Clamp01(kmh / _speedForFullGainKmh); LookYaw = Mathf.DeltaAngle(_target.eulerAngles.y, transform.eulerAngles.y);

            // Mouse movement is already "this frame"; the stick is a rate. Both end up as degrees.
            Vector2 look = Vector2.zero;
            if (_input && capture)
            {
                look = _input.MouseLook * (_mouseDegreesPerPixel * GameSettings.MouseSensitivity) + _input.StickLook * (_stickDegreesPerSecond * dt);
                if (GameSettings.InvertLookY) look.y = -look.y;
            }
            bool looking = look.sqrMagnitude > 1e-6f; if (looking) _lastLookTime = Time.unscaledTime;
            bool settle = Time.unscaledTime - _lastLookTime > _recenterDelay; float settleK = 1f - Mathf.Exp(-_recenterRate * dt);

            if (CurrentView == View.Driver)
            {
                _headYaw = Mathf.Clamp(_headYaw + look.x, -_headYawLimit, _headYawLimit); _headPitch = Mathf.Clamp(_headPitch - look.y, -_headPitchUp, _headPitchDown);
                if (settle) { _headYaw = Mathf.Lerp(_headYaw, 0f, settleK); _headPitch = Mathf.Lerp(_headPitch, 0f, settleK); }
                transform.position = _target.TransformPoint(_driverEye);
                Quaternion head = _target.rotation * Quaternion.Euler(_headPitch, _headYaw, 0f);
                transform.rotation = Quaternion.Slerp(transform.rotation, head, 1f - Mathf.Exp(-_headSmoothing * dt));
                _camera.nearClipPlane = 0.08f;
                _camera.fieldOfView = Mathf.Lerp(_camera.fieldOfView, _driverFov + _speedFovGain * 0.5f * speed01, 1f - Mathf.Exp(-3f * dt));
                return;
            }

            // Follow where the vehicle is going, not only where it points, so slides and reversing read correctly.
            Vector3 flat = _target.forward; flat.y = 0f; flat.Normalize();
            if (_body && kmh > 8f) { Vector3 v = _body.linearVelocity; v.y = 0f; if (Vector3.Dot(v, flat) > 0f) flat = Vector3.Slerp(flat, v.normalized, 0.35f); }
            _heading = Vector3.Slerp(_heading, flat, 1f - Mathf.Exp(-4f * dt));

            _orbitYaw = Mathf.Repeat(_orbitYaw + look.x + 180f, 360f) - 180f; _orbitPitch = Mathf.Clamp(_orbitPitch - look.y, _minPitch, _maxPitch);
            if (settle && kmh > _recenterAboveKmh) { _orbitYaw = Mathf.LerpAngle(_orbitYaw, 0f, settleK); _orbitPitch = Mathf.Lerp(_orbitPitch, _restPitch, settleK); }

            float headingYaw = Mathf.Atan2(_heading.x, _heading.z) * Mathf.Rad2Deg;
            Quaternion orbit = Quaternion.Euler(_orbitPitch, headingYaw + _orbitYaw, 0f);
            Vector3 pivot = _target.position + Vector3.up * _pivotHeight, back = orbit * Vector3.back; float arm = _distance + 1.5f * speed01;

            // Collision: sweep from the vehicle towards the wanted spot and stop in front of the first thing that is not the vehicle.
            int count = Physics.SphereCastNonAlloc(pivot, _collisionRadius, back, _hits, arm, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                RaycastHit h = _hits[i]; if (h.distance <= 0f || h.collider.transform.IsChildOf(_target)) continue;
                arm = Mathf.Min(arm, h.distance);
            }
            Vector3 wanted = pivot + back * Mathf.Max(_minDistance, arm);
            if (Ground.TryHeight(wanted, out float ground)) wanted.y = Mathf.Max(wanted.y, ground + 0.6f);

            float follow = looking ? _positionSmoothing * 3f : _positionSmoothing;       // answer the hand at once, trail the vehicle softly
            transform.position = Vector3.Lerp(transform.position, wanted, 1f - Mathf.Exp(-follow * dt));
            float ahead = _lookAhead * speed01 * Mathf.Clamp01(1f - Mathf.Abs(_orbitYaw) / 45f);       // look into the road only when facing forward
            Vector3 lookAt = pivot + flat * ahead;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookAt - transform.position, Vector3.up), 1f - Mathf.Exp(-12f * dt));
            _camera.nearClipPlane = 0.3f;
            _camera.fieldOfView = Mathf.Lerp(_camera.fieldOfView, _chaseFov + _speedFovGain * speed01, 1f - Mathf.Exp(-3f * dt));
        }
    }
}
