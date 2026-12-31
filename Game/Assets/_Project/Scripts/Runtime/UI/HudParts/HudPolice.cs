using Idukki.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace Idukki.UI
{
    /// <summary>The police: how badly they want him, and how near they are to giving up.</summary>
    sealed class HudPolice
    {
        const int Lamps = 3;

        readonly VisualElement _panel;
        readonly VisualElement _fill;
        readonly Label _text;
        int _shown;

        public HudPolice(VisualElement root)
        {
            _panel = root.Q("police");
            _fill = root.Q("police-fill");
            _text = root.Q<Label>("police-text");
        }

        public void Step(Law law)
        {
            int level = law ? law.Level : 0;
            if (level != _shown)
            {
                _shown = level;
                _panel.There(level > 0);
                for (int i = 0; i < Lamps; i++)
                {
                    _panel.Q("lamp-" + i).EnableInClassList("lamp--on", i < level);
                }
            }

            if (level == 0)
            {
                return;
            }

            _text.Write(law.InSight ? "Police: they see you" : "Police: looking for you");
            _fill.Fill(1f - law.Forgotten);
            bool blinks = Time.unscaledTime % 0.8f < 0.4f;
            _panel.EnableInClassList("police--seen", law.InSight && blinks);
        }
    }
}
