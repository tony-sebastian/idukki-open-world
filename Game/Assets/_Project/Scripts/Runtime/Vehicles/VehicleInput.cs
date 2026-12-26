using UnityEngine;
using UnityEngine.InputSystem;

namespace Idukki.Vehicles
{
    /// <summary>Reads driving input (keyboard and gamepad) through the Input System. The only place that knows about devices.</summary>
    public sealed class VehicleInput : MonoBehaviour
    {
        InputAction _throttle, _steer, _brake, _reset, _view;

        public float Throttle => enabled ? _throttle.ReadValue<float>() : 0f;
        public float Steer => enabled ? _steer.ReadValue<float>() : 0f;
        public bool Handbrake => !enabled || _brake.IsPressed();
        public bool ToggleViewPressedThisFrame => enabled && _view.WasPressedThisFrame();
        public bool ResetPressedThisFrame => enabled && _reset.WasPressedThisFrame();

        void Awake()
        {
            _throttle = new InputAction("Throttle", InputActionType.Value);
            _throttle.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/s").With("Positive", "<Keyboard>/w");
            _throttle.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/downArrow").With("Positive", "<Keyboard>/upArrow");
            _throttle.AddCompositeBinding("1DAxis").With("Negative", "<Gamepad>/leftTrigger").With("Positive", "<Gamepad>/rightTrigger");
            _steer = new InputAction("Steer", InputActionType.Value);
            _steer.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/a").With("Positive", "<Keyboard>/d");
            _steer.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/leftArrow").With("Positive", "<Keyboard>/rightArrow");
            _steer.AddBinding("<Gamepad>/leftStick/x");
            _brake = new InputAction("Handbrake", InputActionType.Button);
            _brake.AddBinding("<Keyboard>/space"); _brake.AddBinding("<Gamepad>/buttonSouth");
            _reset = new InputAction("Reset", InputActionType.Button);
            _reset.AddBinding("<Keyboard>/r"); _reset.AddBinding("<Gamepad>/buttonNorth");
            _view = new InputAction("ToggleView", InputActionType.Button);
            _view.AddBinding("<Keyboard>/v"); _view.AddBinding("<Gamepad>/rightStickPress");
        }

        void OnEnable() { _throttle.Enable(); _steer.Enable(); _brake.Enable(); _reset.Enable(); _view.Enable(); }
        void OnDisable() { _throttle.Disable(); _steer.Disable(); _brake.Disable(); _reset.Disable(); _view.Disable(); }
    }
}
