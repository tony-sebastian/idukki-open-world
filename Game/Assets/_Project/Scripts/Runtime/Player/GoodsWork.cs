using System.Collections.Generic;
using System.Linq;
using Idukki.Audio;
using Idukki.Core;
using Idukki.People;
using Idukki.UI;
using Idukki.Vehicles;
using Idukki.World;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>
    /// The other living of the hills: carrying cardamom, pepper, coffee, rice or vegetables from a trader to another place. Stop before a trader's shop, take the load, drive it there whole.
    /// It pays more than passengers do and by the kilometre; a crash spoils some of it. <see cref="FareWork"/> asks here first when the work key is pressed.
    /// </summary>
    [RequireComponent(typeof(PlayerSession))]
    public sealed class GoodsWork : MonoBehaviour
    {
        public enum Stage { None, Loading, Carrying }

        const float NearShop = 15f, StandingKmh = 2f, LoadsFor = 5f, StopWithin = 30f, Nearest = 1500f, Furthest = 14000f, BasePay = 90f, PerKilometre = 26f, AutoShare = 0.6f;
        // What a trader's board says, what he gives him to carry, and in Malayalam as it is said.
        static readonly (string trade, string load, string said)[] Loads =
        {
            ("Cardamom traders", "cardamom", "elakka"), ("Pepper and coffee", "pepper", "kurumulaku"), ("Rice and flour mill", "rice", "ari"), ("Seeds and manure", "manure", "valam"), ("Vegetables and fruits", "vegetables", "pachakkari"),
        };

        [SerializeField] GameObject _sacks;

        public Stage Now { get; private set; }
        public Vector3 Destination { get; private set; }
        public string DestinationName { get; private set; } = "";
        public int Pay { get; private set; }
        /// <summary>How much of the load is still good, 1 to 0.3.</summary>
        public float Whole { get; private set; } = 1f;
        /// <summary>What the work key would do here; empty where there is nothing to carry.</summary>
        public string Offer => Now == Stage.None && _load >= 0 ? "Carry a load of " + Loads[_load].load : "";

        PlayerSession _player; FareWork _fares; VehicleController _vehicle; VehicleDamage _damage; GameObject _onBoard; int _load = -1, _carried; float _look, _wait; readonly System.Random _dice = new System.Random();

        public void Configure(GameObject sacks) => _sacks = sacks;
        void Awake() { _player = GetComponent<PlayerSession>(); _fares = GetComponent<FareWork>(); }
        void OnDisable() => Drop();

        /// <summary>The work key was pressed. Returns whether it was meant for here.</summary>
        public bool Pressed()
        {
            if (Now != Stage.None) { Drop(); _fares.Say("The load is given back"); return true; }
            if (_load < 0 || !Find()) return false; _vehicle = _player.Vehicle; _damage = _vehicle.GetComponent<VehicleDamage>(); if (_damage) _damage.Knocked += Struck; _carried = _load; Whole = 1f; _wait = LoadsFor; Now = Stage.Loading; _fares.Say($"Loading {Loads[_carried].load}"); return true;
        }

        void Update()
        {
            if (GameState.MenuOpen) return; if (Now == Stage.None) { if ((_look -= Time.deltaTime) <= 0f) { _look = 0.4f; _load = Trader(); } return; }
            if (!_vehicle || _player.Vehicle != _vehicle && Vector3.Distance(_player.transform.position, _vehicle.transform.position) > 60f || _damage && _damage.Health <= 0f) { Drop(); _fares.Say("The load is lost"); return; }
            if (Now == Stage.Loading)
            {
                if (_vehicle.SpeedKmh > 6f) { Drop(); _fares.Say("He drove off without the load"); return; } float before = _wait; _wait -= Time.deltaTime; if (Mathf.FloorToInt(before) != Mathf.FloorToInt(_wait)) EffectSounds.Play("Body_Fall", _vehicle.transform.position, 0.4f, 4f); if (_wait > 0f) return;
                Now = Stage.Carrying; if (_sacks) { _onBoard = Instantiate(_sacks, _vehicle.transform); bool small = _vehicle.GetComponent<VehicleCabin>().PassengerSeat.z < -0.5f; _onBoard.transform.localPosition = small ? new Vector3(0f, _vehicle.GetComponent<VehicleCabin>().Floor + 0.02f, -0.35f) : new Vector3(0f, _vehicle.GetComponent<VehicleCabin>().Floor + 0.02f, -1.15f); _onBoard.transform.localScale = Vector3.one * (small ? 0.72f : 1f); }
                GetComponent<Talk>().Say($"Ee {Loads[_carried].said} {DestinationName} vare ethikkanam. Sookshichu.", $"Take this {Loads[_carried].load} to {DestinationName}. Mind how you go."); Mark(Destination); _fares.Say($"To {DestinationName}: {SaveGame.Rupees(Pay)}"); return;
            }
            Vector3 way = Destination - _vehicle.transform.position; way.y = 0f; if (_vehicle.SpeedKmh < StandingKmh && way.magnitude < StopWithin)
            {
                int paid = Mathf.RoundToInt(Pay * Whole); SaveGame.Current.Money += paid; SaveGame.Write(); float whole = Whole; Drop(); EffectSounds.Play("Body_Fall", _vehicle.transform.position, 0.5f, 4f); GetComponent<Talk>().Say(whole > 0.95f ? "Ellam bhadram. Nandi." : "Kurachu poyallo. Saramilla.", whole > 0.95f ? "All of it safe. Thank you." : "Some of it is spoilt. Never mind."); _fares.Say($"{SaveGame.Rupees(paid)} earned");
            }
            else if (WorldMap.Goal == null && way.magnitude > 90f) Mark(Destination);
        }

        void Struck(float strength) { if (Now == Stage.Carrying && strength > 4f) Whole = Mathf.Max(0.3f, Whole - 0.04f * strength * 0.5f); }

        void Drop() { if (_damage) _damage.Knocked -= Struck; _damage = null; if (_onBoard) Destroy(_onBoard); _onBoard = null; if (Now != Stage.None) WorldMap.Instance?.Clear(); Now = Stage.None; _look = 3f; _load = -1; }

        // The trader he stands before, at the wheel of something with room for sacks.
        int Trader()
        {
            VehicleController v = _player.Vehicle; if (!v || v.SpeedKmh > StandingKmh || _fares.Now != FareWork.Stage.Off || v.GetComponentInChildren<SeatedPassenger>()) return -1; Vector3 me = v.transform.position;
            for (int i = 0; i < Loads.Length; i++) foreach (Shop s in Shop.All) if (s.Trade == Loads[i].trade) { Vector3 d = s.transform.position - me; d.y = 0f; if (d.sqrMagnitude < NearShop * NearShop) return i; } return -1;
        }

        bool Find()
        {
            RoadGraph road = RoadGraph.Instance; if (!road) return false; Vector3 me = _player.Vehicle.transform.position; var way = new List<Vector3>(); bool small = _player.Vehicle.GetComponent<VehicleCabin>().PassengerSeat.z < -0.5f;
            foreach (WorldPlace place in FindObjectsByType<WorldPlace>(FindObjectsSortMode.None).Where(p => p.Kind is "town" or "village" && Vector3.Distance(p.transform.position, me) is > Nearest * 0.6f and < Furthest).OrderBy(_ => _dice.Next()).Take(6))
            {
                if (!Route.Find(road, me, place.transform.position, way)) continue; float metres = Route.Length(way); if (metres is < Nearest or > Furthest * 1.4f) continue; Destination = way[^1]; DestinationName = place.DisplayName; Pay = PayFor(metres, small); return true;
            }
            return false;
        }

        /// <summary>What a load earns over a distance by road, in whole rupees.</summary>
        public static int PayFor(float metres, bool auto) => Mathf.RoundToInt((BasePay + metres * 0.001f * PerKilometre) * (auto ? AutoShare : 1f));

        static void Mark(Vector3 at) { if (!WorldMap.Instance) return; WorldMap.Instance.Clear(); WorldMap.Instance.Mark(at); }
    }
}
