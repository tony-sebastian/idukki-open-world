using System.Collections.Generic;
using Idukki.Controls;
using Idukki.People;
using Idukki.Player;
using Idukki.Rules.OnFoot;
using Idukki.Rules.Touch;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Idukki.UI
{
    /// <summary>
    /// The controls on a phone's screen. It reads the fingers, asks the rules (Rules/Touch) what they mean, hands that to the game as a gamepad would
    /// (<see cref="TouchDevices"/>), and draws the buttons that mean something now. On a computer it is there with the start option -idukki-touch.
    /// </summary>
    public sealed partial class TouchScreen : MonoBehaviour
    {
        const string LayoutKey = "Idukki.Touch.Layout";
        const string SteeringKey = "Idukki.Touch.Steering";
        const float LookPoints = 900f; // what a mouse would report for a finger that crosses the height of the screen

        readonly TouchHands _hands = new TouchHands();
        readonly List<Finger> _fingers = new List<Finger>();
        readonly Dictionary<TouchControl, TouchFace> _faces = new Dictionary<TouchControl, TouchFace>();
        TouchDevices _devices;
        VisualElement _root;
        PlayerSession _player;
        PlayerWalker _walker;
        Talk _talk;
        FareWork _fares;
        Combat.Urumi _urumi;
        Vector2 _laidFor;

        [AutoStaticsCleanup]
        public static TouchScreen Instance { get; private set; }
        public TouchLayout Layout { get; private set; }
        public Steering Steering { get; private set; }

        /// <summary>While he arranges the buttons they do nothing.</summary>
        public bool Arranging { get; set; }

        /// <summary>Whether the game is played with the fingers: on a phone, or on a computer that is asked to play one.</summary>
        [AutoStaticsCleanup]
        public static bool Asked { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Ask()
        {
            bool played = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-idukki-touch") >= 0;
            Asked = played || Application.isMobilePlatform;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Asked)
            {
                Make();
            }
        }

        public static TouchScreen Make()
        {
            var hud = FindAnyObjectByType<Hud>();
            if (!hud)
            {
                return null;
            }

            var go = new GameObject("Touch Screen");
            go.SetActive(false);
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = hud.GetComponent<UIDocument>().panelSettings;
            document.sortingOrder = 3;
            var screen = go.AddComponent<TouchScreen>();
            go.AddComponent<TouchArranger>();
            go.SetActive(true);
            return screen;
        }

        void OnEnable()
        {
            Instance = this;
            Layout = TouchLayout.Read(PlayerPrefs.GetString(LayoutKey, ""));
            Steering = (Steering)PlayerPrefs.GetInt(SteeringKey, 0);
            _devices = new TouchDevices();
            _player = FindAnyObjectByType<PlayerSession>();
            _walker = _player.GetComponent<PlayerWalker>();
            _talk = _player.GetComponent<Talk>();
            _fares = _player.GetComponent<FareWork>();
            _urumi = _player.GetComponent<Combat.Urumi>();
            _root = GetComponent<UIDocument>().rootVisualElement;
            _root.pickingMode = PickingMode.Ignore;
            _root.style.flexGrow = 1f;
            foreach (TouchControl control in TouchLayout.All)
            {
                var face = new TouchFace(control);
                _faces[control] = face;
                _root.Add(face);
            }

            if (Accelerometer.current != null)
            {
                InputSystem.EnableDevice(Accelerometer.current);
            }
        }

        void OnDisable()
        {
            _devices?.Dispose();
            _faces.Clear();
            Instance = null;
        }

        public void Keep()
        {
            PlayerPrefs.SetString(LayoutKey, Layout.Write());
            PlayerPrefs.SetInt(SteeringKey, (int)Steering);
            PlayerPrefs.Save();
            _laidFor = Vector2.zero;
        }

        public void SteerBy(Steering steering)
        {
            Steering = steering;
            Keep();
        }

        TouchSight Sight()
        {
            bool driving = _player.Current == PlayerSession.Mode.Driving;
            bool onItsSide = driving && _player.Vehicle && _player.Vehicle.transform.up.y < 0.5f;
            return new TouchSight(
                driving,
                _player.CanGetIn || _player.CanRight,
                _talk.Near || _talk.AtCounter,
                _walker.Now == Doing.Swimming,
                _urumi.Drawn,
                false,
                _player.CanGetOut,
                _fares.Offer.Length > 0,
                onItsSide,
                GameControls.Instance.Paused,
                Steering
            );
        }

        void Update()
        {
            float high = Screen.height;
            float wide = Screen.width / high;
            TouchSight sight = Sight();
            ReadFingers(high);
            if (Arranging)
            {
                return;
            }

            _hands.Read(_fingers, Layout, sight, wide);
            _devices.Send(_hands, sight.Driving, _hands.Steer(Steering, Tilt()), new Vector2(_hands.LookX, _hands.LookY) * LookPoints);
            Draw(sight);
        }

        void ReadFingers(float high)
        {
            _fingers.Clear();
            if (Touchscreen.current == null)
            {
                return;
            }

            foreach (UnityEngine.InputSystem.Controls.TouchControl touch in Touchscreen.current.touches)
            {
                if (!touch.press.isPressed)
                {
                    continue;
                }

                Vector2 at = touch.position.ReadValue();
                _fingers.Add(new Finger(touch.touchId.ReadValue(), at.x / high, at.y / high));
            }
        }

        public IReadOnlyList<Finger> Fingers => _fingers;

        static float Tilt()
        {
            if (Accelerometer.current == null)
            {
                return 0f;
            }

            Vector3 down = Accelerometer.current.acceleration.ReadValue();
            return Mathf.Atan2(down.x, new Vector2(down.y, down.z).magnitude) * Mathf.Rad2Deg;
        }

        /// <summary>Lays the controls out again and shows those that <paramref name="there"/> says.</summary>
        public void ArrangeButtons(System.Predicate<TouchControl> there)
        {
            Rect panel = _root.contentRect;
            bool moved = panel.size != _laidFor;
            _laidFor = panel.size;
            foreach (TouchFace face in _faces.Values)
            {
                if (moved || Arranging)
                {
                    face.Lie(Layout.Of(face.Control), Layout.Solid, panel.height, panel.width);
                }

                face.style.display = there(face.Control) ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        void Draw(TouchSight sight)
        {
            ArrangeButtons(sight.Shows);
            foreach (TouchFace face in _faces.Values)
            {
                face.Show(_hands.IsDown(face.Control), Vector2.zero, 0f);
            }

            _faces[TouchControl.Talk].Say(_talk.AtCounter ? "Buy" : "Talk");
            _faces[TouchControl.Sprint].Show(_hands.Stick.Sprints, Vector2.zero, 0f);
            _faces[TouchControl.Enter]
                .Say(
                    sight.Driving ? "Get out"
                    : _player.CanRight ? "Lift"
                    : "Get in"
                );
            _faces[TouchControl.Wheel].Show(_hands.WheelTurn != 0f, Vector2.zero, _hands.WheelTurn);
            TouchFace stick = _faces[TouchControl.Stick];
            stick.Show(_hands.Stick.Running, new Vector2(_hands.Stick.X, _hands.Stick.Y), 0f);
            float high = _root.contentRect.height;
            TouchPlace home = Layout.Of(TouchControl.Stick);
            float x = _hands.Stick.Held ? _hands.Stick.MiddleX : TouchLayout.FromLeft(home, _root.contentRect.width / Mathf.Max(1f, high));
            float y = _hands.Stick.Held ? _hands.Stick.MiddleY : home.Up;
            stick.LieAt(new Vector2(x * high, high - y * high));
        }
    }
}
