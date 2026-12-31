using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Idukki.Combat;
using Idukki.Core;
using Idukki.People;
using Idukki.Player;
using Idukki.Rules.People;
using Idukki.Vehicles;
using UnityEngine;

namespace Idukki.World
{
    /// <summary>
    /// The police, as they are seen: the patrol that comes by jeep along the roads, the constables who get down with their sticks and go for him, the
    /// station. When they are told, how long they look, when he is theirs and what it costs him is the rule's (Rules/People/Pursuit).
    /// </summary>
    public sealed class Law : MonoBehaviour
    {
        const float RoadWideEnough = 2f;

        [SerializeField] GameObject _jeep;
        [SerializeField] GameObject[] _constables = new GameObject[0];

        readonly Pursuit _pursuit = new Pursuit();
        readonly List<Person> _officers = new List<Person>();
        readonly List<TrafficDriver> _jeeps = new List<TrafficDriver>();
        readonly HashSet<TrafficDriver> _empty = new HashSet<TrafficDriver>();
        float _look;
        bool _taking;

        public static Law Instance { get; private set; }

        /// <summary>0: nobody is looking for him; 1 to 3 otherwise.</summary>
        public int Level => _pursuit.Level;

        /// <summary>How near they are to giving up, 0 to 1.</summary>
        public float Forgotten => _pursuit.Forgotten;

        public bool InSight { get; private set; }

        public IReadOnlyList<Person> Officers => _officers;

        /// <summary>How often he has been taken in. For tests.</summary>
        public int Arrests { get; private set; }

        public void Configure(GameObject jeep, GameObject[] constables)
        {
            _jeep = jeep;
            _constables = constables;
        }

        /// <summary>The player has driven into somebody.</summary>
        public void RunOver(Person who) => Report(Pursuit.ForAWound(who.Dead), who);

        /// <summary>They look for him now. Used by reports, and by tests.</summary>
        public void Want(int level) => _pursuit.Want(level);

        /// <summary>They stop looking: who is there walks off, the jeeps drive on.</summary>
        public void CallOff()
        {
            _pursuit.CallOff();
            InSight = false;
            foreach (Person o in _officers.Where(o => o && !o.Dead))
            {
                o.Chase(false);
                o.GetDown(o.transform.position, o.transform.position + o.transform.forward * 60f);
            }

            foreach (TrafficDriver j in _jeeps.Where(j => j))
            {
                if (_empty.Contains(j)) Destroy(j.gameObject, 45f);
                else j.Hunting = null;
            }

            _officers.Clear();
            _jeeps.Clear();
            _empty.Clear();
        }

        /// <summary>Before the station: the side of the road in the nearest town.</summary>
        public static Vector3 Station(Vector3 from)
        {
            WorldPlace town = FindObjectsByType<WorldPlace>()
                .Where(p => p.Kind == "town" && (!WorldStreamer.Instance || WorldStreamer.Instance.Exists(p.transform.position)))
                .OrderBy(p => (p.transform.position - from).sqrMagnitude).FirstOrDefault();
            RoadGraph road = RoadGraph.Instance;
            int at = town && road ? Route.Nearest(road, town.transform.position) : -1;
            if (at < 0) return from;
            var next = new List<int>();
            road.Next(at, next);
            Vector3 along = next.Count > 0 ? road.Point(next[0]) - road.Point(at) : Vector3.forward;
            along.y = 0f;
            Vector3 side = Vector3.Cross(Vector3.up, along.sqrMagnitude > 0.01f ? along.normalized : Vector3.forward);
            return road.Point(at) + side * (road.HalfWidth(at) - 0.6f) + Vector3.up * 0.15f;
        }

        static bool Clear(Vector3 eye, Vector3 head)
        {
            Vector3 to = head - eye;
            if (to.magnitude > Pursuit.Sees) return false;
            bool something = Physics.Raycast(eye, to.normalized, out RaycastHit hit, to.magnitude - 0.6f, ~0, QueryTriggerInteraction.Ignore);
            return !something || hit.collider is CharacterController || hit.collider.attachedRigidbody;
        }

        static bool StandsStill(PlayerSession player)
        {
            bool armed = Urumi.Instance && Urumi.Instance.Drawn || Fists.Instance && Fists.Instance.Aiming;
            return !armed && player.Current == PlayerSession.Mode.OnFoot && player.GetComponent<PlayerWalker>().Velocity.sqrMagnitude < 0.2f;
        }

        static void Say(string words)
        {
            PlayerSession p = PlayerSession.Instance;
            if (p && p.TryGetComponent(out HomeLife life)) life.Tell(words);
        }

        void Awake() => Instance = this;

        void OnEnable()
        {
            Fists.Hit += OnHit;
            Urumi.Cut += OnCut;
        }

        void OnDisable()
        {
            Fists.Hit -= OnHit;
            Urumi.Cut -= OnCut;
            if (Instance == this) Instance = null;
        }

        void OnHit(Person who, bool fell) => Report(Pursuit.ForABlow(who.Is == Person.Role.Police), who);

        void OnCut(Person who, bool died) => Report(Pursuit.ForAWound(died), who);

        void Report(int level, Person victim)
        {
            Vector3 there = victim.transform.position;
            bool near = Person.All.Any(p => p != victim && !p.Dead && !p.Down && Vector3.Distance(p.transform.position, there) < Pursuit.Hears);
            _pursuit.Report(level, Pursuit.GetsAbout(victim.Dead, victim.Is == Person.Role.Police, near));
        }

        void Update()
        {
            PlayerSession player = PlayerSession.Instance;
            float dt = Time.deltaTime;
            if (!player || _taking || dt <= 0f || !_pursuit.Hear(dt)) return;
            Vector3 him = player.transform.position;
            Look(him, dt);
            if (_pursuit.GivesUp(InSight, dt))
            {
                CallOff();
                Say("The police have given up");
                return;
            }

            LeaveBehind(him);
            if (_pursuit.SendsAnother(_jeeps.Count(j => !_empty.Contains(j)), _officers.Count, dt)) Send(him);
            for (int i = _jeeps.Count - 1; i >= 0; i--) Drive(_jeeps[i], player, him);
            Hold(player, him, dt);
        }

        void Look(Vector3 him, float dt)
        {
            _look -= dt;
            if (_look > 0f) return;
            _look = Pursuit.LooksEvery;
            Vector3 head = him + Vector3.up * 1.4f;
            InSight = _officers.Any(o => o && !o.Down && Clear(o.transform.position + Vector3.up * 1.6f, head))
                || _jeeps.Any(j => j && !_empty.Contains(j) && Clear(j.transform.position + Vector3.up * 1.9f, head));
        }

        void LeaveBehind(Vector3 him)
        {
            _jeeps.RemoveAll(j => !j);
            _officers.RemoveAll(o => !o || o.Dead);
            foreach (Person o in _officers.Where(o => Pursuit.IsLeftBehind(Vector3.Distance(o.transform.position, him)))) Destroy(o.gameObject);
            _officers.RemoveAll(o => Pursuit.IsLeftBehind(Vector3.Distance(o.transform.position, him)));
        }

        void Drive(TrafficDriver jeep, PlayerSession player, Vector3 him)
        {
            float far = Vector3.Distance(jeep.transform.position, him);
            if (_empty.Contains(jeep))
            {
                if (Pursuit.IsLeftBehind(far)) Remove(jeep);
                return;
            }

            jeep.Hunting = him;
            bool drives = player.Current == PlayerSession.Mode.Driving;
            float theirs = jeep.GetComponent<VehicleController>().SpeedKmh;
            if (Pursuit.GetDown(far, drives, drives ? player.Vehicle.SpeedKmh : 0f, theirs, jeep.StuckFor)) GetDown(jeep);
            else if (Pursuit.PatrolLost(far, jeep.StuckFor)) Remove(jeep);
        }

        void Remove(TrafficDriver jeep)
        {
            _empty.Remove(jeep);
            _jeeps.Remove(jeep);
            Destroy(jeep.gameObject);
        }

        void Hold(PlayerSession player, Vector3 him, float dt)
        {
            bool held = _officers.Any(o => o && !o.Down && Vector3.Distance(o.transform.position, him) < Pursuit.Holds);
            bool down = player.GetComponent<PlayerHealth>().IsDown
                && _officers.Any(o => o && Vector3.Distance(o.transform.position, him) < Pursuit.PicksHimUp);
            if (_pursuit.IsTaken(held, StandsStill(player), down, dt)) StartCoroutine(Take(player));
        }

        IEnumerator Take(PlayerSession player)
        {
            _taking = true;
            int fine = _pursuit.Fine(SaveGame.Current.Money);
            yield return player.GetComponent<HomeLife>().Blackout(() => LetGo(player, fine), $"Released. Fine paid: {SaveGame.Rupees(fine)}");
            _taking = false;
        }

        void LetGo(PlayerSession player, int fine)
        {
            CallOff();
            foreach (Person o in FindObjectsByType<Person>().Where(o => o.Is == Person.Role.Police)) Destroy(o.gameObject);
            SaveGame.Current.Money -= fine;
            player.GetComponent<PlayerHealth>().Restore();
            if (Urumi.Instance) Urumi.Instance.Draw(false);
            player.StandAt(Station(player.transform.position), 0f);
            Arrests++;
        }

        // A patrol starts on a road some way off, where he does not see it appear.
        void Send(Vector3 him)
        {
            RoadGraph road = RoadGraph.Instance;
            if (!road || !_jeep) return;
            var near = new List<int>();
            road.Around(him, Pursuit.SetsOutWithin, near);
            near.RemoveAll(i => !StartsAt(road, i, him));
            for (int tries = 0; tries < 40 && near.Count > 0; tries++)
            {
                Vector3 p = road.Point(near[Random.Range(0, near.Count)]);
                if (Traffic.Seen(p) || Physics.CheckSphere(p + Vector3.up * 2.2f, 1.8f, ~0, QueryTriggerInteraction.Ignore)) continue;
                var way = new List<int>();
                if (!Route.Find(road, p, him, way) || way.Count < 3) continue;
                var jeep = Instantiate(_jeep, new Vector3(0f, -500f, 0f), Quaternion.identity, transform).GetComponent<TrafficDriver>();
                jeep.Hunting = him;
                jeep.SetOff(way[0], way[1], Random.Range(1, 9999));
                _jeeps.Add(jeep);
                return;
            }

            if (near.Count == 0) OnFoot(him);
        }

        static bool StartsAt(RoadGraph road, int at, Vector3 him)
        {
            Vector3 p = road.Point(at);
            if (Vector3.Distance(p, him) < Pursuit.SetsOutBeyond || road.HalfWidth(at) < RoadWideEnough) return false;
            return !WorldStreamer.Instance || WorldStreamer.Instance.IsLoaded(p);
        }

        void GetDown(TrafficDriver jeep)
        {
            jeep.Park();
            _empty.Add(jeep);
            for (int i = 0; i < _pursuit.InAJeep; i++)
            {
                var beside = new Vector3(i % 2 == 0 ? 1.7f : -1.7f, 0.2f, i == 2 ? -2.2f : 0.2f);
                Add(jeep.transform.TransformPoint(beside), jeep.transform.rotation, i);
            }
        }

        // No road near him: they come on foot, out of the trees.
        void OnFoot(Vector3 him)
        {
            for (int i = 0; i < 2; i++)
            {
                Vector2 d = Random.insideUnitCircle.normalized * 65f;
                var above = new Vector3(him.x + d.x, him.y + 60f, him.z + d.y);
                bool ground = Physics.Raycast(above, Vector3.down, out RaycastHit hit, 160f, ~0, QueryTriggerInteraction.Ignore);
                if (ground && !Traffic.Seen(hit.point)) Add(hit.point, Quaternion.LookRotation(new Vector3(-d.x, 0f, -d.y)), i);
            }
        }

        void Add(Vector3 at, Quaternion turn, int i)
        {
            if (_constables.Length == 0) return;
            GameObject one = _constables[i % _constables.Length];
            var o = Instantiate(one, at, Quaternion.Euler(0f, turn.eulerAngles.y, 0f)).GetComponent<Person>();
            o.name = "Constable";
            o.Configure(Person.Role.Police, Random.Range(0, 40), false, Vector3.zero, 1.47f);
            o.Chase(true);
            _officers.Add(o);
        }
    }
}
