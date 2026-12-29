using System.Collections.Generic;
using Idukki.Player;
using Idukki.Vehicles;
using UnityEngine;

namespace Idukki.World
{
    /// <summary>
    /// The other vehicles on the roads round the player. A handful is enough, because they move with him: one that has been left behind or is stuck
    /// where nobody sees it is put back on the road somewhere ahead, out of sight. Fewer on the lowest graphics levels.
    /// </summary>
    public sealed class Traffic : MonoBehaviour
    {
        const float Nearest = 85f, Furthest = 230f, LeftBehind = 290f, Every = 0.7f, GivesUpAfter = 9f;

        [SerializeField] GameObject[] _prefabs = new GameObject[0];
        [SerializeField] int _most = 7, _fewest = 3;

        public static Traffic Instance { get; private set; }
        public IReadOnlyList<TrafficDriver> Vehicles => _out;

        readonly List<TrafficDriver> _out = new List<TrafficDriver>(); readonly List<int> _next = new List<int>(), _near = new List<int>(); readonly System.Random _chance = new System.Random(20261228); float _wait = 0.5f; bool _on = true;

        public void Configure(GameObject[] prefabs) => _prefabs = prefabs;

        /// <summary>Turns the traffic off (and takes it off the roads) or on.</summary>
        public bool On { get => _on; set { _on = value; if (value) return; foreach (TrafficDriver t in _out) if (t && t.enabled) Destroy(t.gameObject); _out.Clear(); } }

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            if (!_on || _prefabs.Length == 0 || !RoadGraph.Instance || !PlayerSession.Instance || (WorldStreamer.Instance && !WorldStreamer.Instance.Ready) || (_wait -= Time.deltaTime) > 0f) return;
            _wait = Every; Vector3 player = PlayerSession.Instance.transform.position; _out.RemoveAll(t => !t || !t.enabled);        // taken by the player, or gone
            int wanted = Rendering.QualityLevels.Instance && Rendering.QualityLevels.Instance.Current == Rendering.QualityLevels.Level.ExtraLow ? _fewest : _most; if (Daylight.Instance) wanted = Mathf.Max(1, Mathf.RoundToInt(wanted * Mathf.Lerp(1f, 0.35f, Daylight.Instance.Late)));
            foreach (TrafficDriver t in _out)
            {
                float away = Vector3.Distance(t.transform.position, player); bool hidden = !Seen(t.transform.position);
                if (away > LeftBehind || (hidden && away > 40f && (t.StuckFor > GivesUpAfter || t.Lost || t.transform.up.y < 0.4f))) { Send(t, player); return; }
            }
            if (_out.Count >= wanted) return;
            var made = Instantiate(_prefabs[_out.Count % _prefabs.Length], new Vector3(0f, -500f, 0f), Quaternion.identity, transform).GetComponent<TrafficDriver>();
            if (Send(made, player)) _out.Add(made); else Destroy(made.gameObject);
        }

        // Puts a vehicle on a road round the player, where he does not see it appear and nothing stands already.
        bool Send(TrafficDriver driver, Vector3 player)
        {
            RoadGraph road = RoadGraph.Instance;
            road.Around(player, Furthest, _near); if (_near.Count == 0) return false;
            for (int tries = 0; tries < 60; tries++)
            {
                int at = _near[_chance.Next(_near.Count)]; Vector3 p = road.Point(at); float away = Vector3.Distance(p, player);
                if (away < Nearest || away > Furthest || (WorldStreamer.Instance && !WorldStreamer.Instance.IsLoaded(p)) || road.HalfWidth(at) < driver.NeedsHalfWidth || (away < 150f && Seen(p))) continue;
                road.Next(at, _next); if (_next.Count < 2) continue; int towards = _next[_chance.Next(2)];
                if ((road.Point(towards) - p).sqrMagnitude < 0.5f || Physics.CheckSphere(p + Vector3.up * 2.2f, 1.8f, ~0, QueryTriggerInteraction.Ignore)) continue;
                bool taken = false; foreach (VehicleController v in VehicleController.All) if (v.gameObject != driver.gameObject && (v.transform.position - p).sqrMagnitude < 20f * 20f) { taken = true; break; }
                if (taken) continue;
                driver.SetOff(at, towards, _chance.Next()); return true;
            }
            return false;
        }

        /// <summary>Whether the player can see a place.</summary>
        public static bool Seen(Vector3 at)
        {
            Camera eye = Camera.main; if (!eye) return false; Vector3 v = eye.WorldToViewportPoint(at + Vector3.up); if (v.z <= 0f || v.x < -0.1f || v.x > 1.1f || v.y < -0.1f || v.y > 1.1f) return false;
            return !Physics.Linecast(eye.transform.position, at + Vector3.up * 1.6f, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore) || (hit.point - at).sqrMagnitude < 9f;
        }
    }
}
