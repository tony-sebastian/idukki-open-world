using System.Collections.Generic;
using Idukki.People;
using Idukki.Player;
using UnityEngine;

namespace Idukki.World
{
    /// <summary>
    /// People on their way somewhere along the roads: to the shop, from the bus, home from school. Like the traffic they are a few who go with the player: one left behind is set on the road again
    /// further on, where he is not seen to appear. More of them in a village than between villages. In the rain they put up umbrellas.
    /// </summary>
    public sealed class Passersby : MonoBehaviour
    {
        const float Nearest = 55f, Furthest = 130f, LeftBehind = 165f, Every = 0.45f, VillageWithin = 230f;

        sealed class Walk { public Person Who; public int From, At; public float Side; public Vector3 Way; public float Slow; public Vector3 Was; }

        [SerializeField] GameObject[] _prefabs = new GameObject[0]; [SerializeField] Material[] _umbrellas = new Material[0]; [SerializeField] int _inVillage = 9, _outside = 3;

        public static Passersby Instance { get; private set; }
        readonly List<Walk> _out = new List<Walk>(); readonly List<int> _near = new List<int>(), _next = new List<int>(); readonly System.Random _dice = new System.Random(20261229); float _wait = 1f; int _made; bool _on = true;

        public int Count => _out.Count;
        /// <summary>Everybody who is walking the roads now.</summary>
        public IEnumerable<Person> People { get { foreach (Walk w in _out) if (w.Who) yield return w.Who; } }
        public bool On { get => _on; set { _on = value; if (value) return; foreach (Walk w in _out) if (w.Who) Destroy(w.Who.gameObject); _out.Clear(); } }

        public void Configure(GameObject[] prefabs, Material[] umbrellas) { _prefabs = prefabs; _umbrellas = umbrellas; }

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>One of the umbrella cloths, for whoever needs one.</summary>
        public Material Cloth(int seed) => _umbrellas.Length == 0 ? null : _umbrellas[Mathf.Abs(seed) % _umbrellas.Length];

        void Update()
        {
            if (!_on || _prefabs.Length == 0 || !RoadGraph.Instance || !PlayerSession.Instance || WorldStreamer.Instance && !WorldStreamer.Instance.Ready) return; Vector3 me = PlayerSession.Instance.transform.position;
            for (int i = _out.Count - 1; i >= 0; i--)
            {
                Walk w = _out[i]; if (!w.Who || w.Who.Dead) { _out.RemoveAt(i); continue; } if (w.Who.Afraid || w.Who.Fights || w.Who.Down) continue;
                Vector3 to = Spot(w) - w.Who.transform.position; to.y = 0f; if (to.magnitude < 1.4f && !Onward(w)) { w.At = w.From; w.Way = -w.Way; }          // the end of the road: back again
            }
            if ((_wait -= Time.deltaTime) > 0f) return; _wait = Every; bool village = false; foreach (Shop s in Shop.All) if ((s.transform.position - me).sqrMagnitude < VillageWithin * VillageWithin) { village = true; break; }
            int wanted = village ? _inVillage : _outside; var levels = Rendering.QualityLevels.Instance; if (levels && levels.Current == Rendering.QualityLevels.Level.ExtraLow) wanted = Mathf.Max(1, wanted / 3); else if (levels && levels.Current == Rendering.QualityLevels.Level.Low) wanted = Mathf.Max(2, wanted / 2);
            if (Daylight.Instance) wanted = Mathf.RoundToInt(wanted * Mathf.Lerp(Mathf.Lerp(1f, 0.6f, Daylight.Dark), 0.1f, Daylight.Instance.Late));          // home in the evening, hardly anybody at night
            for (int i = _out.Count - 1; i >= 0; i--)
            {
                Walk w = _out[i]; Vector3 at = w.Who.transform.position; float away = Vector3.Distance(at, me); w.Slow = (at - w.Was).sqrMagnitude < 0.04f ? w.Slow + Every : 0f; w.Was = at; if (away < LeftBehind && !(w.Slow > 14f && away > 25f && !Traffic.Seen(at)) && !(_out.Count > wanted && away > 60f && !Traffic.Seen(at))) continue;
                Destroy(w.Who.gameObject); _out.RemoveAt(i);
            }
            if (_out.Count < wanted) SetOff(me);
        }

        // Beside the tarmac, on the side he keeps to.
        Vector3 Spot(Walk w) { RoadGraph road = RoadGraph.Instance; Vector3 way = w.Way; way.y = 0f; way.Normalize(); return road.Point(w.At) + Vector3.Cross(Vector3.up, way) * (w.Side * (road.HalfWidth(w.At) + 0.25f)); }

        bool Onward(Walk w)
        {
            RoadGraph road = RoadGraph.Instance; int on = road.GoOn(w.Way, w.From, w.At, _dice, _next); if (on < 0) return false; Vector3 way = road.Point(on) - road.Point(w.At); if (new Vector2(way.x, way.z).sqrMagnitude > 0.2f) w.Way = way; w.From = w.At; w.At = on; w.Who.GoTo(Spot(w)); return true;
        }

        void SetOff(Vector3 me)
        {
            RoadGraph road = RoadGraph.Instance; road.Around(me, Furthest, _near); if (_near.Count == 0) return;
            for (int go = 0; go < 24; go++)
            {
                int at = _near[_dice.Next(_near.Count)]; Vector3 p = road.Point(at); float away = Vector3.Distance(p, me); if (away < Nearest || WorldStreamer.Instance && !WorldStreamer.Instance.IsLoaded(p) || Traffic.Seen(p)) continue;
                road.Next(at, _next); if (_next.Count == 0) continue; int on = _next[_dice.Next(Mathf.Min(2, _next.Count))]; Vector3 way = road.Point(on) - p; if (new Vector2(way.x, way.z).sqrMagnitude < 0.2f) continue;
                bool pair = _dice.Next(5) < 2; float side = _dice.Next(4) == 0 ? -1f : 1f;          // most walk on the right, towards what comes
                for (int k = 0; k < (pair ? 2 : 1); k++)
                {
                    var w = new Walk { From = at, At = on, Way = way, Side = side }; Vector3 feet = Spot(w) - way.normalized * (0.2f + 0.9f * k); if (!Physics.Raycast(feet + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 6f, ~0, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.7f || hit.collider.attachedRigidbody || Physics.CheckSphere(hit.point + Vector3.up * 1f, 0.3f, ~0, QueryTriggerInteraction.Ignore)) return;
                    GameObject made = Instantiate(_prefabs[_made % _prefabs.Length], hit.point, Quaternion.LookRotation(new Vector3(way.x, 0f, way.z)), transform); made.name = "Passer-by"; w.Who = made.GetComponent<Person>(); w.Who.Configure(Person.Role.Bystander, _made++, false, Vector3.zero, 1.47f); w.Who.SetSeenWithin(150f); w.Who.GoTo(Spot(w)); w.Was = hit.point; _out.Add(w);
                }
                return;
            }
        }
    }
}
