using Idukki.Cameras;
using Idukki.Vehicles;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Idukki.DevTools
{
    /// <summary>
    /// God mode (F1): detaches the camera to fly freely over the world. Move WASD, up/down E/Q, hold right mouse to look,
    /// Shift = fast, Ctrl = slow, T = drop the vehicle under the camera, F1 again = back to driving.
    /// Ships in every build for now; gate behind a launch flag before public release (see docs/standards/CODING.md).
    /// </summary>
    public sealed class GodMode : MonoBehaviour
    {
        [SerializeField] FollowCamera _followCamera;
        [SerializeField] VehicleController _vehicle;
        [SerializeField] float _speed = 40f, _fastMultiplier = 6f, _slowMultiplier = 0.2f, _lookSensitivity = 0.12f;

        float _yaw, _pitch;
        public bool Active { get; private set; }

        public void Configure(FollowCamera followCamera, VehicleController vehicle) { _followCamera = followCamera; _vehicle = vehicle; }

        void Update()
        {
            var kb = Keyboard.current; if (kb == null) return;
            if (kb.f1Key.wasPressedThisFrame) SetActive(!Active);
            if (!Active) return;

            var mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.isPressed)
            {
                Vector2 d = mouse.delta.ReadValue() * _lookSensitivity;
                _yaw += d.x; _pitch = Mathf.Clamp(_pitch - d.y, -89f, 89f);
            }
            transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);

            Vector3 move = Vector3.zero;
            if (kb.wKey.isPressed) move += Vector3.forward; if (kb.sKey.isPressed) move += Vector3.back;
            if (kb.dKey.isPressed) move += Vector3.right; if (kb.aKey.isPressed) move += Vector3.left;
            if (kb.eKey.isPressed) move += Vector3.up; if (kb.qKey.isPressed) move += Vector3.down;
            float speed = _speed * (kb.leftShiftKey.isPressed ? _fastMultiplier : 1f) * (kb.leftCtrlKey.isPressed ? _slowMultiplier : 1f);
            transform.position += transform.rotation * move.normalized * (speed * Time.unscaledDeltaTime);

            Terrain terrain = Terrain.activeTerrain;
            if (terrain)
            {
                float ground = terrain.SampleHeight(transform.position) + terrain.transform.position.y + 0.5f;
                if (transform.position.y < ground) transform.position = new Vector3(transform.position.x, ground, transform.position.z);
            }

            if (kb.tKey.wasPressedThisFrame && _vehicle)
            {
                Vector3 p = transform.position; if (terrain) p.y = terrain.SampleHeight(p) + terrain.transform.position.y;
                _vehicle.transform.position = p; _vehicle.transform.rotation = Quaternion.Euler(0f, _yaw, 0f); _vehicle.Recover();
            }
        }

        void SetActive(bool on)
        {
            Active = on;
            if (_followCamera) _followCamera.enabled = !on;
            if (_vehicle) _vehicle.GetComponent<VehicleInput>().enabled = !on;
            if (on) { Vector3 e = transform.eulerAngles; _yaw = e.y; _pitch = e.x > 180f ? e.x - 360f : e.x; }
        }
    }
}
