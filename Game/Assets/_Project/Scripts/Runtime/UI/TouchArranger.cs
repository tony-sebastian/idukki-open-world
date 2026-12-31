using Idukki.Rules.Touch;
using UnityEngine;
using UnityEngine.UIElements;

namespace Idukki.UI
{
    /// <summary>
    /// The page on which he arranges the touch controls: a button is dragged to where his thumb likes it, made larger or smaller, all of them more or
    /// less see-through, and everything can be put back. Opened from Settings, Controls.
    /// </summary>
    [RequireComponent(typeof(TouchScreen))]
    public sealed class TouchArranger : MonoBehaviour
    {
        static readonly string[] Ways = { "Arrows", "Wheel", "Tilt" };
        const float Step = 0.02f;

        TouchScreen _screen;
        VisualElement _bar;
        Label _chosenName;
        Button _steering;
        Button _set;
        TouchControl _chosen = TouchControl.Jump;
        int _finger = -1;
        bool _driving;

        public bool Open => _bar != null;

        void Start()
        {
            _screen = GetComponent<TouchScreen>();
            var menu = FindAnyObjectByType<PauseMenu>();
            VisualElement page = menu ? menu.Root?.Q("tabpage-controls") : null;
            if (page == null)
            {
                return;
            }

            var open = new Button(() => Begin(menu)) { text = "Arrange the buttons on the screen", name = "touch-arrange" };
            open.AddToClassList("btn");
            page.Insert(1, open); // under the page's heading
        }

        void Begin(PauseMenu menu)
        {
            menu.Root.style.display = DisplayStyle.None;
            _screen.Arranging = true;
            _bar = new VisualElement();
            _bar.style.position = Position.Absolute;
            _bar.style.left = _bar.style.right = 0f;
            _bar.style.top = 0f;
            _bar.style.flexDirection = FlexDirection.Row;
            _bar.style.justifyContent = Justify.Center;
            _bar.style.backgroundColor = new Color(0.05f, 0.08f, 0.06f, 0.92f);
            _chosenName = new Label();
            _chosenName.style.color = Color.white;
            _chosenName.style.minWidth = 170f;
            _chosenName.style.unityTextAlign = TextAnchor.MiddleCenter;
            _bar.Add(_chosenName);
            Press("Smaller", () => Grow(-Step));
            Press("Larger", () => Grow(Step));
            Press("Fainter", () => _screen.Layout.SeeThrough(_screen.Layout.Solid - 0.1f));
            Press("Stronger", () => _screen.Layout.SeeThrough(_screen.Layout.Solid + 0.1f));
            _set = Press("On foot", Swap);
            _steering = Press("Steer: " + Ways[(int)_screen.Steering], NextSteering);
            Press("Put back", () => _screen.Layout.PutBack());
            Press("Done", () => End(menu));
            GetComponent<UIDocument>().rootVisualElement.Add(_bar);
        }

        Button Press(string words, System.Action does)
        {
            var button = new Button(does) { text = words };
            button.AddToClassList("btn");
            _bar.Add(button);
            return button;
        }

        void Grow(float by)
        {
            _screen.Layout.Resize(_chosen, _screen.Layout.Of(_chosen).Size + by, Screen.width / (float)Screen.height);
        }

        void Swap()
        {
            _driving = !_driving;
            _set.text = _driving ? "At the wheel" : "On foot";
        }

        void NextSteering()
        {
            _screen.SteerBy((Steering)(((int)_screen.Steering + 1) % Ways.Length));
            _steering.text = "Steer: " + Ways[(int)_screen.Steering];
        }

        void End(PauseMenu menu)
        {
            _screen.Keep();
            _screen.Arranging = false;
            _bar.RemoveFromHierarchy();
            _bar = null;
            menu.Root.style.display = DisplayStyle.Flex;
        }

        void LateUpdate()
        {
            if (!Open)
            {
                return;
            }

            var all = new TouchSight(_driving, true, true, false, false, false, true, true, true, false, _screen.Steering);
            _screen.ArrangeButtons(all.Shows);
            float wide = Screen.width / (float)Screen.height;
            if (_screen.Fingers.Count == 0)
            {
                _finger = -1;
                return;
            }

            Finger finger = _screen.Fingers[0];
            if (_finger != finger.Id)
            {
                Choose(finger, all, wide);
            }
            else
            {
                _screen.Layout.Move(_chosen, finger.X, finger.Y, wide);
            }

            _chosenName.text = _chosen.ToString();
        }

        void Choose(Finger finger, TouchSight all, float wide)
        {
            foreach (TouchControl control in TouchLayout.All)
            {
                TouchPlace place = _screen.Layout.Of(control);
                var away = new Vector2(finger.X - TouchLayout.FromLeft(place, wide), finger.Y - place.Up);
                if (!all.Shows(control) || away.magnitude > place.Size * 0.5f)
                {
                    continue;
                }

                _chosen = control;
                _finger = finger.Id;
                return;
            }
        }
    }
}
