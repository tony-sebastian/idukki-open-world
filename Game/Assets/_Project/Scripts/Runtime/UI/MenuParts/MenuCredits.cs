using System;
using UnityEngine.UIElements;

namespace Idukki.UI
{
    /// <summary>The page of thanks, from Credits.txt (Tools/dev/make_credits.py): "# " starts a heading, every other line is one entry.</summary>
    static class MenuCredits
    {
        const string Heading = "# ";

        public static void Fill(ScrollView list, string credits)
        {
            list.Clear();
            foreach (
                string line in credits
                    .Replace("{game}", Rules.GameName.Title, StringComparison.Ordinal)
                    .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            )
            {
                var label = new Label(line.Trim().TrimStart('#', ' '));
                label.AddToClassList(line.StartsWith(Heading, StringComparison.Ordinal) ? "keys__group" : "credit");
                list.Add(label);
            }
        }
    }
}
