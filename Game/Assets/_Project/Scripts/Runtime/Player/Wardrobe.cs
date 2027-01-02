using System;
using Idukki.Core;
using Idukki.Rules.Saves;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>What the player can wear and what he has on. Clothes he has bought are his for good (SaveGame); the first are what he starts in.</summary>
    public sealed class Wardrobe : MonoBehaviour
    {
        [Serializable]
        public sealed class Outfit
        {
            public string Name;
            public int Price;
            public Material Cloth;
            public GameObject Extra;
        } // Extra: something worn over it, such as a mundu

        [SerializeField]
        Outfit[] _all = Array.Empty<Outfit>();

        [SerializeField]
        SkinnedMeshRenderer[] _cloth = Array.Empty<SkinnedMeshRenderer>();

        public Outfit[] All => _all;

        /// <summary>What he has on, as a number in <see cref="All"/>; while he tries something on, that.</summary>
        public int On { get; private set; }

        public void Configure(Outfit[] all, SkinnedMeshRenderer[] cloth)
        {
            _all = all;
            _cloth = cloth;
        }

        void Start() => Show(Mine());

        /// <summary>The clothes he owns and wears, by the saved game.</summary>
        public int Mine()
        {
            int i = Array.FindIndex(_all, o => o.Name == SaveGame.Current.Wearing);
            return i > 0 && Owns(i) ? i : 0;
        }

        public bool Owns(int i) => _all[i].Price == 0 || SaveGame.Current.Clothes.Contains(_all[i].Name);

        /// <summary>Shows him in some clothes, without buying them.</summary>
        public void Show(int i)
        {
            if (i < 0 || i >= _all.Length)
            {
                return;
            }

            On = i;
            foreach (SkinnedMeshRenderer r in _cloth)
            {
                if (r)
                {
                    r.sharedMaterial = _all[i].Cloth;
                }
            }

            for (int k = 0; k < _all.Length; k++)
            {
                if (_all[k].Extra)
                {
                    _all[k].Extra.SetActive(false);
                }
            }

            if (_all[i].Extra)
            {
                _all[i].Extra.SetActive(true);
            }
        }

        /// <summary>Puts on clothes he owns, or buys them first. False if he has not the money.</summary>
        public bool Wear(int i)
        {
            SavedGame game = SaveGame.Current;
            if (!Owns(i))
            {
                if (game.Money < _all[i].Price)
                {
                    return false;
                }

                game.Money -= _all[i].Price;
                game.Clothes.Add(_all[i].Name);
            }
            game.Wearing = _all[i].Name;
            Show(i);
            SaveGame.Write();
            return true;
        }
    }
}
