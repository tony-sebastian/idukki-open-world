using System.Collections.Generic;
using System.Linq;
using Idukki.Audio;
using Idukki.Core;
using Idukki.People;
using Idukki.Rules.Work;
using Idukki.UI;
using Idukki.Vehicles;
using Idukki.World;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>
    /// The other living of the hills: carrying cardamom, pepper, coffee, rice or vegetables from a trader to another place. The course
    /// of a delivery is a rule (<see cref="Delivery"/>): this finds the trader he stands before and the place the load goes to, puts
    /// the sacks on the vehicle, marks the map, fills the purse and says what happened. <see cref="FareWork"/> asks here first when
    /// the work key is pressed.
    /// </summary>
    [RequireComponent(typeof(PlayerSession))]
    public sealed class GoodsWork : MonoBehaviour, IDeliveryWorld
    {
        public enum Stage { None, Loading, Carrying }

        const float NearShop = 15f;
        const float Nearest = 1500f;
        const float Furthest = 14000f;
        const float LeftFarBehind = 60f;
        const float LooksForATraderEvery = 0.4f;
        const float LooksAgainAfterALoad = 3f;

        // What a trader's board says, what he gives him to carry, and in Malayalam as it is said.
        static readonly (string trade, string load, string said)[] Loads =
        {
            ("Cardamom traders", "cardamom", "elakka"),
            ("Pepper and coffee", "pepper", "kurumulaku"),
            ("Rice and flour mill", "rice", "ari"),
            ("Seeds and manure", "manure", "valam"),
            ("Vegetables and fruits", "vegetables", "pachakkari"),
        };

        [SerializeField] GameObject _sacks;

        readonly System.Random _dice = new System.Random();
        Delivery _delivery;
        PlayerSession _player;
        FareWork _fares;
        VehicleController _vehicle;
        VehicleDamage _damage;
        GameObject _onBoard;
        int _load = -1;
        int _carried;
        float _look;

        public Stage Now => (Stage)(int)Course.Stage;

        public Vector3 Destination { get; private set; }

        public string DestinationName { get; private set; } = "";

        public int Pay => Course.Pay;

        /// <summary>How much of the load is still good, 1 to 0.3.</summary>
        public float Whole => Course.Whole;

        /// <summary>What the work key would do here; empty where there is nothing to carry.</summary>
        public string Offer => Now == Stage.None && _load >= 0 ? "Carry a load of " + Loads[_load].load : "";

        Delivery Course => _delivery ??= new Delivery(this);

        /// <summary>What a load earns over a distance by road, in whole rupees.</summary>
        public static int PayFor(float metres, bool auto) => Fares.ForALoad(metres, auto);

        public void Configure(GameObject sacks) => _sacks = sacks;

        /// <summary>The work key was pressed. Returns whether it was meant for here.</summary>
        public bool Pressed()
        {
            bool beforeATrader = _load >= 0;
            if (beforeATrader) _carried = _load;
            if (!Course.WorkKey(beforeATrader)) return false;
            if (Course.Stage != DeliveryStage.Loading) return true;
            _vehicle = _player.Vehicle;
            _damage = _vehicle.GetComponent<VehicleDamage>();
            if (_damage) _damage.Knocked += Struck;
            return true;
        }

        void Awake()
        {
            _player = GetComponent<PlayerSession>();
            _fares = GetComponent<FareWork>();
        }

        void OnDisable() => Course.GiveUp();

        void Update()
        {
            if (GameState.MenuOpen) return;
            if (Course.Stage == DeliveryStage.None)
            {
                LookForATrader();
                return;
            }

            Course.Step(Sight(), Time.deltaTime);
        }

        void LookForATrader()
        {
            _look -= Time.deltaTime;
            if (_look > 0f) return;
            _look = LooksForATraderEvery;
            _load = Trader();
        }

        DeliverySight Sight()
        {
            var sight = new DeliverySight();
            sight.WayIsShown = WorldMap.Goal != null;
            bool leftBehind = _vehicle && _player.Vehicle != _vehicle && Vector3.Distance(_player.transform.position, _vehicle.transform.position) > LeftFarBehind;
            bool burning = _damage && _damage.Health <= 0f;
            sight.VehicleLost = !_vehicle || leftBehind || burning;
            if (!_vehicle) return sight;

            Vector3 way = Destination - _vehicle.transform.position;
            way.y = 0f;
            sight.ToDestination = way.magnitude;
            sight.SpeedKmh = _vehicle.SpeedKmh;
            return sight;
        }

        void Struck(float strength) => Course.Struck(strength);

        // The trader he stands before, at the wheel of something with room for sacks.
        int Trader()
        {
            VehicleController v = _player.Vehicle;
            if (!v || v.SpeedKmh > Delivery.StandingKmh || _fares.Now != FareWork.Stage.Off || v.GetComponentInChildren<SeatedPassenger>()) return -1;
            Vector3 me = v.transform.position;
            for (int i = 0; i < Loads.Length; i++)
            {
                foreach (Shop shop in Shop.All)
                {
                    if (shop.Trade != Loads[i].trade) continue;
                    Vector3 away = shop.transform.position - me;
                    away.y = 0f;
                    if (away.sqrMagnitude < NearShop * NearShop) return i;
                }
            }

            return -1;
        }

        static void Mark(Vector3 at)
        {
            if (!WorldMap.Instance) return;
            WorldMap.Instance.Clear();
            WorldMap.Instance.Mark(at);
        }

        // ---- What the rule asks of the world.

        bool IDeliveryWorld.FindDestination(out float metresByRoad, out bool byAuto)
        {
            metresByRoad = 0f;
            byAuto = false;
            RoadGraph road = RoadGraph.Instance;
            if (!road) return false;
            Vector3 me = _player.Vehicle.transform.position;
            var way = new List<Vector3>();
            byAuto = _player.Vehicle.GetComponent<VehicleCabin>().PassengerSeat.z < -0.5f;
            bool InReach(WorldPlace p) => p.Kind is "town" or "village" or "hamlet" && Vector3.Distance(p.transform.position, me) is > Nearest * 0.6f and < Furthest;
            foreach (WorldPlace place in FindObjectsByType<WorldPlace>().Where(InReach).OrderBy(_ => _dice.Next()).Take(6))
            {
                if (!Route.Find(road, me, place.transform.position, way)) continue;
                float metres = Route.Length(way);
                if (metres is < Nearest or > Furthest * 1.4f) continue;
                Destination = way[^1];
                DestinationName = place.DisplayName;
                metresByRoad = metres;
                return true;
            }

            return false;
        }

        void IDeliveryWorld.ASackGoesOn() => EffectSounds.Play("Body_Fall", _vehicle.transform.position, 0.4f, 4f);

        void IDeliveryWorld.PutOn()
        {
            if (!_sacks) return;
            VehicleCabin cabin = _vehicle.GetComponent<VehicleCabin>();
            bool small = cabin.PassengerSeat.z < -0.5f;
            _onBoard = Instantiate(_sacks, _vehicle.transform);
            _onBoard.transform.localPosition = new Vector3(0f, cabin.Floor + 0.02f, small ? -0.35f : -1.15f);
            _onBoard.transform.localScale = Vector3.one * (small ? 0.72f : 1f);
        }

        void IDeliveryWorld.TakeOff()
        {
            if (_damage) _damage.Knocked -= Struck;
            _damage = null;
            if (_onBoard) Destroy(_onBoard);
            _onBoard = null;
            if (Course.Stage != DeliveryStage.None) WorldMap.Instance?.Clear();
            _look = LooksAgainAfterALoad;
            _load = -1;
        }

        void IDeliveryWorld.Pay(int rupees)
        {
            SaveGame.Current.Money += rupees;
            SaveGame.Write();
        }

        void IDeliveryWorld.ShowTheWay() => Mark(Destination);

        void IDeliveryWorld.Tell(DeliveryNews news, int rupees)
        {
            if (news == DeliveryNews.Loading) _fares.Say($"Loading {Loads[_carried].load}");
            else if (news == DeliveryNews.GivenBack) _fares.Say("The load is given back");
            else if (news == DeliveryNews.DroveOffWithoutIt) _fares.Say("He drove off without the load");
            else if (news == DeliveryNews.Lost) _fares.Say("The load is lost");
            else if (news == DeliveryNews.WhereTo) SayWhereTo(rupees);
            else SayThanks(news == DeliveryNews.DeliveredWhole, rupees);
        }

        void SayWhereTo(int pay)
        {
            string said = $"Ee {Loads[_carried].said} {DestinationName} vare ethikkanam. Sookshichu.";
            string means = $"Take this {Loads[_carried].load} to {DestinationName}. Mind how you go.";
            GetComponent<Talk>().Say(said, means);
            _fares.Say($"To {DestinationName}: {SaveGame.Rupees(pay)}");
        }

        void SayThanks(bool allOfIt, int paid)
        {
            EffectSounds.Play("Body_Fall", _vehicle.transform.position, 0.5f, 4f);
            string said = allOfIt ? "Ellam bhadram. Nandi." : "Kurachu poyallo. Saramilla.";
            string means = allOfIt ? "All of it safe. Thank you." : "Some of it is spoilt. Never mind.";
            GetComponent<Talk>().Say(said, means);
            _fares.Say($"{SaveGame.Rupees(paid)} earned");
        }
    }
}
