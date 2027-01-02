using OpenWorld.Rules.Touch;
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
            _steering = new Button(NextSteering) { text = Ways[(int)_screen.Steering], name = "touch-steering" };
            _steering.AddToClassList("btn");
            _steering.AddToClassList("btn--small");
            var row = new VisualElement();
            row.AddToClassList("row");
            var label = new Label("Steer a vehicle by");
            label.AddToClassList("row__label");
            row.Add(label);
            row.Add(_steering);
            page.Insert(2, row);
        }

        /// <summary>The menu goes, and the controls are to be arranged.</summary>
        public void Begin(PauseMenu menu)
        {
            menu.Root.style.display = DisplayStyle.None;
            _screen.Arranging = true;
            _bar = new VisualElement();
            _bar.AddToClassList("arrange");
            _chosenName = new Label();
            _chosenName.AddToClassList("arrange__name");
            _bar.Add(_chosenName);
            Press("Smaller", () => Grow(-Step));
            Press("Larger", () => Grow(Step));
            Press("Fainter", () => _screen.Layout.SeeThrough(_screen.Layout.Solid - 0.1f));
            Press("Stronger", () => _screen.Layout.SeeThrough(_screen.Layout.Solid + 0.1f));
            _set = Press("On foot", Swap);
            Press("Put back", () => _screen.Layout.PutBack());
            Press("Done", () => End(menu)).AddToClassList("btn--done");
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
            _steering.text = Ways[(int)_screen.Steering];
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

            _chosenName.text = Named(_chosen);
            var all = new TouchSight(_driving, true, true, false, false, false, true, true, true, false, _screen.Steering);
            _screen.ArrangeButtons(all, _chosen);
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
        }

        static string Named(TouchControl control)
        {
            string word = TouchWords.On(control, default, default).Word;
            return word.Length > 0 ? word : control.ToString();
        }

        void Choose(Finger finger, TouchSight all, float wide)
        {
            foreach (TouchControl control in TouchLayout.All)
            {
                if (!all.Shows(control) || !TouchLayout.CanMove(control) || _screen.Layout.Off(control, finger.X, finger.Y, wide) > 1f)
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
