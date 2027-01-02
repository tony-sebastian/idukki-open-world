using System.Collections.Generic;
using Idukki.Player;
using Idukki.Rendering;
using Idukki.Rules.Vehicles;
using Idukki.Vehicles;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Idukki.World
{
    /// <summary>
    /// The other vehicles on the roads round the player: makes them, and puts them on the road where the rule wants them
    /// (Rules/Vehicles/RoadTraffic says how many, which are sent again, and where one may appear).
    /// </summary>
    public sealed partial class Traffic : MonoBehaviour
    {
        [SerializeField]
        GameObject[] _prefabs = System.Array.Empty<GameObject>();

        [SerializeField]
        GameObject _minnal;

        [SerializeField]
        GameObject _superFast;

        [SerializeField]
        int _most = 7;

        [SerializeField]
        int _fewest = 3;

        readonly List<TrafficDriver> _out = new List<TrafficDriver>();
        readonly PlaceOnTheRoad _places = new PlaceOnTheRoad(20261228);
        StateBus _bus;
        float _wait = 0.5f;
        bool _on = true;

        [AutoStaticsCleanup]
        public static Traffic Instance { get; private set; }

        public IReadOnlyList<TrafficDriver> Vehicles => _out;

        /// <summary>Turns the traffic off (and takes it off the roads) or on.</summary>
        public bool On
        {
            get => _on;
            set
            {
                _on = value;
                if (value)
                {
                    return;
                }

                foreach (TrafficDriver t in _out)
                {
                    if (t && t.enabled)
                    {
                        Destroy(t.gameObject);
                    }
                }

                _out.Clear();
            }
        }

        static bool WorldIsThere =>
            RoadGraph.Instance && PlayerSession.Instance && (!WorldStreamer.Instance || WorldStreamer.Instance.Ready);

        StateBus Bus => _bus ??= new StateBus(_minnal, _superFast);

        /// <param name="prefabs">All but the buses.</param><param name="minnal">By night.</param><param name="superFast">By day.</param>
        public void Configure(GameObject[] prefabs, GameObject minnal, GameObject superFast)
        {
            _prefabs = prefabs;
            _minnal = minnal;
            _superFast = superFast;
        }

        void Awake() => Instance = this;

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        void Update()
        {
            if (!_on || _prefabs.Length == 0 || !WorldIsThere)
            {
                return;
            }

            _wait -= Time.deltaTime;
            if (_wait > 0f)
            {
                return;
            }

            _wait = RoadTraffic.LooksEvery;
            Vector3 player = PlayerSession.Instance.transform.position;
            _out.RemoveAll(t => !t || !t.enabled); // taken by the player, or gone
            if (Bus.GoesHome(player) is { } over)
            {
                _out.Remove(over);
                Destroy(over.gameObject);
            }

            if (OneIsSentAgain(player))
            {
                return;
            }

            if (_out.Count < Wanted())
            {
                OneMore(player);
            }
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
                if (!RoadTraffic.SentAgain(Vector3.Distance(at, player), InView.Sees(at), t.StuckFor, t.Lost, t.transform.up.y))
                {
                    continue;
                }

                _places.Send(t, player);
                return true;
            }

            return false;
        }

        void OneMore(Vector3 player)
        {
            GameObject kind = Bus.Or(_prefabs, _out.Count);
            var made = Instantiate(kind, new Vector3(0f, -500f, 0f), Quaternion.identity, transform).GetComponent<TrafficDriver>();
            if (_places.Send(made, player))
            {
                _out.Add(made);
                Bus.Note(kind, made);
            }
            else
            {
                Destroy(made.gameObject);
            }
        }
    }
}
