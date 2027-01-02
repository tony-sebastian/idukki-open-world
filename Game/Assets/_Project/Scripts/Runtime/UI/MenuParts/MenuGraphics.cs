using System.Collections.Generic;
using Idukki.DevTools;
using OpenWorld.Core;
using OpenWorld.Rendering;
using OpenWorld.Rules.Display;
using OpenWorld.Rules.Picture;
using UnityEngine.UIElements;

namespace Idukki.UI
{
    /// <summary>Settings, Graphics: the hour, the level, what it means in figures, the window, and what is shown while playing.</summary>
    sealed class MenuGraphics
    {
        readonly VisualElement _facts;
        readonly Label _status;
        readonly Label _size;
        readonly Button _smaller;
        readonly Button _larger;
        readonly Toggle _fullScreen;
        readonly MenuRecording _recording;
        readonly MenuHours _hours;
        readonly Toggle _top;
        readonly List<(Button Button, int Choice)> _quality = new List<(Button Button, int Choice)>();

        /// <param name="close">Closes the menu, so that the game can be measured.</param>
        public MenuGraphics(VisualElement root, MenuForm form, System.Action close)
        {
            _facts = root.Q("level-facts");
            _status = root.Q<Label>("quality-status");
            _size = root.Q<Label>("size");
            root.Q("q-5").There(!TouchScreen.Asked);
            for (int choice = -1; choice < PictureLevel.Count(TouchScreen.Asked); choice++)
            {
                Offer(root.Q<Button>(choice < 0 ? "q-auto" : "q-" + choice), choice, form);
            }

            form.Click("measure", () =>
            {
                CostProbe.Begin(new[] { (int)QualityLevels.Instance.Current });
                close();
            });

            _recording = new MenuRecording(root, form, close);
            _hours = new MenuHours(root, form);
            _smaller = form.Click("size-less", () => Resize(-1));
            _larger = form.Click("size-more", () => Resize(1));
            _fullScreen = form.Switch("fullscreen", !DisplayMode.Windowed, on =>
            {
                DisplayMode.SetWindowed(!on);
                ShowSize();
            });
            form.Switch("show-fps", GameSettings.ShowFps, on => GameSettings.ShowFps = on);
            _top = form.Switch("top-view", TopView.Instance, TopView.Show);
            form.Switch("moving-blur", GameSettings.MovingBlur, on =>
            {
                GameSettings.MovingBlur = on;
                MovingBlur.Set(QualityLevels.Instance.Now);
            });
            form.Switch("malayalam", GameSettings.MalayalamLetters, on => GameSettings.MalayalamLetters = on);
            form.Switch("gore", GameSettings.Gore, on => GameSettings.Gore = on);
            form.Switch("vehicle-damage", GameSettings.VehicleDamage, on => GameSettings.VehicleDamage = on);
        }

        /// <summary>The page has been opened.</summary>
        public void Begin()
        {
            _fullScreen.SetValueWithoutNotify(!DisplayMode.Windowed);
            _top.SetValueWithoutNotify(TopView.Instance);
            _recording.Show();
            _hours.Show();
            ShowSize();
            Refresh();
        }

        /// <summary>Which level is in use, and how it does.</summary>
        public void Refresh()
        {
            QualityLevels levels = QualityLevels.Instance;
            int chosen = levels.Automatic ? -1 : (int)levels.Current;
            foreach ((Button button, int choice) in _quality)
            {
                button.EnableInClassList("choice--on", choice == chosen);
                if (choice < 0)
                {
                    button.Q<Label>(className: "choice__name").text = QualityWords.Auto(
                        levels.Automatic,
                        QualityLevels.NameOf(levels.Current)
                    );
                }
            }

            _status.text = QualityWords.Status(levels.Automatic, QualityLevels.NameOf(levels.Current), levels.Fps);
            _facts.Clear();
            foreach ((string name, string value) in QualityLevels.Describe(levels.Current))
            {
                _facts.Add(Fact(name, value));
            }
        }

        void Offer(Button button, int choice, MenuForm form)
        {
            button.Q<Label>(className: "choice__note").text = QualityWords.Note(choice, TouchScreen.Asked);
            form.Click(button, () =>
            {
                QualityLevels.Instance.Choose(choice);
                Refresh();
            });
            _quality.Add((button, choice));
        }

        static VisualElement Fact(string name, string value)
        {
            var tile = new VisualElement();
            tile.AddToClassList("fact");
            tile.Add(Written(name, "fact__name"));
            tile.Add(Written(value, "fact__value"));
            return tile;
        }

        static Label Written(string text, string look)
        {
            var label = new Label(text);
            label.AddToClassList(look);
            return label;
        }

        void Resize(int by)
        {
            DisplayMode.Step(by);
            ShowSize();
        }

        void ShowSize()
        {
            _size.text = DisplayMode.Name;
            _smaller.SetEnabled(DisplayMode.CanStep(-1));
            _larger.SetEnabled(DisplayMode.CanStep(1));
        }
    }
}
