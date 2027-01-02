using Idukki.Core;
using Idukki.Player;
using OpenWorld.Core;
using UnityEngine.UIElements;

namespace Idukki.UI
{
    /// <summary>What somebody has just said, as said, and what it means.</summary>
    sealed class HudSubtitle
    {
        readonly VisualElement _band;
        readonly Label _said;
        readonly Label _means;
        readonly Talk _talk;
        string _shown = "";

        public HudSubtitle(VisualElement root, Talk talk)
        {
            _band = root.Q("subtitle");
            _said = root.Q<Label>("said");
            _means = root.Q<Label>("means");
            _talk = talk;
        }

        public void Step()
        {
            string said = _talk.Speaking ? _talk.Said : "";
            if (said == _shown)
            {
                return;
            }

            _shown = said;
            _band.There(said.Length > 0);
            string script = GameSettings.MalayalamLetters ? Malayalam.Of(said) : null;
            _said.EnableInClassList("hud__said--malayalam", script != null);
            _said.text = script ?? said;
            _means.text = _talk.Means;
        }
    }
}
