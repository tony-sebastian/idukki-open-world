using System.Collections;
using System.Linq;
using Idukki.Controls;
using Idukki.Core;
using Idukki.Rules.Home;
using Idukki.Vehicles;
using Idukki.World;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>
    /// The player and his houses. The game begins in the house he last slept in: the door opens and he walks out onto the veranda. At his bed he
    /// can sleep, which heals him and saves the game; at the door of a house that is for sale he can buy it; at the counter of a shop he can have what it sells.
    /// What is offered where, what the key does and what is said are rules (<c>Rules/Home</c>); this component finds the houses and does it.
    /// </summary>
    [RequireComponent(typeof(PlayerSession), typeof(PlayerWalker))]
    public sealed class HomeLife : MonoBehaviour
    {
        PlayerSession _player; PlayerWalker _walker; PlayerHealth _health; GameControls _controls; VehicleController _own;
        readonly Rules.Home.Notice _told = new Rules.Home.Notice(); readonly System.Collections.Generic.List<HouseNear> _near = new System.Collections.Generic.List<HouseNear>();

        /// <summary>What can be done here, for the HUD ("Sleep and save"); empty if nothing.</summary>
        public string Offer { get; private set; } = "";
        /// <summary>What has just happened ("Saved"); empty after a few seconds.</summary>
        public string Notice => _told.Words;
        /// <summary>1 while the screen is dark, asleep.</summary>
        public float Dark { get; private set; }

        /// <summary>The shop at whose counter he stands, if it has something for him.</summary>
        public Shop At { get; private set; }

        void Awake() { _player = GetComponent<PlayerSession>(); _walker = GetComponent<PlayerWalker>(); _health = GetComponent<PlayerHealth>(); _controls = GameControls.Instance; }

        IEnumerator Start()
        {
            House first = Home(); if (first) _player.StandAt(first.Inside.position, first.Inside.eulerAngles.y);           // so that the right square of the world is loaded
            yield return null; while (WorldStreamer.Instance && !WorldStreamer.Instance.Ready) yield return null;
            House home = Home(); if (!home) yield break; _own = _player.FirstVehicle; if (_own && _own.TryGetComponent(out VehicleDamage damage)) damage.KeepWhenCleared = true;
            _health.Set(SaveGame.Current.Health); ComeOutOf(home);
        }

        /// <summary>Tells the player something at the top of the screen for a few seconds.</summary>
        public void Tell(string words) => Say(words);

        /// <summary>The screen goes dark, something is done, and it is light again.</summary>
        public IEnumerator Blackout(System.Action meanwhile, string words)
        {
            for (Dark = Darkness.Begins; Dark < 1f; Dark = Darkness.Darker(Dark, Time.deltaTime)) yield return null; meanwhile(); yield return null; while (WorldStreamer.Instance && !WorldStreamer.Instance.Ready) yield return null; yield return new WaitForSeconds(0.9f); Say(words); for (; Dark > 0f; Dark = Darkness.Lighter(Dark, Time.deltaTime)) yield return null;
        }

        /// <summary>The house he last slept in, or his first.</summary>
        public static House Home() => House.All.FirstOrDefault(h => h.Owned && h.Name == SaveGame.Current.Home) ?? House.All.FirstOrDefault(h => h.Price == 0);

        /// <summary>Stands him inside the front door and has him walk out. The player can take over at any moment.</summary>
        public void ComeOutOf(House home)
        {
            _player.StandAt(home.Inside.position, home.Inside.eulerAngles.y); _walker.WalkTo(home.Outside.position);
        }

        void Update()
        {
            _told.Step(Time.deltaTime);
            bool free = _player.Current == PlayerSession.Mode.OnFoot && Dark <= 0f; Vector3 me = transform.position; _near.Clear();
            if (free) foreach (House h in House.All) _near.Add(new HouseNear(h.Owned, Vector3.Distance(h.Bed.position, me), Vector3.Distance(h.Outside.position, me)));
            HouseHere here = Doorstep.Among(_near); House house = here.Index < 0 ? null : House.All[here.Index];
            At = free && !house ? Shop.At(me) : null;
            Offer = At ? HomeWords.AtCounter(At.Sells, SaveGame.Rupees(At.Price), At.Price == 0) : HomeWords.Offer(here.Offer, house ? house.Name : "", house ? SaveGame.Rupees(house.Price) : "");
            switch (Doorstep.Deed(here.Offer, At, At && At.Price == 0, GameState.MenuOpen, _controls.Talk.WasPressedThisFrame()))
            {
                case HomeDeed.OpenShop: if (UI.DressShop.Instance) UI.DressShop.Instance.Show(At); break;
                case HomeDeed.BuyAtCounter: { bool bought = At.Buy(_health); if (bought) { var (said, means) = At.Thanks; GetComponent<People.Talk>().Say(said, means); } Say(HomeWords.AfterTheCounter(bought, SaveGame.Rupees(SaveGame.Current.Money))); break; }
                case HomeDeed.Sleep: StartCoroutine(Sleep(house)); break;
                case HomeDeed.BuyHouse: { bool bought = house.Buy(); Say(HomeWords.AfterTheDoor(bought, house.Name, SaveGame.Rupees(SaveGame.Current.Money))); break; }
            }
        }

        /// <summary>Has his own vehicle standing in the yard of the house he is at, repaired, unless it is there already and whole.</summary>
        public void BringVehicleHome()
        {
            House home = Home(); if (!_own || !home) return; bool hurt = _own.TryGetComponent(out VehicleDamage damage) && damage.Health < VehicleDamage.Full;
            bool there = Yard.StandsThere(_own.gameObject.activeSelf, Vector3.Distance(_own.transform.position, home.Parking.position), _own.transform.up.y); if (!Yard.MustBeBrought(there, hurt)) return;
            _own.gameObject.SetActive(true); if (damage) damage.Repair(); _own.Refuel(); _own.Teleport(home.Parking.position, home.Parking.rotation);
        }

        IEnumerator Sleep(House house)
        {
            for (Dark = Darkness.Begins; Dark < 1f; Dark = Darkness.Darker(Dark, Time.deltaTime)) yield return null;
            Say(HomeWords.AfterSleep(SleepNow(house))); yield return new WaitForSeconds(0.8f);
            for (; Dark > 0f; Dark = Darkness.Lighter(Dark, Time.deltaTime)) yield return null;
        }

        /// <summary>Heals, remembers the house and writes the save. False if it could not be written.</summary>
        public bool SleepNow(House house) { _health.Restore(); SaveGame.Current.Health = _health.Current; SaveGame.Current.Home = house.Name; BringVehicleHome(); if (Daylight.Instance) { Daylight.Instance.ToMorning(); SaveGame.Current.Hour = Daylight.Instance.Hour; } return SaveGame.Write(); }

        void Say(string notice) => _told.Say(notice);
    }
}
