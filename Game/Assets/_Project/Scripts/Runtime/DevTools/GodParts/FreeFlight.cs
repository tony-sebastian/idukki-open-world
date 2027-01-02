using OpenWorld.Core;
using OpenWorld.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Idukki.DevTools
{
    /// <summary>
    /// Flying about freely: the mouse looks, its wheel sets the speed; W and S go along the line of sight, A and D sideways, E or Space and Q straight up and
    /// down in the
    /// world whatever the view. No ceiling and no walls: the only limit is the ground itself.
    /// </summary>
    sealed class FreeFlight
    {
        const float Slowest = 1f;
        const float Fastest = 20000f;
        const float FasterByANotch = 1.25f;
        const float DegreesPerPoint = 0.11f;
        const float OverTheGround = 0.5f;

        public const float Hurry = 6f;

        const float Creep = 0.2f;

        readonly Transform _eye;
        float _pitch;

        public FreeFlight(Transform eye) => _eye = eye;

        public float Speed { get; private set; } = 40f;

        public float Yaw { get; private set; }

        /// <summary>From where the view is now.</summary>
        public void Begin()
        {
            Vector3 e = _eye.eulerAngles;
            Yaw = e.y;
            _pitch = Mathf.DeltaAngle(0f, e.x);
        }

        public void Step(Keyboard keys, Mouse mouse, float dt)
        {
            if (mouse != null)
            {
                Look(mouse);
            }

            _eye.rotation = Quaternion.Euler(_pitch, Yaw, 0f);
            Vector3 move =
                _eye.forward * Axis(keys.wKey, keys.sKey)
                + _eye.right * Axis(keys.dKey, keys.aKey)
                + Vector3.up * Axis(keys.eKey, keys.qKey);
            move += Vector3.up * keys.spaceKey.ReadValue();
            float speed =
                Speed * Mathf.Lerp(1f, Hurry, keys.leftShiftKey.ReadValue()) * Mathf.Lerp(1f, Creep, keys.leftCtrlKey.ReadValue());
            Vector3 at = _eye.position + move.normalized * (speed * dt);
            if (Ground.TryHeight(at, out float ground))
            {
                at.y = Mathf.Max(at.y, ground + OverTheGround);
            }

            _eye.position = at;
        }

        /// <summary>1 for the first key, -1 for the second, 0 for neither or both.</summary>
        public static float Axis(InputControl<float> more, InputControl<float> less) => more.ReadValue() - less.ReadValue();

        void Look(Mouse mouse)
        {
            Vector2 d = mouse.delta.ReadValue() * (DegreesPerPoint * GameSettings.MouseSensitivity);
            if (GameSettings.InvertLookY)
            {
                d.y = -d.y;
            }

            Yaw += d.x;
            _pitch = Mathf.Clamp(_pitch - d.y, -89f, 89f);
            float notches = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(notches) > 0.01f)
            {
                Speed = Mathf.Clamp(Speed * Mathf.Pow(FasterByANotch, Mathf.Sign(notches)), Slowest, Fastest);
            }
        }
    }
}
