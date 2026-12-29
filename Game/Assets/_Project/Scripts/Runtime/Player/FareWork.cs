using System.Collections.Generic;
using System.Linq;
using Idukki.Controls;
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
    /// A living: carrying passengers by auto or by jeep, as people here do. The course of a ride is a rule (<see cref="Ride"/>): this
    /// looks at the vehicle and the passenger for it, and does in the world what it decides: finds somebody by the road, walks him to
    /// the door, seats him, sets him down, marks the map, fills the purse and says what happened.
    /// </summary>
    [RequireComponent(typeof(PlayerSession))]
    public sealed class FareWork : MonoBehaviour, IRideWorld
    {
        public enum Stage { Off, Looking, ToPassenger, Boarding, Carrying }

        const float NearestCall = 40f;
        const float FurthestCall = 900f;
        const float ShortestRide = 700f;
        const float LongestRide = 7000f;
        const float NoticeFor = 5f;
        const float TellFor = 8f;

        static readonly (string said, string means)[] Going =
        {
            ("{0} vare pokanam.", "I need to go to {0}."),
            ("{0} pokumo, chetta?", "Will you go to {0}, brother?"),
            ("{0}, pathukke poyal mathi.", "{0}. No hurry, go gently."),
        };

        readonly System.Random _dice = new System.Random();
        Ride _ride;
        GoodsWork _goods;
        PlayerSession _player;
        GameControls _controls;
        VehicleController _vehicle;
        VehicleController _toldIn;
        VehicleDamage _damage;
        float _until;
        float _tellUntil;

        public Stage Now => (Stage)(int)Course.Stage;

        /// <summary>The passenger waited for or carried, or null.</summary>
        public Person Passenger { get; private set; }

        /// <summary>Where he wants to go.</summary>
        public Vector3 Destination { get; private set; }

        public string DestinationName { get; private set; } = "";

        /// <summary>What he will pay for a ride without a bump, in rupees.</summary>
        public int Fare => Course.Fare;

        public int Bumps => Course.Bumps;

        /// <summary>What can be done, for the HUD: said for a moment after getting in, then out of the way of the dials.</summary>
        public string Offer
        {
            get
            {
                bool nothingToOffer = !_player || !_player.Vehicle || Now != Stage.Off || (_goods && _goods.Now != GoodsWork.Stage.None);
                if (nothingToOffer) return "";
                if (_goods && _goods.Offer.Length > 0) return _goods.Offer;
                return Time.time > _tellUntil ? "" : "Take passengers";
            }
        }

        /// <summary>What has just happened.</summary>
        public string Notice { get; private set; } = "";

        Ride Course => _ride ??= new Ride(this);

        /// <summary>The fare for a distance by road, in whole rupees.</summary>
        public static int FareFor(float metres, bool jeep) => Fares.ForARide(metres, jeep);

        /// <summary>What is really handed over: a tip of a tenth for a smooth ride, a tenth less for every bump, never under half.</summary>
        public static int Paid(int fare, int bumps) => Fares.PaidForARide(fare, bumps);

        public void StartWork()
        {
            _vehicle = _player.Vehicle;
            if (!_vehicle || Course.Stage != RideStage.Off) return;
            Course.Start();
            Follow(_vehicle.GetComponent<VehicleDamage>());
        }

        public void Say(string notice)
        {
            Notice = notice;
            _until = Time.time + NoticeFor;
        }

        void Awake()
        {
            _player = GetComponent<PlayerSession>();
            _controls = GameControls.Instance;
            _goods = GetComponent<GoodsWork>();
        }

        void OnDisable() => Follow(null);

        void Update()
        {
            if (Notice.Length > 0 && Time.time > _until) Notice = "";
            if (GameState.MenuOpen) return;
            bool driving = _player.Vehicle;
            if (_player.Vehicle != _toldIn)
            {
                _toldIn = _player.Vehicle;
                _tellUntil = Time.time + TellFor;
            }

            if (driving && _controls.Work.WasPressedThisFrame())
            {
                PressTheWorkKey();
                return;
            }

            if (Course.Stage == RideStage.Off) return;
            Course.Step(Sight(driving), Time.deltaTime);
            if (Course.Stage == RideStage.Off) Follow(null);
        }

        // A load to carry takes the key first; otherwise it begins or ends the taking of passengers.
        void PressTheWorkKey()
        {
            bool off = Course.Stage == RideStage.Off;
            if (off && _goods && _goods.Pressed()) return;
            if (off)
            {
                StartWork();
                return;
            }

            Course.WorkKey();
            Follow(null);
        }

        RideSight Sight(bool driving)
        {
            var sight = new RideSight();
            sight.VehicleThere = _vehicle;
            sight.AtTheWheel = driving && _player.Vehicle == _vehicle;
            sight.WayIsShown = WorldMap.Goal != null;
            if (!_vehicle) return sight;

            Vector3 at = _vehicle.transform.position;
            sight.SpeedKmh = _vehicle.SpeedKmh;
            sight.ToDestination = Flat(Destination - at);
            sight.PassengerThere = Passenger && !Passenger.Dead;
            sight.PassengerWaits = Waiting(Passenger);
            if (!Passenger) return sight;

            sight.ToPassenger = Flat(Passenger.transform.position - at);
            sight.PassengerToDoor = Flat(Passenger.transform.position - Door());
            return sight;
        }

        // The bumps are counted from what the vehicle itself feels.
        void Follow(VehicleDamage damage)
        {
            if (_damage) _damage.Knocked -= OnStruck;
            _damage = damage;
            if (_damage) _damage.Knocked += OnStruck;
        }

        void OnStruck(float strength) => Course.Struck(strength);

        // The kerb side: India drives on the left.
        Vector3 Door()
        {
            VehicleCabin cabin = _vehicle.GetComponent<VehicleCabin>();
            return _vehicle.transform.TransformPoint(new Vector3(-cabin.DoorSide, 0f, cabin.PassengerSeat.z));
        }

        Vector3 Away()
        {
            Vector3 left = -_vehicle.transform.right;
            left.y = 0f;
            return Door() + left.normalized * 2.5f - _vehicle.transform.forward * 9f;
        }

        static float Flat(Vector3 v)
        {
            v.y = 0f;
            return v.magnitude;
        }

        static bool Waiting(Person p) => p && p.isActiveAndEnabled && !p.Dead && !p.IsChild && !p.Afraid;

        static void Mark(Vector3 at)
        {
            if (!WorldMap.Instance) return;
            WorldMap.Instance.Clear();
            WorldMap.Instance.Mark(at);
        }

        // ---- What the rule asks of the world.

        // Grown people standing by a road, not too near and not too far; not those who are at work.
        bool IRideWorld.FindPassenger()
        {
            Vector3 me = _vehicle.transform.position;
            RoadGraph road = RoadGraph.Instance;
            if (!road) return false;
            bool Wants(Person p)
            {
                if (!Waiting(p) || p.Is != Person.Role.Bystander) return false;
                if (Flat(p.transform.position - me) is not (> NearestCall and < FurthestCall)) return false;
                return Route.Nearest(road, p.transform.position, Ride.StopWithin - 3f) >= 0;
            }

            List<Person> all = Person.All.Where(Wants).ToList();
            if (all.Count == 0) return false;
            Passenger = all.OrderBy(p => Flat(p.transform.position - me) * (0.6f + (float)_dice.NextDouble())).First();
            return true;
        }

        bool IRideWorld.FindDestination(out float metresByRoad, out bool byJeep)
        {
            metresByRoad = 0f;
            RoadGraph road = RoadGraph.Instance;
            Vector3 me = _vehicle.transform.position;
            var way = new List<Vector3>();
            byJeep = _vehicle.GetComponent<VehicleCabin>().PassengerSeat.z > -0.5f;
            bool InReach(WorldPlace p) => Flat(p.transform.position - me) is > ShortestRide * 0.6f and < LongestRide;
            foreach (WorldPlace place in FindObjectsByType<WorldPlace>().Where(InReach).OrderBy(_ => _dice.Next()).Take(8))
            {
                if (!Route.Find(road, me, place.transform.position, way)) continue;
                float metres = Route.Length(way);
                if (metres is < ShortestRide or > LongestRide) continue;
                Destination = way[^1];
                DestinationName = place.DisplayName;
                metresByRoad = metres;
                return true;
            }

            return false;
        }

        void IRideWorld.CallToTheDoor() => Passenger.GoTo(Door());

        void IRideWorld.WaitWhereHeIs() => Passenger.GoTo(null);

        void IRideWorld.Forget() => Passenger = null;

        void IRideWorld.LetGo()
        {
            if (Passenger) Passenger.GoTo(null);
            Passenger = null;
        }

        void IRideWorld.Seat() => Passenger.Sit(_vehicle.transform, _vehicle.GetComponent<VehicleCabin>().PassengerSeat);

        void IRideWorld.SetDown()
        {
            if (Passenger && _vehicle) Passenger.GetDown(Door(), Away());
            else if (Passenger) Passenger.GoTo(null);
            Passenger = null;
        }

        void IRideWorld.Pay(int rupees)
        {
            SaveGame.Current.Money += rupees;
            SaveGame.Write();
        }

        void IRideWorld.ShowTheWay(RideStage to)
        {
            if (to == RideStage.ToPassenger) Mark(Passenger.transform.position);
            else if (to == RideStage.Carrying) Mark(Destination);
            else WorldMap.Instance?.Clear();
        }

        void IRideWorld.Tell(RideNews news, int rupees, int bumps)
        {
            if (news == RideNews.Looking) Say("Looking for passengers");
            else if (news == RideNews.SomeoneWaits) Say("Someone is waiting for a ride");
            else if (news == RideNews.NoMore) Say("No more passengers for now");
            else if (news == RideNews.GetsDownUnpaid) Say("Your passenger gets down without paying");
            else if (news == RideNews.ChangedHisMind) Say("He has changed his mind");
            else if (news == RideNews.WhereTo) SayWhereTo(rupees);
            else SayThanks(rupees, bumps);
        }

        void SayWhereTo(int fare)
        {
            (string said, string means) = Going[_dice.Next(Going.Length)];
            GetComponent<Talk>().Say(string.Format(said, DestinationName), string.Format(means, DestinationName));
            Say($"To {DestinationName}: {SaveGame.Rupees(fare)}");
        }

        void SayThanks(int paid, int bumps)
        {
            string said = bumps == 0 ? "Valare nannayi, balance vecho." : bumps < 3 ? "Ithirikkoode sookshichu odikkanam." : "Ente daivame! Ini njan nadannolam.";
            string means = bumps == 0 ? "Very good, keep the change." : bumps < 3 ? "You should drive a little more carefully." : "My God! From now on I walk.";
            GetComponent<Talk>().Say(said, means);
            Say($"{SaveGame.Rupees(paid)} earned");
        }
    }
}
