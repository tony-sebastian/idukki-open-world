using System.Collections.Generic;
using System.Linq;
using Idukki.People;
using Idukki.Player;
using Idukki.Rendering;
using Idukki.Rules.People;
using UnityEngine;

namespace Idukki.World
{
    /// <summary>
    /// People on their way somewhere along the roads: to the shop, from the bus, home from school. Like the traffic they are a few who go with the player:
    /// one left behind is set on the road again further on, where he is not seen to appear. More of them in a village than between villages. In the rain
    /// they put up umbrellas. How many, who stays and who is taken away are rules (Rules/People/RoadWalkers).
    /// </summary>
    public sealed class Passersby : MonoBehaviour
    {
        const int Tries = 24;

        [SerializeField] GameObject[] _prefabs = new GameObject[0];
        [SerializeField] Material[] _umbrellas = new Material[0];
        [SerializeField] int _inVillage = 9;
        [SerializeField] int _outside = 3;

        readonly List<WalkAlongARoad> _out = new List<WalkAlongARoad>();
        readonly List<int> _near = new List<int>();
        readonly List<int> _next = new List<int>();
        readonly System.Random _dice = new System.Random(20261229);
        WalkersAtHand _people;
        float _wait = 1f;
        bool _on = true;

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
                if (!value) SendAllHome();
            }
        }

        static bool WorldIsThere => !WorldStreamer.Instance || WorldStreamer.Instance.Ready;

        public void Configure(GameObject[] prefabs, Material[] umbrellas)
        {
            _prefabs = prefabs;
            _umbrellas = umbrellas;
        }

        /// <summary>One of the umbrella cloths, for whoever needs one.</summary>
        public Material Cloth(int seed) => _umbrellas.Length == 0 ? null : _umbrellas[Mathf.Abs(seed) % _umbrellas.Length];

        void Awake()
        {
            Instance = this;
            _people = new WalkersAtHand(_prefabs, transform);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (!_on || _prefabs.Length == 0 || !RoadGraph.Instance || !PlayerSession.Instance || !WorldIsThere) return;
            Walk();
            _wait -= Time.deltaTime;
            if (_wait > 0f) return;
            _wait = RoadWalkers.LooksEvery;
            Vector3 player = PlayerSession.Instance.transform.position;
            int wanted = Wanted(player);
            TakeAway(player, wanted);
            if (_out.Count < wanted) SetOff(player);
        }

        void Walk()
        {
            for (int i = _out.Count - 1; i >= 0; i--)
            {
                if (!_out[i].Goes) _out.RemoveAt(i);
                else if (!_out[i].Troubled) _out[i].Step(_dice, _next);
            }
        }

        // Home in the evening, hardly anybody at night.
        int Wanted(Vector3 player)
        {
            QualityLevels levels = QualityLevels.Instance;
            int here = InAVillage(player) ? _inVillage : _outside;
            return RoadWalkers.Wanted(here, levels ? (int)levels.Current : 4, Daylight.Dark, Daylight.Instance ? Daylight.Instance.Late : 0f);
        }

        static bool InAVillage(Vector3 player)
        {
            foreach (Shop s in Shop.All)
            {
                if (Vector3.Distance(s.transform.position, player) < RoadWalkers.VillageWithin) return true;
            }

            return false;
        }

        void TakeAway(Vector3 player, int wanted)
        {
            for (int i = _out.Count - 1; i >= 0; i--)
            {
                if (!_out[i].TakenAway(player, _out.Count > wanted)) continue;
                _people.Give(_out[i].Who, !_out[i].Troubled);
                _out.RemoveAt(i);
            }
        }

        void SendAllHome()
        {
            foreach (WalkAlongARoad w in _out.Where(w => w.Who)) Destroy(w.Who.gameObject);
            _out.Clear();
            _people?.Clear();
        }

        void SetOff(Vector3 player)
        {
            RoadGraph road = RoadGraph.Instance;
            road.Around(player, RoadWalkers.Furthest, _near);
            for (int go = 0; go < Tries && _near.Count > 0; go++)
            {
                int at = _near[_dice.Next(_near.Count)];
                if (!CanAppear(road.Point(at), player)) continue;
                road.Next(at, _next);
                if (_next.Count == 0) continue;
                int on = _next[_dice.Next(Mathf.Min(2, _next.Count))];
                Vector3 way = road.Point(on) - road.Point(at);
                if (!WalkAlongARoad.Leads(way)) continue;
                SetOff(at, on, way);
                return;
            }
        }

        static bool CanAppear(Vector3 at, Vector3 player)
        {
            bool loaded = !WorldStreamer.Instance || WorldStreamer.Instance.IsLoaded(at);
            return loaded && RoadWalkers.FarEnoughToAppear(Vector3.Distance(at, player)) && !Traffic.Seen(at);
        }

        // One, or two together, one a little behind the other.
        void SetOff(int from, int to, Vector3 way)
        {
            int together = RoadWalkers.Pair(_dice.Next(5)) ? 2 : 1;
            float side = RoadWalkers.Side(_dice.Next(4));
            Quaternion facing = Quaternion.LookRotation(new Vector3(way.x, 0f, way.z));
            for (int k = 0; k < together; k++)
            {
                var walk = new WalkAlongARoad(from, to, way, side);
                if (!Stands(walk.Spot - way.normalized * (0.2f + 0.9f * k), out Vector3 feet)) return;
                walk.Begin(_people.Take(feet, facing));
                _out.Add(walk);
            }
        }

        // On ground that is neither steep nor moving, with room for him.
        static bool Stands(Vector3 at, out Vector3 feet)
        {
            bool hit = Physics.Raycast(at + Vector3.up * 3f, Vector3.down, out RaycastHit ground, 6f, ~0, QueryTriggerInteraction.Ignore);
            feet = ground.point;
            if (!hit || ground.normal.y < 0.7f || ground.collider.attachedRigidbody) return false;
            return !Physics.CheckSphere(feet + Vector3.up, 0.3f, ~0, QueryTriggerInteraction.Ignore);
        }
    }
}
