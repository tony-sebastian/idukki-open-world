using System;
using System.Collections.Generic;
using Idukki.Player;
using Idukki.Rules.Home;
using Idukki.Rules.Saves;
using UnityEngine.UIElements;

namespace Idukki.UI
{
    /// <summary>The rows of a textile shop: every piece with its name and what it costs, the one he tries on lit.</summary>
    sealed class ClothesList
    {
        readonly ScrollView _list;
        readonly List<(Button row, Label price)> _rows = new List<(Button row, Label price)>();

        public ClothesList(ScrollView list) => _list = list;

        public void Fill(Wardrobe clothes, Action<int> tryOn)
        {
            _list.Clear();
            _rows.Clear();
            for (int i = 0; i < clothes.All.Length; i++)
            {
                int piece = i;
                var row = new Button(() => tryOn(piece));
                row.AddToClassList("dress__row");
                row.Add(Words(clothes.All[i].Name, "dress__name"));
                Label price = Words("", "dress__price");
                price.name = "price";
                row.Add(price);
                _list.Add(row);
                _rows.Add((row, price));
            }
        }

        public void Refresh(Wardrobe clothes, int mine)
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                _rows[i].row.EnableInClassList("dress__row--on", i == clothes.On);
                _rows[i].price.text = ClothesWords.Beside(i == mine, clothes.Owns(i), Rupees.Written(clothes.All[i].Price));
            }
        }

        static Label Words(string words, string style)
        {
            var label = new Label(words) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(style);
            return label;
        }
    }
}
