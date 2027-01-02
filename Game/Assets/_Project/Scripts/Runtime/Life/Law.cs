using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Idukki.Combat;
using Idukki.Core;
using Idukki.Player;
using Idukki.Rules.Saves;
using OpenWorld.People;
using OpenWorld.Player;
using OpenWorld.Rules.People;
using OpenWorld.Vehicles;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Idukki.Life
{
    /// <summary>
    /// The police: they hear of what he has done, look for him, take him in and let him go. When they are told, how long they look, when he is theirs and what
    /// it costs him is the rule's (Rules/People/Pursuit); the jeeps, the constables and the station are parts of their own (LawParts).
    /// </summary>
    public sealed partial class Law : MonoBehaviour
    {
        const float Head = 1.4f;

        [SerializeField]
        GameObject _jeep;

        [SerializeField]
        GameObject[] _constables = System.Array.Empty<GameObject>();

        readonly Pursuit _pursuit = new Pursuit();
        Constables _men;
        Patrols _patrols;
        float _look;
        bool _taking;

        [AutoStaticsCleanup]
        public static Law Instance { get; private set; }

        /// <summary>0: nobody is looking for him; 1 to 3 otherwise.</summary>
        public int Level => _pursuit.Level;

        /// <summary>How near they are to giving up, 0 to 1.</summary>
        public float Forgotten => _pursuit.Forgotten;

        public bool InSight { get; private set; }

        public IReadOnlyList<Person> Officers => _men.All;

        /// <summary>How often he has been taken in. For tests.</summary>
        public int Arrests { get; private set; }

        public static Vector3 Station(Vector3 from) => PoliceStation.Before(from);

        public void Configure(GameObject jeep, GameObject[] constables)
        {
            _jeep = jeep;
            _constables = constables;
        }

        /// <summary>The player has driven into somebody.</summary>
        void RunOver(ISomebody somebody)
        {
            var who = (Person)somebody;
            Report(Pursuit.ForAWound(who.Dead), who);
        }

        /// <summary>They look for him now. Used by reports, and by tests.</summary>
        public void Want(int level) => _pursuit.Want(level);

        /// <summary>They stop looking: who is there walks off, the jeeps drive on.</summary>
        public void CallOff()
        {
            _pursuit.CallOff();
            InSight = false;
            _men.GoHome();
            _patrols.DriveOn();
        }

        static bool StandsStill(PlayerSession player)
        {
            bool armed = Urumi.Instance.Drawn || Fists.Instance.Aiming;
            return !armed
                && player.Current == PlayerSession.Mode.OnFoot
                && player.GetComponent<PlayerWalker>().Velocity.sqrMagnitude < 0.2f;
        }

        void Awake()
        {
            Instance = this;
            _men = new Constables(_constables);
            _patrols = new Patrols(_jeep, transform, _men);
        }

        void LateUpdate() => Beacon.Hunt = Level > 0;

        void OnEnable()
        {
            SomebodyRunInto.ByHim += RunOver;
            Fists.Hit += OnHit;
            Urumi.Cut += OnCut;
        }

        void OnDisable()
        {
            SomebodyRunInto.ByHim -= RunOver;
            Beacon.Hunt = false;
            Fists.Hit -= OnHit;
            Urumi.Cut -= OnCut;
            if (Instance == this)
            {
                Instance = null;
            }
        }

        void OnHit(Person who, bool fell) => Report(Pursuit.ForABlow(who.Is == Person.Role.Police), who);

        void OnCut(Person who, bool died) => Report(Pursuit.ForAWound(died), who);

        void Report(int level, Person victim)
        {
            Vector3 there = victim.transform.position;
            bool near = Person.All.Any(p =>
                p != victim && !p.Dead && !p.Down && Vector3.Distance(p.transform.position, there) < Pursuit.Hears
            );
            _pursuit.Report(level, Pursuit.GetsAbout(victim.Dead, victim.Is == Person.Role.Police, near));
        }

        void Update()
        {
            PlayerSession player = PlayerSession.Instance;
            float dt = Time.deltaTime;
            if (!player || _taking || dt <= 0f || !_pursuit.Hear(dt))
            {
                return;
            }

            Vector3 him = player.transform.position;
            _men.Count(him);
            Look(him, dt);
            if (_pursuit.GivesUp(InSight, dt))
            {
                CallOff();
                player.GetComponent<HomeLife>().Tell("The police have given up");
                return;
            }

            if (_pursuit.SendsAnother(_patrols.Coming, _men.All.Count, dt) && !_patrols.Send(him))
            {
                _men.ComeOnFoot(him);
            }

            _patrols.Step(player, _pursuit.InAJeep);
            bool held = _men.StandWithin(him, Pursuit.Holds);
            bool down = player.GetComponent<PlayerHealth>().IsDown && _men.AnyWithin(him, Pursuit.PicksHimUp);
            if (_pursuit.IsTaken(held, StandsStill(player), down, dt))
            {
                StartCoroutine(Take(player));
            }
        }

        void Look(Vector3 him, float dt)
        {
            _look -= dt;
            if (_look > 0f)
            {
                return;
            }

            _look = Pursuit.LooksEvery;
            Vector3 head = him + Vector3.up * Head;
            InSight = _men.See(head) || _patrols.See(head);
        }

        IEnumerator Take(PlayerSession player)
        {
            _taking = true;
            int fine = _pursuit.Fine(SaveGame.Current.Money);
            yield return player
                .GetComponent<HomeLife>()
                .Blackout(() => LetGo(player, fine), $"Released. Fine paid: {Rupees.Written(fine)}");
            _taking = false;
        }

        void LetGo(PlayerSession player, int fine)
        {
            CallOff();
            foreach (Person o in FindObjectsByType<Person>().Where(o => o.Is == Person.Role.Police))
            {
                Destroy(o.gameObject);
            }

            SaveGame.Current.Money -= fine;
            SaveGame.Write();
            player.GetComponent<PlayerHealth>().Restore();
            Urumi.Instance.Draw(false);
            player.StandAt(PoliceStation.Before(player.transform.position), 0f);
            Arrests++;
        }
    }
}
