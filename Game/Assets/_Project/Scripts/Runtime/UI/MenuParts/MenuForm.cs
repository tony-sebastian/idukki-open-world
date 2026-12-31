using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace Idukki.UI
{
    /// <summary>The things on a settings page: buttons, switches and sliders, each found by its name and joined to what it changes.</summary>
    sealed class MenuForm
    {
        readonly VisualElement _root;
        readonly Action _clicked;

        /// <param name="clicked">Called at every press of a button, for its sound.</param>
        public MenuForm(VisualElement root, Action clicked)
        {
            _root = root;
            _clicked = clicked;
        }

        public Button Click(string name, Action does)
        {
            var button = _root.Q<Button>(name);
            Click(button, does);
            return button;
        }

        public void Click(Button button, Action does)
        {
            button.clicked += () =>
            {
                _clicked();
                does();
            };
        }

        public Toggle Switch(string name, bool value, Action<bool> changed)
        {
            var toggle = _root.Q<Toggle>(name);
            toggle.SetValueWithoutNotify(value);
            toggle.RegisterValueChangedCallback(e => changed(e.newValue));
            return toggle;
        }

        public void Slide(string name, float value, Action<float> changed, string form)
        {
            var slider = _root.Q<Slider>(name);
            var shown = _root.Q<Label>(name + "-value");
            slider.SetValueWithoutNotify(value);
            shown.text = value.ToString(form, CultureInfo.InvariantCulture);
            slider.RegisterValueChangedCallback(e =>
            {
                changed(e.newValue);
                shown.text = e.newValue.ToString(form, CultureInfo.InvariantCulture);
            });
        }

        /// <summary>A slider for a volume, shown as 0 to 100.</summary>
        public void Volume(string name, float value, Action<float> changed)
        {
            Slide(name, Mathf.Round(value * 100f), v => changed(v / 100f), "0");
        }
    }
}
