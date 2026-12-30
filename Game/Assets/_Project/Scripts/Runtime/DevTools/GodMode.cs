using Idukki.Cameras;
using Idukki.Vehicles;
using Idukki.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Idukki.DevTools
{
    /// <summary>
    /// God mode (F1): detaches the camera to fly freely on all three axes with no ceiling or boundary. Mouse looks, W/S fly along
    /// the line of sight, A/D sideways, E or Space straight up, Q straight down, mouse wheel sets the speed, Shift = fast,
    /// Ctrl = slow, comma and full stop = turn the clock, T = drop the vehicle under the camera, F1 again = back to driving.
    /// Ships in every build for now; gate behind a launch flag before public release (see docs/standards/CODING.md).
    /// </summary>
    public sealed class GodMode : MonoBehaviour
    {
        [SerializeField] FollowCamera _followCamera;
        [SerializeField] VehicleController _vehicle;
        [SerializeField] float _speed = 40f, _fastMultiplier = 6f, _slowMultiplier = 0.2f, _lookSensitivity = 0.11f;
        const float MinSpeed = 1f, MaxSpeed = 20000f, SpeedStepPerNotch = 1.25f;

        float _yaw, _pitch; GUIStyle _style;
        public bool Active { get; private set; }

        public void Configure(FollowCamera followCamera, VehicleController vehicle) { _followCamera = followCamera; _vehicle = vehicle; }

        void Update()
        {
            var kb = Keyboard.current; if (kb == null) return;
            if (kb.f1Key.wasPressedThisFrame && !Core.GameState.MenuOpen) SetActive(!Active);
            if (!Active || Core.GameState.MenuOpen) return;

            // The mouse always looks; the pointer comes back only while the settings panel is open.
            bool capture = !Core.GameState.MenuOpen; Cursor.lockState = capture ? CursorLockMode.Locked : CursorLockMode.None; Cursor.visible = !capture;
            var mouse = Mouse.current;
            if (mouse != null && capture)
            {
                Vector2 d = mouse.delta.ReadValue() * (_lookSensitivity * Core.GameSettings.MouseSensitivity); if (Core.GameSettings.InvertLookY) d.y = -d.y;
                _yaw += d.x; _pitch = Mathf.Clamp(_pitch - d.y, -89f, 89f);
                float notches = mouse.scroll.ReadValue().y; if (Mathf.Abs(notches) > 0.01f) _speed = Mathf.Clamp(_speed * Mathf.Pow(SpeedStepPerNotch, Mathf.Sign(notches)), MinSpeed, MaxSpeed);
            }
            transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);

            // Three independent axes: W/S along the line of sight, A/D sideways, E/Q straight up and down in the world whatever the view angle.
            Vector3 move = Vector3.zero;
            if (kb.wKey.isPressed) move += transform.forward; if (kb.sKey.isPressed) move -= transform.forward;
            if (kb.dKey.isPressed) move += transform.right; if (kb.aKey.isPressed) move -= transform.right;
            if (kb.eKey.isPressed || kb.spaceKey.isPressed) move += Vector3.up; if (kb.qKey.isPressed) move += Vector3.down;
            float speed = _speed * (kb.leftShiftKey.isPressed ? _fastMultiplier : 1f) * (kb.leftCtrlKey.isPressed ? _slowMultiplier : 1f);
            if (move.sqrMagnitude > 0f) transform.position += move.normalized * (speed * Time.unscaledDeltaTime);

            // No ceiling and no walls: the only limit is the ground itself.
            if (Ground.TryHeight(transform.position, out float ground) && transform.position.y < ground + 0.5f)
                transform.position = new Vector3(transform.position.x, ground + 0.5f, transform.position.z);

            if (Daylight.Instance) { float turn = (kb.periodKey.isPressed ? 1f : 0f) - (kb.commaKey.isPressed ? 1f : 0f); if (turn != 0f) Daylight.Instance.Hour += turn * 2.2f * Time.unscaledDeltaTime; }
            if (kb.tKey.wasPressedThisFrame && _vehicle)
            {
                Vector3 p = transform.position; p.y = Ground.Height(p, p.y);
                _vehicle.Teleport(p + Vector3.up * 1.5f, Quaternion.Euler(0f, _yaw, 0f));         // through the Rigidbody: physics owns an interpolated body's transform
            }
        }

        void OnGUI()
        {
            if (!Active) return;
            _style ??= new GUIStyle(GUI.skin.label) { fontSize = 15, normal = { textColor = Color.white } };
            Vector3 p = transform.position;
            GUI.Label(new Rect(20, 96, 1200, 24), $"GOD MODE   east {p.x:0} m   north {p.z:0} m   height {p.y:0} m   speed {_speed:0} m/s (wheel changes it, Shift x{_fastMultiplier:0}, Ctrl slow)   E/Space up, Q down   T drops the jeep here   , and . turn the clock back and on ({(Daylight.Instance ? Daylight.Instance.Clock : "")})", _style);
        }

        void SetActive(bool on)
        {
            Active = on; Diagnostics.GameLog.Say("god", "flying freely: " + on);
            var player = Player.PlayerSession.Instance;
            if (player) player.Suspend(on); else { if (_followCamera) _followCamera.enabled = !on; if (_vehicle) _vehicle.GetComponent<VehicleInput>().enabled = !on; }
            if (!on) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            if (on) { Vector3 e = transform.eulerAngles; _yaw = e.y; _pitch = e.x > 180f ? e.x - 360f : e.x; }
        }
    }
}
