using Idukki.Vehicles;
using Idukki.World;
using UnityEngine;

namespace Idukki.Cameras
{
    /// <summary>
    /// Vehicle camera with two views, switched by the vehicle's view-toggle input: third-person chase and
    /// first-person driver's eye. Both add weight and speed sensation (lag, look-into-turn, speed-based field of view)
    /// without touching the physics.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class FollowCamera : MonoBehaviour
    {
        public enum View { Chase, Driver }

        [SerializeField] Transform _target;
        [Header("Chase view")]
        [SerializeField] float _distance = 7.5f, _height = 2.8f, _positionSmoothing = 5f, _lookAhead = 4f;
        [Header("Driver view (right-hand drive)")]
        [SerializeField] Vector3 _driverEye = new Vector3(0.36f, 0.86f, -0.12f);
        [SerializeField] float _headSmoothing = 14f;
        [Header("Field of view")]
        [SerializeField] float _chaseFov = 58f, _driverFov = 70f, _speedFovGain = 9f, _speedForFullGainKmh = 80f;

        Camera _camera; VehicleInput _input; Rigidbody _body; Vector3 _heading = Vector3.forward;
        public View CurrentView { get; private set; } = View.Chase;

        public void SetView(View view) => CurrentView = view;

        public void SetTarget(Transform target)
        {
            _target = target; _input = target ? target.GetComponent<VehicleInput>() : null; _body = target ? target.GetComponent<Rigidbody>() : null;
        }

        void Awake() { _camera = GetComponent<Camera>(); if (_target) SetTarget(_target); }

        void LateUpdate()
        {
            if (!_target) return;
            if (_input && _input.ToggleViewPressedThisFrame) CurrentView = CurrentView == View.Chase ? View.Driver : View.Chase;
            float kmh = _body ? _body.linearVelocity.magnitude * 3.6f : 0f, dt = Time.deltaTime;
            float speed01 = Mathf.Clamp01(kmh / _speedForFullGainKmh);

            if (CurrentView == View.Driver)
            {
                transform.position = _target.TransformPoint(_driverEye);
                transform.rotation = Quaternion.Slerp(transform.rotation, _target.rotation, 1f - Mathf.Exp(-_headSmoothing * dt));
                _camera.nearClipPlane = 0.08f;
                _camera.fieldOfView = Mathf.Lerp(_camera.fieldOfView, _driverFov + _speedFovGain * 0.5f * speed01, 1f - Mathf.Exp(-3f * dt));
                return;
            }

            // Follow where the vehicle is going, not only where it points, so slides and reversing read correctly.
            Vector3 flat = _target.forward; flat.y = 0f; flat.Normalize();
            if (_body && kmh > 8f) { Vector3 v = _body.linearVelocity; v.y = 0f; if (Vector3.Dot(v, flat) > 0f) flat = Vector3.Slerp(flat, v.normalized, 0.35f); }
            _heading = Vector3.Slerp(_heading, flat, 1f - Mathf.Exp(-4f * dt));
            Vector3 wanted = _target.position - _heading * (_distance + 1.5f * speed01) + Vector3.up * _height;
            if (Ground.TryHeight(wanted, out float ground)) wanted.y = Mathf.Max(wanted.y, ground + 1.0f);
            transform.position = Vector3.Lerp(transform.position, wanted, 1f - Mathf.Exp(-_positionSmoothing * dt));
            Vector3 lookAt = _target.position + Vector3.up * 1.1f + flat * (_lookAhead * speed01);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookAt - transform.position, Vector3.up), 1f - Mathf.Exp(-8f * dt));
            _camera.nearClipPlane = 0.3f;
            _camera.fieldOfView = Mathf.Lerp(_camera.fieldOfView, _chaseFov + _speedFovGain * speed01, 1f - Mathf.Exp(-3f * dt));
        }
    }
}
