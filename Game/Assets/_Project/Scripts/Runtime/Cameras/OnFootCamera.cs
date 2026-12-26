using Idukki.Controls;
using Idukki.Core;
using Idukki.Player;
using UnityEngine;

namespace Idukki.Cameras
{
    /// <summary>
    /// The view through the player's eyes while on foot. The mouse (or right stick) turns the head; turning left and right turns the
    /// whole person, so forward is always where they look. The view sways a little with each step, less when standing.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class OnFootCamera : MonoBehaviour
    {
        [SerializeField] PlayerWalker _walker;
        [SerializeField] float _mouseDegreesPerPixel = 0.11f, _stickDegreesPerSecond = 150f, _pitchLimit = 82f, _fieldOfView = 64f;
        [SerializeField] float _swayHeight = 0.028f, _swaySide = 0.016f;

        Camera _camera; GameControls _controls; float _pitch, _sway;

        public void Configure(PlayerWalker walker) => _walker = walker;

        void Awake() { _camera = GetComponent<Camera>(); _controls = GameControls.Instance; }

        void OnEnable() { _pitch = 0f; }

        void OnDisable() { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }

        void LateUpdate()
        {
            if (!_walker) return;
            bool capture = !GameState.MenuOpen; Cursor.lockState = capture ? CursorLockMode.Locked : CursorLockMode.None; Cursor.visible = !capture;
            float dt = Time.deltaTime;
            if (capture)
            {
                Vector2 look = _controls.WalkLook.ReadValue<Vector2>() * (_mouseDegreesPerPixel * GameSettings.MouseSensitivity) + _controls.WalkStickLook.ReadValue<Vector2>() * (_stickDegreesPerSecond * dt);
                if (GameSettings.InvertLookY) look.y = -look.y;
                _walker.transform.Rotate(0f, look.x, 0f, Space.World); _pitch = Mathf.Clamp(_pitch - look.y, -_pitchLimit, _pitchLimit);
            }
            // Two steps to one side-to-side sway; the height dips once per step.
            float speed = new Vector2(_walker.Velocity.x, _walker.Velocity.z).magnitude, target = _walker.Grounded ? Mathf.Clamp01(speed / 4.4f) + (speed > 0.2f ? 0.35f : 0f) : 0f;
            _sway = Mathf.Lerp(_sway, target, 1f - Mathf.Exp(-8f * dt)); float phase = _walker.Distance / 0.72f * Mathf.PI;
            Vector3 offset = Vector3.up * (PlayerWalker.EyeHeight + Mathf.Abs(Mathf.Sin(phase)) * -_swayHeight * _sway) + _walker.transform.right * (Mathf.Sin(phase) * _swaySide * _sway);
            transform.SetPositionAndRotation(_walker.transform.position + offset, _walker.transform.rotation * Quaternion.Euler(_pitch, 0f, 0f));
            _camera.nearClipPlane = 0.08f; _camera.fieldOfView = Mathf.Lerp(_camera.fieldOfView, _fieldOfView + (_walker.Running ? 3f : 0f), 1f - Mathf.Exp(-4f * dt));
        }
    }
}
