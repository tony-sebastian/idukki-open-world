using System.Collections.Generic;
using Idukki.Core;
using Idukki.Rules.Saves;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Idukki.World
{
    /// <summary>An open shop: what one gets at its counter, what it costs and how much good it does. The room itself is scenery.</summary>
    public sealed class Shop : MonoBehaviour
    {
        const float AtCounter = 1.5f;

        [NoAutoStaticsCleanup]
        public static readonly List<Shop> All = new List<Shop>();

        [SerializeField]
        string _trade = "";

        [SerializeField]
        string _sells = "";

        [SerializeField]
        string _said = "";

        [SerializeField]
        string _means = "";

        [SerializeField]
        int _price;

        [SerializeField]
        float _heals;

        [SerializeField]
        Transform _stand;

        [SerializeField]
        Transform _keeper;

        /// <summary>The words on its board, in English.</summary>
        public string Trade => _trade;

        /// <summary>What can be had here; empty where there is nothing for him yet.</summary>
        public string Sells => _sells;
        public int Price => _price;

        /// <summary>Where a customer stands, looking in; and where the shopkeeper stands.</summary>
        public Transform Stand => _stand;
        public Transform Keeper => _keeper;

        /// <summary>What the shopkeeper says as he hands it over, and what it means.</summary>
        public (string said, string means) Thanks => (_said, _means);

        public void Configure(
            string trade,
            string sells,
            int price,
            float heals,
            string said,
            string means,
            Transform stand,
            Transform keeper
        )
        {
            _trade = trade;
            _sells = sells;
            _price = price;
            _heals = heals;
            _said = said;
            _means = means;
            _stand = stand;
            _keeper = keeper;
        }

        void OnEnable() => All.Add(this);

        void OnDisable() => All.Remove(this);

        /// <summary>The shop at whose counter somebody stands, or null.</summary>
        public static Shop At(Vector3 where)
        {
            Shop best = null;
            float near = AtCounter * AtCounter;
            foreach (Shop s in All)
            {
                if (s._sells.Length == 0)
                {
                    continue;
                }

                Vector3 d = s._stand.position - where;
                if (Mathf.Abs(d.y) > 1.2f)
                {
                    continue;
                }

                d.y = 0f;
                if (d.sqrMagnitude < near)
                {
                    near = d.sqrMagnitude;
                    best = s;
                }
            }
            return best;
        }

        /// <summary>How much better one is for what is sold here.</summary>
        public float Heals => _heals;

        /// <summary>Pays; what it does for him is his own affair. False if he has not the money.</summary>
        public bool Buy()
        {
            SavedGame game = SaveGame.Current;
            if (game.Money < _price)
            {
                return false;
            }

            game.Money -= _price;
            SaveGame.Write();
            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => All.Clear();
    }
}
