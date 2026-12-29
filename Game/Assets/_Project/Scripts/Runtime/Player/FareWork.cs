using System.Collections.Generic;
using System.Linq;
using Idukki.Controls;
using Idukki.Core;
using Idukki.People;
using Idukki.UI;
using Idukki.Vehicles;
using Idukki.World;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>
    /// A living: carrying passengers by auto or by jeep, as people here do. With work switched on at the wheel somebody a little way off wants to go
    /// somewhere; stop beside him, he gets in and says where; stop near there, he pays the fare by the meter and walks off. The fare is Kerala's for an auto:
    /// a least amount for the first stretch, then so much a kilometre by the shortest road. A bump on the way costs the tip and then some of the fare.
    /// </summary>
    [RequireComponent(typeof(PlayerSession))]
    public sealed class FareWork : MonoBehaviour
    {
        public enum Stage { Off, Looking, ToPassenger, Boarding, Carrying }

        const float LeastFare = 30f, LeastFor = 1500f, PerKilometre = 15f, JeepTimes = 1.6f;
        const float StopWithin = 11f, StopWithinThere = 28f, StandingKmh = 2f, NearestCall = 40f, FurthestCall = 900f, ShortestRide = 700f, LongestRide = 7000f, NoticeFor = 5f;

        public Stage Now { get; private set; }
        /// <summary>The passenger waited for or carried, or null.</summary>
        public Person Passenger { get; private set; }
        /// <summary>Where he wants to go.</summary>
        public Vector3 Destination { get; private set; }
        public string DestinationName { get; private set; } = "";
        /// <summary>What he will pay for a ride without a bump, in rupees.</summary>
        public int Fare { get; private set; }
        public int Bumps { get; private set; }
        /// <summary>What can be done, for the HUD, and what has just happened.</summary>
        public string Offer => !_player || !_player.Vehicle || Now != Stage.Off || _goods && _goods.Now != GoodsWork.Stage.None ? "" : _goods && _goods.Offer.Length > 0 ? _goods.Offer : Time.time > _tellUntil ? "" : "Take passengers";
        public string Notice { get; private set; } = "";
        const float TellFor = 8f; float _tellUntil; VehicleController _toldIn;          // said for a moment after getting in, then out of the way of the dials

        GoodsWork _goods; PlayerSession _player; GameControls _controls; VehicleController _vehicle; VehicleDamage _damage; float _until, _again, _wait; System.Random _dice = new System.Random();
        static readonly (string said, string means)[] Going = { ("{0} vare pokanam.", "I need to go to {0}."), ("{0} pokumo, chetta?", "Will you go to {0}, brother?"), ("{0}, pathukke poyal mathi.", "{0}. No hurry, go gently.") };

        void Awake() { _player = GetComponent<PlayerSession>(); _controls = GameControls.Instance; _goods = GetComponent<GoodsWork>(); }
        void OnDisable() => Follow(null);

        /// <summary>The fare for a distance by road, in whole rupees.</summary>
        public static int FareFor(float metres, bool jeep) => Mathf.RoundToInt((LeastFare + Mathf.Max(0f, metres - LeastFor) * 0.001f * PerKilometre) * (jeep ? JeepTimes : 1f));

        /// <summary>What is really handed over: a tip of a tenth for a smooth ride, a tenth less for every bump, never under half.</summary>
        public static int Paid(int fare, int bumps) => Mathf.RoundToInt(fare * (bumps == 0 ? 1.1f : Mathf.Max(0.5f, 1f - 0.1f * bumps)));

        void Update()
        {
            if (Notice.Length > 0 && Time.time > _until) Notice = "";
            if (GameState.MenuOpen) return; bool driving = _player.Vehicle; if (_player.Vehicle != _toldIn) { _toldIn = _player.Vehicle; _tellUntil = Time.time + TellFor; }
            if (driving && _controls.Work.WasPressedThisFrame()) { if (Now == Stage.Off && _goods && _goods.Pressed()) return; if (Now == Stage.Off) StartWork(); else StopWork(Now == Stage.Carrying ? "Your passenger gets down without paying" : "No more passengers for now"); return; }
            if (Now == Stage.Off) return;
            if (!driving || _player.Vehicle != _vehicle) { if (Now != Stage.Boarding || !_vehicle) { StopWork(Now == Stage.Carrying ? "Your passenger gets down without paying" : ""); return; } }
            switch (Now)
            {
                case Stage.Looking:
                    if ((_again -= Time.deltaTime) > 0f) return; _again = 2f; if (!FindPassenger()) return; Now = Stage.ToPassenger; Mark(Passenger.transform.position); Say("Someone is waiting for a ride"); break;
                case Stage.ToPassenger:
                    if (!Waiting(Passenger)) { Passenger = null; Now = Stage.Looking; WorldMap.Instance?.Clear(); return; }
                    if (_vehicle.SpeedKmh < StandingKmh && Flat(Passenger.transform.position - _vehicle.transform.position) < StopWithin) { Now = Stage.Boarding; _wait = 9f; Passenger.GoTo(Door()); }
                    break;
                case Stage.Boarding:
                    if (!Passenger || Passenger.Dead) { Passenger = null; Now = Stage.Looking; return; }
                    if (_vehicle.SpeedKmh > 8f || Flat(Passenger.transform.position - _vehicle.transform.position) > StopWithin * 1.6f) { Passenger.GoTo(null); Now = Stage.ToPassenger; return; }        // drove off without him
                    _wait -= Time.deltaTime; if (Flat(Passenger.transform.position - Door()) > 0.75f && _wait > 0f) { Passenger.GoTo(Door()); return; }
                    if (!FindDestination()) { Passenger.GoTo(null); StopWork("He has changed his mind"); return; }
                    Passenger.Sit(_vehicle.transform, _vehicle.GetComponent<VehicleCabin>().PassengerSeat); Bumps = 0; Now = Stage.Carrying; Mark(Destination);
                    (string said, string means) = Going[_dice.Next(Going.Length)]; GetComponent<Talk>().Say(string.Format(said, DestinationName), string.Format(means, DestinationName)); Say($"To {DestinationName}: {SaveGame.Rupees(Fare)}"); break;
                case Stage.Carrying:
                    if (_vehicle.SpeedKmh < StandingKmh && Flat(Destination - _vehicle.transform.position) < StopWithinThere) Arrive(); else if (WorldMap.Goal == null && Flat(Destination - _vehicle.transform.position) > 80f) Mark(Destination); break;
            }
        }

        public void StartWork() { _vehicle = _player.Vehicle; if (!_vehicle || Now != Stage.Off) return; Now = Stage.Looking; _again = 0f; Say("Looking for passengers"); Follow(_vehicle.GetComponent<VehicleDamage>()); }

        void StopWork(string why)
        {
            if (Now == Stage.Carrying && Passenger && _vehicle) Passenger.GetDown(Door(), Away()); else if (Passenger) Passenger.GoTo(null);
            Passenger = null; Now = Stage.Off; Follow(null); WorldMap.Instance?.Clear(); if (why.Length > 0) Say(why);
        }

        void Arrive()
        {
            int paid = Paid(Fare, Bumps); SaveGame.Current.Money += paid; SaveGame.Write(); Passenger.GetDown(Door(), Away()); Passenger = null; Now = Stage.Looking; _again = 6f; WorldMap.Instance?.Clear();
            GetComponent<Talk>().Say(Bumps == 0 ? "Valare nannayi, balance vecho." : Bumps < 3 ? "Ithirikkoode sookshichu odikkanam." : "Ente daivame! Ini njan nadannolam.", Bumps == 0 ? "Very good, keep the change." : Bumps < 3 ? "You should drive a little more carefully." : "My God! From now on I walk."); Say($"{SaveGame.Rupees(paid)} earned");
        }

        // The bumps are counted from what the vehicle itself feels.
        void Follow(VehicleDamage damage) { if (_damage) _damage.Knocked -= OnStruck; _damage = damage; if (_damage) _damage.Knocked += OnStruck; }
        void OnStruck(float strength) { if (Now == Stage.Carrying && strength > 2.5f) Bumps++; }

        // The kerb side: India drives on the left.
        Vector3 Door() { Transform v = _vehicle.transform; Vector3 at = v.TransformPoint(new Vector3(-_vehicle.GetComponent<VehicleCabin>().DoorSide, 0f, _vehicle.GetComponent<VehicleCabin>().PassengerSeat.z)); return at; }
        Vector3 Away() { Vector3 left = -_vehicle.transform.right; left.y = 0f; return Door() + left.normalized * 2.5f - _vehicle.transform.forward * 9f; }

        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }
        static bool Waiting(Person p) => p && p.isActiveAndEnabled && !p.Dead && !p.IsChild && !p.Afraid;

        bool FindPassenger()
        {
            Vector3 me = _vehicle.transform.position; RoadGraph road = RoadGraph.Instance; if (!road) return false;
            // Grown people standing by a road, not too near and not too far; not those who are at work.
            List<Person> all = Person.All.Where(p => Waiting(p) && p.Is == Person.Role.Bystander && Flat(p.transform.position - me) is > NearestCall and < FurthestCall && Route.Nearest(road, p.transform.position, StopWithin - 3f) >= 0).ToList();
            if (all.Count == 0) return false; Passenger = all.OrderBy(p => Flat(p.transform.position - me) * (0.6f + (float)_dice.NextDouble())).First(); return true;
        }

        bool FindDestination()
        {
            RoadGraph road = RoadGraph.Instance; Vector3 me = _vehicle.transform.position; var way = new List<Vector3>(); bool jeep = _vehicle.GetComponent<VehicleCabin>().PassengerSeat.z > -0.5f;
            foreach (WorldPlace place in FindObjectsByType<WorldPlace>(FindObjectsSortMode.None).Where(p => Flat(p.transform.position - me) is > ShortestRide * 0.6f and < LongestRide).OrderBy(_ => _dice.Next()).Take(8))
            {
                if (!Route.Find(road, me, place.transform.position, way)) continue; float metres = Route.Length(way); if (metres is < ShortestRide or > LongestRide) continue;
                Destination = way[^1]; DestinationName = place.DisplayName; Fare = FareFor(metres, jeep); return true;
            }
            return false;
        }

        static void Mark(Vector3 at) { if (!WorldMap.Instance) return; WorldMap.Instance.Clear(); WorldMap.Instance.Mark(at); }
        public void Say(string notice) { Notice = notice; _until = Time.time + NoticeFor; }
    }
}
