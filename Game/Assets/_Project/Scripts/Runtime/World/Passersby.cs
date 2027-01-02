using System.Collections.Generic;
using System.Linq;
using Idukki.People;
using Idukki.Player;
using Idukki.Rendering;
using Idukki.Rules.People;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Idukki.World
{
    /// <summary>
    /// People on their way somewhere along the roads: to the shop, from the bus, home from school. Like the traffic they are a few who go with the player:
    /// one left behind is set on the road again further on, where he is not seen to appear. More of them in a village than between villages. In the rain
    /// they put up umbrellas. How many, who stays and who is taken away are rules (Rules/People/RoadWalkers).
    /// </summary>
    public sealed partial class Passersby : MonoBehaviour
    {
        [SerializeField]
        GameObject[] _prefabs = System.Array.Empty<GameObject>();

        [SerializeField]
        Material[] _umbrellas = System.Array.Empty<Material>();

        [SerializeField]
        Material[] _childrensUmbrellas = System.Array.Empty<Material>();

        [SerializeField]
        Material _umbrellaSteel;

        [SerializeField]
        Material _umbrellaHandle;

        [SerializeField]
        int _inVillage = 4;

        [SerializeField]
        int _outside = 1;

        readonly List<WalkAlongARoad> _out = new List<WalkAlongARoad>();
        readonly List<int> _next = new List<int>();
        readonly System.Random _dice = new System.Random(20261229);
        WalkersAtHand _people;
        SettingOff _setOff;
        float _wait = 1f;
        bool _on = true;

        [AutoStaticsCleanup]
        public static Passersby Instance { get; private set; }

        public int Count => _out.Count;

        /// <summary>Everybody who is walking the roads now.</summary>
        public IEnumerable<Person> People => _out.Where(w => w.Who).Select(w => w.Who);

        public bool On
        {
            get => _on;
            set
            {
                _on = value;
                if (!value)
                {
                    SendAllHome();
                }
            }
        }

        static bool WorldIsThere => !WorldStreamer.Instance || WorldStreamer.Instance.Ready;

        public void Configure(GameObject[] prefabs, (Material[] GrownUps, Material[] Children) umbrellas, Material steel, Material handle)
        {
            _prefabs = prefabs;
            _umbrellas = umbrellas.GrownUps;
            _childrensUmbrellas = umbrellas.Children;
            _umbrellaSteel = steel;
            _umbrellaHandle = handle;
        }

        /// <summary>An umbrella's ribs and shaft.</summary>
        public Material Steel => _umbrellaSteel;

        public Material Handle => _umbrellaHandle;

        /// <summary>One of the umbrella cloths, for whoever needs one.</summary>
        public Material Cloth(int seed, bool child)
        {
            Material[] of = child ? _childrensUmbrellas : _umbrellas;
            return of.Length == 0 ? null : of[(seed & int.MaxValue) % of.Length];
        }

        void Awake()
        {
            Instance = this;
            _people = new WalkersAtHand(_prefabs, transform);
            _setOff = new SettingOff(_people, _dice);
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        void Update()
        {
            if (!_on || _prefabs.Length == 0 || !RoadGraph.Instance || !PlayerSession.Instance || !WorldIsThere)
            {
                return;
            }

            Walk();
            _wait -= Time.deltaTime;
            if (_wait > 0f)
            {
                return;
            }

            _wait = RoadWalkers.LooksEvery;
            Vector3 player = PlayerSession.Instance.transform.position;
            int wanted = Wanted(player);
            TakeAway(player, wanted);
            if (_out.Count < wanted)
            {
                _setOff.Somebody(player, _out);
            }
        }

        void Walk()
        {
            for (int i = _out.Count - 1; i >= 0; i--)
            {
                if (!_out[i].Goes)
                {
                    _out.RemoveAt(i);
                }
                else if (!_out[i].Troubled)
                {
                    _out[i].Step(_dice, _next);
                }
            }
        }

        // Home in the evening, hardly anybody at night.
        int Wanted(Vector3 player)
        {
            QualityLevels levels = QualityLevels.Instance;
            int here = InAVillage(player) ? _inVillage : _outside;
            return RoadWalkers.Wanted(
                here,
                levels ? (int)levels.Current : 4,
                Daylight.Dark,
                Daylight.Instance ? Daylight.Instance.Late : 0f
            );
        }

        static bool InAVillage(Vector3 player)
        {
            return Shop.All.Exists(s => Vector3.Distance(s.transform.position, player) < RoadWalkers.VillageWithin);
        }

        void TakeAway(Vector3 player, int wanted)
        {
            for (int i = _out.Count - 1; i >= 0; i--)
            {
                if (!_out[i].TakenAway(player, _out.Count > wanted))
                {
                    continue;
                }

                _people.Give(_out[i].Who, !_out[i].Troubled);
                _out.RemoveAt(i);
            }
        }

        void SendAllHome()
        {
            foreach (WalkAlongARoad w in _out.Where(w => w.Who))
            {
                Destroy(w.Who.gameObject);
            }

            _out.Clear();
            _people?.Clear();
        }
    }
}
