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
        float _mouseDegreesPerPixel = 0.11f;

        [SerializeField]
        float _stickDegreesPerSecond = 150f;

        [SerializeField]
        float _pitchLimit = 82f;

        [SerializeField]
        float _fieldOfView = 64f;

        [SerializeField]
        float _swayHeight = 0.028f;

        [SerializeField]
        float _swaySide = 0.016f;

        [SerializeField]
        float _behind = 3.1f;

        [SerializeField]
        float _shoulderHeight = 1.5f;

        [SerializeField]
        float _shoulderSide = 0.38f;

        [SerializeField]
        float _collisionRadius = 0.22f;

        /// <summary>True when the player is seen from behind; false when the view is through their eyes.</summary>
        public bool ThirdPerson { get; set; } = true;

        /// <summary>There is so little room behind him that the view is all but from inside his head.</summary>
        public bool AtHisNeck { get; private set; }

        /// <summary>He is looked at from in front, whole, standing to the left of the picture (the dress shop); turned round by so many degrees.</summary>
        public bool FromInFront { get; set; }
        public float TurnRound { get; set; }

        const float ShoulderIndoors = 0.3f;
        const float BehindIndoors = 1.7f;
        const float NoRoom = 0.62f;
        const float CeilingWithin = 2.2f; // metres over his neck

        readonly RoomBehind _room = new RoomBehind();
        Camera _camera;
        float _indoors;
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

        // Under a ceiling close over his head: the camera comes nearer, as there is no room for it behind him.
        static bool Roofed(Vector3 neck) => Physics.Raycast(neck, Vector3.up, CeilingWithin, ~0, QueryTriggerInteraction.Ignore);

        void SeeHimFromInFront()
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
        }

        void SeeOverHisShoulder(Quaternion view, float dt)
        {
            // First from his neck to the side, then back from there: in a room the place over his shoulder can lie in the wall he stands by.
            Transform he = _walker.transform;
            Vector3 neck = he.position + Vector3.up * _shoulderHeight;
            Vector3 back = -(view * Vector3.forward);
            bool indoors = Roofed(neck);
            _indoors = Mathf.MoveTowards(_indoors, indoors ? 1f : 0f, dt * 2f);
            float side = _room.Clear(neck, he.right, Mathf.Lerp(_shoulderSide, ShoulderIndoors, _indoors), _collisionRadius, he);
            Vector3 pivot = neck + he.right * side;
            float distance = _room.Clear(pivot, back, Mathf.Lerp(_behind, BehindIndoors, _indoors), _collisionRadius, he);
            AtHisNeck = (pivot + back * distance - neck).sqrMagnitude < NoRoom * NoRoom;
            transform.SetPositionAndRotation(pivot + back * distance, view);
            _camera.nearClipPlane = 0.1f; // less than the sphere that was swept: no wall is cut open
            _camera.fieldOfView = Mathf.Lerp(
                _camera.fieldOfView,
                _fieldOfView - 4f + (_walker.Running ? 3f : 0f),
                1f - Mathf.Exp(-4f * dt)
            );
        }

        void LateUpdate()
        {
            if (!_walker)
            {
                return;
            }

            bool capture = GameState.PointerLooks;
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
                SeeHimFromInFront();
                return;
            }
            if (capture && _controls.WalkView.WasPressedThisFrame())
            {
                ThirdPerson = !ThirdPerson;
            }

            Quaternion view = _walker.transform.rotation * Quaternion.Euler(_pitch, 0f, 0f);
            if (ThirdPerson)
            {
                SeeOverHisShoulder(view, dt);
                return;
            }
            // Two steps to one side-to-side sway; the height dips once per step.
            float speed = new Vector2(_walker.Velocity.x, _walker.Velocity.z).magnitude,
                target = _walker.Grounded ? Mathf.Clamp01(speed / 4.4f) + (speed > 0.2f ? 0.35f : 0f) : 0f;
            _sway = Mathf.Lerp(_sway, target, 1f - Mathf.Exp(-8f * dt));
            float phase = _walker.Distance / 0.72f * Mathf.PI;
            Vector3 offset =
                Vector3.up * (_walker.EyeHeight + Mathf.Abs(Mathf.Sin(phase)) * -_swayHeight * _sway)
                + _walker.transform.right * (Mathf.Sin(phase) * _swaySide * _sway);
            transform.SetPositionAndRotation(_walker.transform.position + offset, view);
            _camera.nearClipPlane = 0.08f;
            _camera.fieldOfView = Mathf.Lerp(_camera.fieldOfView, _fieldOfView + (_walker.Running ? 3f : 0f), 1f - Mathf.Exp(-4f * dt));
        }
    }
}
