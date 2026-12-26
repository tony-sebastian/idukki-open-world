using Idukki.Controls;
using UnityEngine;

namespace Idukki.Vehicles
{
    /// <summary>What the driver is asking for right now, read from the game's controls. Disable it to take the driver's hands off (god mode).</summary>
    public sealed class VehicleInput : MonoBehaviour
    {
        GameControls _controls;

        public float Throttle => enabled ? _controls.Throttle.ReadValue<float>() : 0f;
        public float Steer => enabled ? _controls.Steer.ReadValue<float>() : 0f;
        public bool Handbrake => !enabled || _controls.Handbrake.IsPressed();
        public bool HornHeld => enabled && _controls.Horn.IsPressed();
        public bool ToggleViewPressedThisFrame => enabled && _controls.ChangeView.WasPressedThisFrame();
        /// <summary>Mouse movement this frame, in pixels (x right, y up). Already a per-frame amount: never multiply by delta time.</summary>
        public Vector2 MouseLook => enabled ? _controls.MouseLook.ReadValue<Vector2>() : Vector2.zero;
        /// <summary>Right stick, -1..1 per axis. A rate: multiply by delta time.</summary>
        public Vector2 StickLook => enabled ? _controls.StickLook.ReadValue<Vector2>() : Vector2.zero;
        public bool ResetPressedThisFrame => enabled && _controls.Recover.WasPressedThisFrame();

        void Awake() => _controls = GameControls.Instance;
    }
}
