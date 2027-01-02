using System.Collections.Generic;
using OpenWorld.Rules.World;
using OpenWorld.World;
using UnityEngine.UIElements;

namespace Idukki.UI
{
    /// <summary>Settings: a button for every third hour. A press sets the clock of the game, and the day goes on from there.</summary>
    sealed class MenuHours
    {
        readonly Label _now;
        readonly List<Button> _buttons = new List<Button>();

        public MenuHours(VisualElement root, MenuForm form)
        {
            _now = root.Q<Label>("hour-now");
            VisualElement row = root.Q("hours");
            foreach (float hour in HoursToChoose.All)
            {
                var button = new Button { name = $"hour-{hour:0}", text = HoursToChoose.Word(hour) };
                button.AddToClassList("btn");
                button.AddToClassList("choice");
                button.AddToClassList("choice--hour");
                form.Click(button, () =>
                {
                    Daylight.Instance.Hour = hour;
                    Show();
                });
                row.Add(button);
                _buttons.Add(button);
            }
        }

        /// <summary>What the clock says, and the button nearest to it filled.</summary>
        public void Show()
        {
            Daylight day = Daylight.Instance;
            if (!day)
            {
                return;
            }

            _now.text = "It is " + day.Clock;
            int nearest = HoursToChoose.Nearest(day.Hour);
            for (int i = 0; i < _buttons.Count; i++)
            {
                _buttons[i].EnableInClassList("choice--on", i == nearest);
            }
        }
    }
}
