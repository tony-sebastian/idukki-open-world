using Idukki.Controls;
using Idukki.Core;
using Idukki.Player;
using UnityEngine;

namespace Idukki.Cameras
{
    /// <summary>
    /// The view while on foot: from behind and above the player's right shoulder, or through their eyes (V switches). The mouse (or
    /// right stick) turns the view; turning left and right turns the whole person, so forward is always where they look. Behind the
    /// player the camera comes closer rather than pass through a wall or a bank; through the eyes it sways a little with each step.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class OnFootCamera : MonoBehaviour
    {
        [SerializeField]
        PlayerWalker _walker;

        [SerializeField]
        readonly float _mouseDegreesPerPixel = 0.11f;

        [SerializeField]
        readonly float _stickDegreesPerSecond = 150f;

        [SerializeField]
        readonly float _pitchLimit = 82f;

        [SerializeField]
        readonly float _fieldOfView = 64f;

        [SerializeField]
        readonly float _swayHeight = 0.028f;

        [SerializeField]
        readonly float _swaySide = 0.016f;

        [SerializeField]
        readonly float _behind = 3.1f;

        [SerializeField]
        readonly float _shoulderHeight = 1.5f;

        [SerializeField]
        readonly float _shoulderSide = 0.38f;

        [SerializeField]
        readonly float _collisionRadius = 0.22f;

        /// <summary>True when the player is seen from behind; false when the view is through their eyes.</summary>
        public bool ThirdPerson { get; set; } = true;

        /// <summary>He is looked at from in front, whole, standing to the left of the picture (the dress shop); turned round by so many degrees.</summary>
        public bool FromInFront { get; set; }
        public float TurnRound { get; set; }

        Camera _camera;
        GameControls _controls;
        float _pitch;
        float _sway;

        public void Configure(PlayerWalker walker) => _walker = walker;

        void Awake()
        {
            _camera = GetComponent<Camera>();
            _controls = GameControls.Instance;
        }

        void OnEnable()
        {
            _pitch = 0f;
        }

        static void OnDisable()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void LateUpdate()
        {
            if (!_walker)
            {
                return;
            }

            bool capture = !GameState.MenuOpen;
            Cursor.lockState = capture ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !capture;
            float dt = Time.deltaTime;
            if (capture)
            {
                Vector2 look =
                    _controls.WalkLook.ReadValue<Vector2>() * (_mouseDegreesPerPixel * GameSettings.MouseSensitivity)
                    + _controls.WalkStickLook.ReadValue<Vector2>() * (_stickDegreesPerSecond * dt);
                if (GameSettings.InvertLookY)
                {
                    look.y = -look.y;
                }

                _walker.transform.Rotate(0f, look.x, 0f, Space.World);
                _pitch = Mathf.Clamp(_pitch - look.y, -_pitchLimit, _pitchLimit);
            }
            if (FromInFront)
            {
                Vector3 feet = _walker.transform.position;
                Vector3 away = Quaternion.Euler(0f, TurnRound, 0f) * _walker.transform.forward;
                Vector3 middle = feet + Vector3.up * 0.95f;
                float room = 3.1f;
                if (
                    Physics.SphereCast(middle, 0.2f, away, out RaycastHit wall, room, ~0, QueryTriggerInteraction.Ignore)
                    && !wall.collider.transform.IsChildOf(_walker.transform)
                )
                {
                    room = Mathf.Max(1.2f, wall.distance);
                }

                Quaternion at = Quaternion.LookRotation(-away);
                transform.SetPositionAndRotation(
                    middle + away * room + Vector3.up * 0.15f + at * Vector3.right * (room * 0.27f),
                    at * Quaternion.Euler(3f, 0f, 0f)
                );
                _camera.nearClipPlane = 0.15f;
                _camera.fieldOfView = 44f;
                return;
            }
            if (capture && _controls.WalkView.WasPressedThisFrame())
            {
                ThirdPerson = !ThirdPerson;
            }

            Quaternion view = _walker.transform.rotation * Quaternion.Euler(_pitch, 0f, 0f);
            if (ThirdPerson)
            {
                Vector3 pivot = _walker.transform.position + Vector3.up * _shoulderHeight + _walker.transform.right * _shoulderSide;
                Vector3 back = -(view * Vector3.forward);
                float distance = _behind;
                if (
                    Physics.SphereCast(pivot, _collisionRadius, back, out RaycastHit hit, _behind, ~0, QueryTriggerInteraction.Ignore)
                    && !hit.collider.transform.IsChildOf(_walker.transform)
                )
                {
                    distance = Mathf.Max(0.5f, hit.distance);
                }

                transform.SetPositionAndRotation(pivot + back * distance, view);
                _camera.nearClipPlane = 0.2f;
                _camera.fieldOfView = Mathf.Lerp(
                    _camera.fieldOfView,
                    _fieldOfView - 4f + (_walker.Running ? 3f : 0f),
                    1f - Mathf.Exp(-4f * dt)
                );
                return;
            }
            // Two steps to one side-to-side sway; the height dips once per step.
            float speed = new Vector2(_walker.Velocity.x, _walker.Velocity.z).magnitude,
                target = _walker.Grounded ? Mathf.Clamp01(speed / 4.4f) + (speed > 0.2f ? 0.35f : 0f) : 0f;
            _sway = Mathf.Lerp(_sway, target, 1f - Mathf.Exp(-8f * dt));
            float phase = _walker.Distance / 0.72f * Mathf.PI;
            Vector3 offset =
                Vector3.up * (PlayerWalker.EyeHeight + Mathf.Abs(Mathf.Sin(phase)) * -_swayHeight * _sway)
                + _walker.transform.right * (Mathf.Sin(phase) * _swaySide * _sway);
            transform.SetPositionAndRotation(_walker.transform.position + offset, view);
            _camera.nearClipPlane = 0.08f;
            _camera.fieldOfView = Mathf.Lerp(_camera.fieldOfView, _fieldOfView + (_walker.Running ? 3f : 0f), 1f - Mathf.Exp(-4f * dt));
        }
    }
}
