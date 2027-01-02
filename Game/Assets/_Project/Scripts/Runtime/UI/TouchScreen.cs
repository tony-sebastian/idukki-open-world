using System.Collections.Generic;
using Idukki.Player;
using OpenWorld.Controls;
using OpenWorld.Player;
using OpenWorld.Rules.OnFoot;
using OpenWorld.Rules.Touch;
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
        const string LearnedKey = "Idukki.Touch.Learned";
        const string SteeringKey = "Idukki.Touch.Steering";
        const float LookPoints = 900f; // what a mouse would report for a finger that crosses the height of the screen

        readonly TouchHands _hands = new TouchHands();
        readonly List<Finger> _fingers = new List<Finger>();
        TouchDevices _devices;
        TouchFaces _faces;
        TouchLearned _learned;
        HomeLife _home;
        PlayerSession _player;
        PlayerWalker _walker;
        Talk _talk;
        FareWork _fares;
        Combat.Urumi _urumi;

        [AutoStaticsCleanup]
        public static TouchScreen Instance { get; private set; }
        public TouchLayout Layout { get; private set; }
        public Steering Steering { get; private set; }

        /// <summary>While he arranges the buttons they do nothing.</summary>
        public bool Arranging { get; set; }

        /// <summary>
        /// Whether the game is played with the fingers: on a phone, or on a computer that is asked to play one. Asked anew each time, so that no order of
        /// starting can make a phone show a computer's keys.
        /// </summary>
        public static bool Asked =>
            Application.isMobilePlatform || System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-idukki-touch") >= 0;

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
            _home = _player.GetComponent<HomeLife>();
            _learned = TouchLearned.Read(PlayerPrefs.GetString(LearnedKey, ""));
            _faces = new TouchFaces(GetComponent<UIDocument>().rootVisualElement);
            if (Accelerometer.current != null)
            {
                InputSystem.EnableDevice(Accelerometer.current);
            }
        }

        void OnDisable()
        {
            _devices?.Dispose();
            Instance = null;
        }

        public void Keep()
        {
            PlayerPrefs.SetString(LayoutKey, Layout.Write());
            PlayerPrefs.SetInt(SteeringKey, (int)Steering);
            PlayerPrefs.Save();
            _faces.LayAgain();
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
                _talk.Near || _talk.AtCounter || _home.Offer.Length > 0,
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
            if (_learned.Use(_hands, Time.unscaledDeltaTime))
            {
                PlayerPrefs.SetString(LearnedKey, _learned.Write());
            }

            var offers = new TouchOffers(
                _player.CanRight && !_player.CanGetIn,
                _talk.AtCounter,
                _talk.Near ? "" : _home.Offer,
                _fares.Offer
            );
            _faces.Draw(_hands, Layout, sight, offers, _learned);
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
                var finger = new Finger(touch.touchId.ReadValue(), at.x / high, at.y / high);
                if (!DevTools.TopView.Takes(finger.Id, finger.X, finger.Y))
                {
                    _fingers.Add(finger);
                }
            }

            DevTools.TopView.FingersDone();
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

        /// <summary>The controls as he arranges them.</summary>
        public void ArrangeButtons(TouchSight all, TouchControl chosen)
        {
            _faces.LayAgain();
            _faces.Arrange(Layout, c => all.Shows(c) && TouchLayout.CanMove(c));
            _faces.ShowToArrange(all, chosen);
        }
    }
}
