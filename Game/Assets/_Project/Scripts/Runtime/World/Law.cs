using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Idukki.People;
using Idukki.Player;
using Idukki.Vehicles;
using UnityEngine;

namespace Idukki.World
{
    /// <summary>
    /// The police. Hurting people is reported if somebody sees it or the victim lives to tell; a patrol then comes by jeep along the roads, constables get down with their sticks and go for the
    /// player. Out of their sight long enough, they give up. Knocked out by them, or standing still when they have him, he is taken to the station, pays a fine and is let go.
    /// Three levels: a fight, a stabbing or somebody run over, somebody killed.
    /// </summary>
    public sealed class Law : MonoBehaviour
    {
        const float Hears = 45f, Sees = 70f, GetDownAt = 26f, Holds = 1.7f, HoldFor = 2.6f, LeftBehind = 150f;
        static readonly float[] TellAfter = { 0f, 6f, 4f, 3f }, ComeAfter = { 0f, 14f, 9f, 6f }, GiveUpAfter = { 0f, 40f, 60f, 85f }; static readonly int[] Fines = { 0, 2000, 10000, 40000 };

        [SerializeField] GameObject _jeep; [SerializeField] GameObject[] _constables = new GameObject[0];

        public static Law Instance { get; private set; }
        /// <summary>0: nobody is looking for him; 1 to 3 otherwise.</summary>
        public int Level { get; private set; }
        /// <summary>How near they are to giving up, 0 to 1.</summary>
        public float Forgotten => Level == 0 ? 0f : Mathf.Clamp01(_unseen / GiveUpAfter[Level]);
        public bool InSight { get; private set; }
        public IReadOnlyList<Person> Officers => _officers;
        /// <summary>How often he has been taken in. For tests.</summary>
        public int Arrests { get; private set; }

        readonly List<Person> _officers = new List<Person>(); readonly List<TrafficDriver> _jeeps = new List<TrafficDriver>(); readonly HashSet<TrafficDriver> _empty = new HashSet<TrafficDriver>(); float _unseen, _next, _look, _told, _held; int _telling; bool _taking, _met;

        public void Configure(GameObject jeep, GameObject[] constables) { _jeep = jeep; _constables = constables; }

        void Awake() => Instance = this;
        void OnEnable() { Combat.Fists.Hit += OnHit; Combat.Urumi.Cut += OnCut; }
        void OnDisable() { Combat.Fists.Hit -= OnHit; Combat.Urumi.Cut -= OnCut; if (Instance == this) Instance = null; }

        void OnHit(Person who, bool fell) => Report(who.Is == Person.Role.Police ? 2 : 1, who);
        void OnCut(Person who, bool died) => Report(died ? 3 : 2, who);
        /// <summary>The player has driven into somebody.</summary>
        public void RunOver(Person who) => Report(who.Dead ? 3 : 2, who);

        void Report(int level, Person victim)
        {
            if (Level >= level && Level > 0) { _unseen = 0f; return; } bool seen = !victim.Dead || victim.Is == Person.Role.Police; foreach (Person p in Person.All) if (p != victim && !p.Dead && !p.Down && (p.transform.position - victim.transform.position).sqrMagnitude < Hears * Hears) { seen = true; break; }
            if (!seen || level <= _telling) return; if (_telling == 0) _told = TellAfter[level]; _telling = level;
        }

        /// <summary>They look for him now. Used by reports, and by tests.</summary>
        public void Want(int level) { if (level <= Level) return; if (Level == 0) _next = ComeAfter[level]; Level = Mathf.Min(3, level); _unseen = 0f; }

        /// <summary>They stop looking: who is there walks off, the jeeps drive on.</summary>
        public void CallOff()
        {
            Level = 0; _met = false; _telling = 0; _unseen = _held = 0f; InSight = false; foreach (Person o in _officers) if (o && !o.Dead) { o.Chase(false); o.GetDown(o.transform.position, o.transform.position + o.transform.forward * 60f); } _officers.Clear(); foreach (TrafficDriver j in _jeeps) if (j) { if (_empty.Contains(j)) Destroy(j.gameObject, 45f); else j.Hunting = null; } _jeeps.Clear(); _empty.Clear();
        }

        void Update()
        {
            PlayerSession player = PlayerSession.Instance; if (!player || _taking) return; float dt = Time.deltaTime; if (dt <= 0f) return; if (_telling > 0 && (_told -= dt) <= 0f) { Want(_telling); _telling = 0; } if (Level == 0) return;
            Vector3 him = player.transform.position; if ((_look -= dt) <= 0f) { _look = 0.25f; Look(him); } _met |= InSight; _unseen = InSight ? 0f : _unseen + dt * (_met ? 1f : 0.25f);          // until they have come and seen him they are only on their way
             if (_unseen > GiveUpAfter[Level]) { CallOff(); Say("The police have given up"); return; }

            _jeeps.RemoveAll(j => !j); for (int i = _officers.Count - 1; i >= 0; i--) { Person o = _officers[i]; if (!o || o.Dead) { _officers.RemoveAt(i); continue; } if (Vector3.Distance(o.transform.position, him) > LeftBehind) { Destroy(o.gameObject); _officers.RemoveAt(i); } }
            int patrols = Level == 1 ? 1 : 2; if ((_next -= dt) <= 0f) { _next = 7f; if (_jeeps.Count(j => !_empty.Contains(j)) + Mathf.CeilToInt(_officers.Count / 2f) < patrols) Send(him); }
            for (int i = _jeeps.Count - 1; i >= 0; i--)
            {
                TrafficDriver j = _jeeps[i]; float far = Vector3.Distance(j.transform.position, him); if (_empty.Contains(j)) { if (far > LeftBehind) { _empty.Remove(j); _jeeps.RemoveAt(i); Destroy(j.gameObject); } continue; }
                j.Hunting = him; bool riding = player.Current == PlayerSession.Mode.Driving; if (far < GetDownAt && (!riding || player.Vehicle.SpeedKmh < 12f) && j.GetComponent<VehicleController>().SpeedKmh < 14f || far < 70f && j.StuckFor > 6f) GetDown(j); else if (far > 420f || far > 90f && j.StuckFor > 12f) { _jeeps.RemoveAt(i); Destroy(j.gameObject); }
            }
            Hold(player, him, dt);
        }

        void Look(Vector3 him)
        {
            InSight = false; Vector3 head = him + Vector3.up * 1.4f; foreach (Person o in _officers) if (o && !o.Down && Clear(o.transform.position + Vector3.up * 1.6f, head)) { InSight = true; return; } foreach (TrafficDriver j in _jeeps) if (j && !_empty.Contains(j) && Clear(j.transform.position + Vector3.up * 1.9f, head)) { InSight = true; return; }
        }
        static bool Clear(Vector3 eye, Vector3 head) { Vector3 to = head - eye; if (to.sqrMagnitude > Sees * Sees) return false; if (!Physics.Raycast(eye, to.normalized, out RaycastHit hit, to.magnitude - 0.6f, ~0, QueryTriggerInteraction.Ignore)) return true; return hit.collider is CharacterController || hit.collider.attachedRigidbody; }

        // He is theirs if he is knocked out with one of them near, or if he stands still, blade away, while one has hold of him.
        void Hold(PlayerSession player, Vector3 him, float dt)
        {
            bool near = false; foreach (Person o in _officers) if (o && !o.Down && (o.transform.position - him).sqrMagnitude < Holds * Holds) near = true; bool down = player.GetComponent<PlayerHealth>().IsDown && _officers.Any(o => o && (o.transform.position - him).sqrMagnitude < 12f * 12f);
            bool still = player.Current == PlayerSession.Mode.OnFoot && player.GetComponent<PlayerWalker>().Velocity.sqrMagnitude < 0.2f && !(Combat.Urumi.Instance && Combat.Urumi.Instance.Drawn) && !(Combat.Fists.Instance && Combat.Fists.Instance.Aiming); _held = near && still ? _held + dt : 0f; if (down || _held > HoldFor) StartCoroutine(Take(player));
        }

        IEnumerator Take(PlayerSession player)
        {
            _taking = true; int level = Level, fine = Mathf.Min(Core.SaveGame.Current.Money, Fines[level]); var life = player.GetComponent<HomeLife>();
            yield return life.Blackout(() =>
            {
                CallOff(); foreach (Person o in FindObjectsByType<Person>(FindObjectsSortMode.None)) if (o.Is == Person.Role.Police) Destroy(o.gameObject); Core.SaveGame.Current.Money -= fine; player.GetComponent<PlayerHealth>().Restore(); if (Combat.Urumi.Instance) Combat.Urumi.Instance.Draw(false); Vector3 door = Station(player.transform.position); player.StandAt(door, 0f); Arrests++;
            }, $"Released. Fine paid: {Core.SaveGame.Rupees(fine)}"); _taking = false;
        }

        /// <summary>Before the station: the side of the road in the nearest town.</summary>
        public static Vector3 Station(Vector3 from)
        {
            WorldPlace town = FindObjectsByType<WorldPlace>(FindObjectsSortMode.None).Where(p => p.Kind == "town" && (!WorldStreamer.Instance || WorldStreamer.Instance.Exists(p.transform.position))).OrderBy(p => (p.transform.position - from).sqrMagnitude).FirstOrDefault(); RoadGraph road = RoadGraph.Instance; if (!town || !road) return from; int at = Route.Nearest(road, town.transform.position); if (at < 0) return from;
            var next = new List<int>(); road.Next(at, next); Vector3 along = next.Count > 0 ? road.Point(next[0]) - road.Point(at) : Vector3.forward; along.y = 0f; Vector3 side = Vector3.Cross(Vector3.up, along.sqrMagnitude > 0.01f ? along.normalized : Vector3.forward); return road.Point(at) + side * (road.HalfWidth(at) - 0.6f) + Vector3.up * 0.15f;
        }

        void Say(string words) { PlayerSession p = PlayerSession.Instance; if (p && p.TryGetComponent(out HomeLife life)) life.Tell(words); }

        // A patrol starts on a road some way off, where he does not see it appear.
        void Send(Vector3 him)
        {
            RoadGraph road = RoadGraph.Instance; if (!road || !_jeep) return; var near = new List<int>(); var next = new List<int>(); road.Around(him, 230f, near); near.RemoveAll(i => (road.Point(i) - him).sqrMagnitude < 90f * 90f || road.HalfWidth(i) < 2f || WorldStreamer.Instance && !WorldStreamer.Instance.IsLoaded(road.Point(i)));
            for (int tries = 0; tries < 40 && near.Count > 0; tries++)
            {
                int at = near[Random.Range(0, near.Count)]; Vector3 p = road.Point(at); if (Traffic.Seen(p) || Physics.CheckSphere(p + Vector3.up * 2.2f, 1.8f, ~0, QueryTriggerInteraction.Ignore)) continue; var way = new List<int>(); if (!Route.Find(road, p, him, way) || way.Count < 3) continue;
                var jeep = Instantiate(_jeep, new Vector3(0f, -500f, 0f), Quaternion.identity, transform).GetComponent<TrafficDriver>(); jeep.Hunting = him; jeep.SetOff(way[0], way[1], Random.Range(1, 9999)); _jeeps.Add(jeep); return;
            }
            if (near.Count == 0) OnFoot(him);
        }

        void GetDown(TrafficDriver jeep)
        {
            jeep.Park(); _empty.Add(jeep); for (int i = 0; i < (Level == 3 ? 3 : 2); i++) { Vector3 at = jeep.transform.TransformPoint(new Vector3(i % 2 == 0 ? 1.7f : -1.7f, 0.2f, i == 2 ? -2.2f : 0.2f)); Add(at, jeep.transform.rotation, i); }
        }

        // No road near him: they come on foot, out of the trees.
        void OnFoot(Vector3 him) { for (int i = 0; i < 2; i++) { Vector2 d = Random.insideUnitCircle.normalized * 65f; var p = new Vector3(him.x + d.x, him.y + 60f, him.z + d.y); if (!Physics.Raycast(p, Vector3.down, out RaycastHit hit, 160f, ~0, QueryTriggerInteraction.Ignore) || Traffic.Seen(hit.point)) continue; Add(hit.point, Quaternion.LookRotation(new Vector3(-d.x, 0f, -d.y)), i); } }

        void Add(Vector3 at, Quaternion turn, int i)
        {
            if (_constables.Length == 0) return; var o = Instantiate(_constables[i % _constables.Length], at, Quaternion.Euler(0f, turn.eulerAngles.y, 0f)).GetComponent<Person>(); o.name = "Constable"; o.Configure(Person.Role.Police, Random.Range(0, 40), false, Vector3.zero, 1.47f); o.Chase(true); _officers.Add(o);
        }
    }
}
