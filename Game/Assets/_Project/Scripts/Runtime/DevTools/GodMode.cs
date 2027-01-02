using Idukki.Player;
using OpenWorld.Cameras;
using OpenWorld.Core;
using OpenWorld.Vehicles;
using OpenWorld.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Idukki.DevTools
{
    /// <summary>
    /// God mode (F1): detaches the camera to fly freely (<see cref="FreeFlight"/>); comma and full stop turn the clock, T drops the vehicle under the camera,
    /// F1 again
    /// goes back. Ships in every build for now; gate behind a launch flag before public release (see docs/standards/CODING.md).
    /// </summary>
    public sealed class GodMode : MonoBehaviour
    {
        const float HoursASecond = 2.2f;
        const float DroppedFrom = 1.5f;

        [SerializeField]
        FollowCamera _followCamera;

        [SerializeField]
        VehicleController _vehicle;

        FreeFlight _flight;
        GUIStyle _style;

        public bool Active { get; private set; }

        public void Configure(FollowCamera followCamera, VehicleController vehicle)
        {
            _followCamera = followCamera;
            _vehicle = vehicle;
        }

        void Awake() => _flight = new FreeFlight(transform);

        void Update()
        {
            Keyboard keys = Keyboard.current;
            if (keys == null || GameState.MenuOpen)
            {
                return;
            }

            if (keys.f1Key.wasPressedThisFrame)
            {
                SetActive(!Active);
            }

            if (!Active)
            {
                return;
            }

            Point(false);
            _flight.Step(keys, Mouse.current, Time.unscaledDeltaTime);
            float turn = FreeFlight.Axis(keys.periodKey, keys.commaKey);
            if (turn != 0f && Daylight.Instance)
            {
                Daylight.Instance.Hour += turn * HoursASecond * Time.unscaledDeltaTime;
            }

            if (keys.tKey.wasPressedThisFrame && _vehicle)
            {
                DropTheVehicle();
            }
        }

        // Through the Rigidbody: physics owns an interpolated body's transform.
        void DropTheVehicle()
        {
            Vector3 p = transform.position;
            p.y = Ground.Height(p, p.y);
            _vehicle.Teleport(p + Vector3.up * DroppedFrom, Quaternion.Euler(0f, _flight.Yaw, 0f));
        }

        void OnGUI()
        {
            if (!Active)
            {
                return;
            }

            _style ??= new GUIStyle(GUI.skin.label) { fontSize = 15, normal = { textColor = Color.white } };
            Vector3 p = transform.position;
            string clock = Daylight.Instance ? Daylight.Instance.Clock : "";
            string where = $"GOD MODE   east {p.x:0} m   north {p.z:0} m   height {p.y:0} m   speed {_flight.Speed:0} m/s";
            string how =
                $" (wheel changes it, Shift x{FreeFlight.Hurry:0}, Ctrl slow)   E/Space up, Q down   T drops the jeep here   , and . turn "
                + $"the clock back and on ({clock})";
            GUI.Label(new Rect(20, 96, 1200, 24), where + how, _style);
        }

        void SetActive(bool on)
        {
            Active = on;
            Viewpoint.Flies = on ? transform : null;
            GameLog.Say("god", "flying freely: " + on);
            if (PlayerSession.Instance)
            {
                PlayerSession.Instance.Suspend(on);
            }
            else
            {
                TakeTheWheelAway(on);
            }

            Point(!on);
            if (on)
            {
                _flight.Begin();
            }
        }

        // In a scene without a player: the vehicle and its camera alone.
        void TakeTheWheelAway(bool away)
        {
            if (_followCamera)
            {
                _followCamera.enabled = !away;
            }

            if (_vehicle)
            {
                _vehicle.GetComponent<VehicleInput>().enabled = !away;
            }
        }

        static void Point(bool shown)
        {
            Cursor.lockState = shown ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = shown;
        }
    }
}
