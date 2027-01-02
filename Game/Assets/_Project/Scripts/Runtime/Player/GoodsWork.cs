using Idukki.Core;
using Idukki.Rules.Saves;
using Idukki.Rules.Work;
using Idukki.World;
using OpenWorld.Core;
using OpenWorld.People;
using OpenWorld.Vehicles;
using OpenWorld.World;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>
    /// The other living of the hills: carrying cardamom, pepper, coffee, rice or vegetables from a trader to another place. The course
    /// of a delivery is a rule (<see cref="Delivery"/>): this finds the trader he stands before and the place the load goes to, puts
    /// the sacks on the vehicle, marks the map, fills the purse and says what happened (<see cref="Load"/>). <see cref="FareWork"/> asks here first when
    /// the work key is pressed.
    /// </summary>
    [RequireComponent(typeof(PlayerSession))]
    public sealed class GoodsWork : MonoBehaviour, IDeliveryWorld
    {
        public enum Stage
        {
            None,
            Loading,
            Carrying,
        }

        const float NearShop = 15f;
        const float Nearest = 1500f;
        const float Furthest = 14000f;
        const float FurthestByRoad = Furthest * 1.4f;
        const float LooksForATraderEvery = 0.4f;
        const float LooksAgainAfterALoad = 3f;

        [SerializeField]
        GameObject _sacks;

        readonly SomewhereToGo _to = new SomewhereToGo();
        Delivery _delivery;
        PlayerSession _player;
        FareWork _fares;
        VehicleController _vehicle;
        VehicleDamage _damage;
        GameObject _onBoard;
        Load _load;
        Load _carried;
        float _look;

        public Stage Now => (Stage)(int)Course.Stage;

        public Vector3 Destination => _to.At;

        public string DestinationName => _to.Name;

        public int Pay => Course.Pay;

        /// <summary>How much of the load is still good, 1 to 0.3.</summary>
        public float Whole => Course.Whole;

        /// <summary>What the work key would do here; empty where there is nothing to carry.</summary>
        public string Offer => Now == Stage.None && _load != null ? "Carry a load of " + _load.Name : "";

        Delivery Course => _delivery ??= new Delivery(this);

        /// <summary>What a load earns over a distance by road, in whole rupees.</summary>
        public static int PayFor(float metres, bool auto) => Fares.ForALoad(metres, auto);

        public void Configure(GameObject sacks) => _sacks = sacks;

        /// <summary>The work key was pressed. Returns whether it was meant for here.</summary>
        public bool Pressed()
        {
            _carried = _load ?? _carried;
            if (!Course.WorkKey(_load != null))
            {
                return false;
            }

            if (Course.Stage != DeliveryStage.Loading)
            {
                return true;
            }

            _vehicle = _player.Vehicle;
            _damage = _vehicle.GetComponent<VehicleDamage>();
            if (_damage)
            {
                _damage.Knocked += Struck;
            }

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
            if (GameState.MenuOpen)
            {
                return;
            }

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
            if (_look > 0f)
            {
                return;
            }

            _look = LooksForATraderEvery;
            _load = Trader();
        }

        DeliverySight Sight()
        {
            var sight = new DeliverySight();
            sight.WayIsShown = MarkedSpot.Goal != null;
            sight.VehicleLost = true;
            if (!_vehicle)
            {
                return sight;
            }

            float away = Vector3.Distance(_player.transform.position, _vehicle.transform.position);
            sight.VehicleLost = Delivery.IsLost(_player.Vehicle == _vehicle, away, _damage && _damage.Health <= 0f);
            sight.ToDestination = SomewhereToGo.Flat(Destination - _vehicle.transform.position);
            sight.SpeedKmh = _vehicle.SpeedKmh;
            return sight;
        }

        void Struck(float strength) => Course.Struck(strength);

        // The trader he stands before, at the wheel of something with room for sacks.
        Load Trader()
        {
            VehicleController v = _player.Vehicle;
            if (!v || !Delivery.MayLoad(v.SpeedKmh, _fares.Now != FareWork.Stage.Off, v.GetComponentInChildren<SeatedPassenger>()))
            {
                return null;
            }

            Shop trader = Shop.All.Find(s =>
                Load.Of(s.Trade) != null && SomewhereToGo.Flat(s.transform.position - v.transform.position) < NearShop
            );
            return trader ? Load.Of(trader.Trade) : null;
        }

        // ---- What the rule asks of the world.

        bool IDeliveryWorld.FindDestination(out float metresByRoad, out bool byAuto)
        {
            VehicleController v = _player.Vehicle;
            byAuto = v.GetComponent<VehicleCabin>().PassengerSeat.z < -0.5f;
            bool found = _to.Find(v.transform.position, Nearest, Furthest, FurthestByRoad, 6, p =>
                p.Kind is "town" or "village" or "hamlet"
            );
            metresByRoad = found ? _to.MetresByRoad : 0f;
            return found;
        }

        void IDeliveryWorld.ASackGoesOn() => EffectSounds.Play("Body_Fall", _vehicle.transform.position, 0.4f, 4f);

        void IDeliveryWorld.PutOn()
        {
            if (!_sacks)
            {
                return;
            }

            VehicleCabin cabin = _vehicle.GetComponent<VehicleCabin>();
            bool small = cabin.PassengerSeat.z < -0.5f;
            _onBoard = Instantiate(_sacks, _vehicle.transform);
            _onBoard.transform.localPosition = new Vector3(0f, cabin.Floor + 0.02f, small ? -0.35f : -1.15f);
            _onBoard.transform.localScale = Vector3.one * (small ? 0.72f : 1f);
        }

        void IDeliveryWorld.TakeOff()
        {
            if (_damage)
            {
                _damage.Knocked -= Struck;
            }

            _damage = null;
            if (_onBoard)
            {
                Destroy(_onBoard);
            }

            _onBoard = null;
            if (Course.Stage != DeliveryStage.None)
            {
                SomewhereToGo.Unmark();
            }

            _look = LooksAgainAfterALoad;
            _load = null;
        }

        void IDeliveryWorld.Pay(int rupees)
        {
            SaveGame.Current.Money += rupees;
            SaveGame.Write();
        }

        void IDeliveryWorld.ShowTheWay() => SomewhereToGo.Mark(Destination);

        void IDeliveryWorld.Tell(DeliveryNews news, int rupees)
        {
            string money = Rupees.Written(rupees);
            if (news == DeliveryNews.WhereTo)
            {
                _fares.Tell(_carried.WhereTo(DestinationName), RideWords.To(DestinationName, money));
            }
            else if (news is DeliveryNews.DeliveredWhole or DeliveryNews.DeliveredSpoilt)
            {
                Thanks(news == DeliveryNews.DeliveredWhole, money);
            }
            else
            {
                _fares.Say(_carried.Notice(news));
            }
        }

        void Thanks(bool allOfIt, string money)
        {
            EffectSounds.Play("Body_Fall", _vehicle.transform.position, 0.5f, 4f);
            _fares.Tell(Load.Thanks(allOfIt), RideWords.Earned(money));
        }
    }
}
