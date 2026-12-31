using System.Collections.Generic;
using Idukki.Player;
using Idukki.Rendering;
using Idukki.Rules.Vehicles;
using Idukki.Vehicles;
using UnityEngine;

namespace Idukki.World
{
    /// <summary>
    /// The other vehicles on the roads round the player: makes them, and puts them on the road where the rule wants them
    /// (Rules/Vehicles/RoadTraffic says how many, which are sent again, and where one may appear).
    /// </summary>
    public sealed class Traffic : MonoBehaviour
    {
        const float RoomNeeded = 1.8f;

        [SerializeField] GameObject[] _prefabs = new GameObject[0];
        [SerializeField] int _most = 7, _fewest = 3;

        readonly List<TrafficDriver> _out = new List<TrafficDriver>();
        readonly List<int> _next = new List<int>();
        readonly List<int> _near = new List<int>();
        readonly System.Random _chance = new System.Random(20261228);
        float _wait = 0.5f;
        bool _on = true;

        public static Traffic Instance { get; private set; }

        public IReadOnlyList<TrafficDriver> Vehicles => _out;

        /// <summary>Turns the traffic off (and takes it off the roads) or on.</summary>
        public bool On
        {
            get => _on;
            set
            {
                _on = value;
                if (value) return;
                foreach (TrafficDriver t in _out)
                {
                    if (t && t.enabled) Destroy(t.gameObject);
                }

                _out.Clear();
            }
        }

        static bool WorldIsThere => RoadGraph.Instance && PlayerSession.Instance && (!WorldStreamer.Instance || WorldStreamer.Instance.Ready);

        public void Configure(GameObject[] prefabs) => _prefabs = prefabs;

        /// <summary>Whether the player can see a place.</summary>
        public static bool Seen(Vector3 at)
        {
            Camera eye = Camera.main;
            if (!eye) return false;
            Vector3 v = eye.WorldToViewportPoint(at + Vector3.up);
            bool inThePicture = v.z > 0f && Mathf.Abs(v.x - 0.5f) <= 0.6f && Mathf.Abs(v.y - 0.5f) <= 0.6f;
            if (!inThePicture) return false;
            bool hidden = Physics.Linecast(eye.transform.position, at + Vector3.up * 1.6f, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore);
            return !hidden || (hit.point - at).sqrMagnitude < 9f;
        }

        void Awake() => Instance = this;

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (!_on || _prefabs.Length == 0 || !WorldIsThere) return;
            _wait -= Time.deltaTime;
            if (_wait > 0f) return;
            _wait = RoadTraffic.LooksEvery;
            Vector3 player = PlayerSession.Instance.transform.position;
            _out.RemoveAll(t => !t || !t.enabled);          // taken by the player, or gone
            if (OneIsSentAgain(player)) return;
            if (_out.Count < Wanted()) OneMore(player);
        }

        int Wanted()
        {
            QualityLevels levels = QualityLevels.Instance;
            bool lowest = levels && levels.Current == QualityLevels.Level.ExtraLow;
            return RoadTraffic.Wanted(_most, _fewest, lowest, Daylight.Instance ? Daylight.Instance.Late : 0f);
        }

        bool OneIsSentAgain(Vector3 player)
        {
            foreach (TrafficDriver t in _out)
            {
                Vector3 at = t.transform.position;
                if (!RoadTraffic.SentAgain(Vector3.Distance(at, player), Seen(at), t.StuckFor, t.Lost, t.transform.up.y)) continue;
                Send(t, player);
                return true;
            }

            return false;
        }

        void OneMore(Vector3 player)
        {
            GameObject kind = _prefabs[_out.Count % _prefabs.Length];
            var made = Instantiate(kind, new Vector3(0f, -500f, 0f), Quaternion.identity, transform).GetComponent<TrafficDriver>();
            if (Send(made, player)) _out.Add(made);
            else Destroy(made.gameObject);
        }

        // Puts a vehicle on a road round the player, where he does not see it appear and nothing stands already.
        bool Send(TrafficDriver driver, Vector3 player)
        {
            RoadGraph road = RoadGraph.Instance;
            road.Around(player, RoadTraffic.Furthest, _near);
            for (int tries = 0; tries < RoadTraffic.Tries && _near.Count > 0; tries++)
            {
                int at = _near[_chance.Next(_near.Count)];
                Vector3 p = road.Point(at);
                float away = Vector3.Distance(p, player);
                if (!RoadTraffic.FitsThere(away, road.HalfWidth(at), driver.NeedsHalfWidth)) continue;
                if (RoadTraffic.WouldBeNoticed(away) && Seen(p)) continue;
                road.Next(at, _next);
                if (_next.Count < 2) continue;
                int towards = _next[_chance.Next(2)];
                bool goesNowhere = (road.Point(towards) - p).sqrMagnitude < 0.5f;
                if (goesNowhere || !Free(p, driver)) continue;
                driver.SetOff(at, towards, _chance.Next());
                return true;
            }

            return false;
        }

        static bool Free(Vector3 p, TrafficDriver driver)
        {
            if (WorldStreamer.Instance && !WorldStreamer.Instance.IsLoaded(p)) return false;
            if (Physics.CheckSphere(p + Vector3.up * 2.2f, RoomNeeded, ~0, QueryTriggerInteraction.Ignore)) return false;
            foreach (VehicleController v in VehicleController.All)
            {
                if (v.gameObject != driver.gameObject && (v.transform.position - p).sqrMagnitude < RoadTraffic.Apart * RoadTraffic.Apart) return false;
            }

            return true;
        }
    }
}
