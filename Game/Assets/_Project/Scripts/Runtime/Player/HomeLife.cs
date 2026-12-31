using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Idukki.Controls;
using Idukki.Core;
using Idukki.People;
using Idukki.Rules.Home;
using Idukki.UI;
using Idukki.Vehicles;
using Idukki.World;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>
    /// The player and his houses. The game begins in the house he last slept in: the door opens and he walks out onto the veranda. At his bed he
    /// can sleep, which heals him and saves the game; at the door of a house that is for sale he can buy it; at the counter of a shop he can have what it
    /// sells. What is offered where, what the key does and what is said are rules (<c>Rules/Home</c>); this component finds the houses and does it.
    /// </summary>
    [RequireComponent(typeof(PlayerSession), typeof(PlayerWalker))]
    public sealed class HomeLife : MonoBehaviour
    {
        readonly Notice _told = new Notice();
        readonly List<HouseNear> _near = new List<HouseNear>();
        PlayerSession _player;
        PlayerWalker _walker;
        PlayerHealth _health;
        GameControls _controls;
        VehicleController _own;

        /// <summary>What can be done here, for the HUD ("Sleep and save"); empty if nothing.</summary>
        public string Offer { get; private set; } = "";

        /// <summary>What has just happened ("Saved"); empty after a few seconds.</summary>
        public string Notice => _told.Words;

        /// <summary>1 while the screen is dark, asleep.</summary>
        public float Dark { get; private set; }

        /// <summary>The shop at whose counter he stands, if it has something for him.</summary>
        public Shop At { get; private set; }

        static bool WorldIsThere => !WorldStreamer.Instance || WorldStreamer.Instance.Ready;

        /// <summary>The house he last slept in, or his first.</summary>
        public static House Home()
        {
            return House.All.FirstOrDefault(h => h.Owned && h.Name == SaveGame.Current.Home) ?? House.All.FirstOrDefault(h => h.Price == 0);
        }

        /// <summary>Tells the player something at the top of the screen for a few seconds.</summary>
        public void Tell(string words) => _told.Say(words);

        /// <summary>The screen goes dark, something is done, and it is light again.</summary>
        public IEnumerator Blackout(Action meanwhile, string words)
        {
            yield return GoesDark();
            meanwhile();
            yield return null;
            while (!WorldIsThere) yield return null;
            yield return new WaitForSeconds(0.9f);
            Tell(words);
            yield return GetsLight();
        }

        /// <summary>Stands him inside the front door and has him walk out. The player can take over at any moment.</summary>
        public void ComeOutOf(House home)
        {
            StandInside(home);
            _walker.WalkTo(home.Outside.position);
        }

        /// <summary>Has his own vehicle standing in the yard of the house he is at, repaired, unless it is there already and whole.</summary>
        public void BringVehicleHome()
        {
            House home = Home();
            if (!_own || !home) return;
            Transform its = _own.transform;
            bool hurt = _own.TryGetComponent(out VehicleDamage damage) && damage.Health < VehicleDamage.Full;
            bool there = Yard.StandsThere(_own.gameObject.activeSelf, Vector3.Distance(its.position, home.Parking.position), its.up.y);
            if (!Yard.MustBeBrought(there, hurt)) return;
            _own.gameObject.SetActive(true);
            if (damage) damage.Repair();
            _own.Refuel();
            _own.Teleport(home.Parking.position, home.Parking.rotation);
        }

        /// <summary>Heals, remembers the house and writes the save. False if it could not be written.</summary>
        public bool SleepNow(House house)
        {
            _health.Restore();
            SaveGame.Current.Health = _health.Current;
            SaveGame.Current.Home = house.Name;
            BringVehicleHome();
            if (Daylight.Instance)
            {
                Daylight.Instance.ToMorning();
                SaveGame.Current.Hour = Daylight.Instance.Hour;
            }

            return SaveGame.Write();
        }

        void Awake()
        {
            _player = GetComponent<PlayerSession>();
            _walker = GetComponent<PlayerWalker>();
            _health = GetComponent<PlayerHealth>();
            _controls = GameControls.Instance;
        }

        IEnumerator Start()
        {
            House first = Home();
            if (first) StandInside(first);          // so that the right square of the world is loaded
            yield return null;
            while (!WorldIsThere) yield return null;
            House home = Home();
            if (!home) yield break;
            _own = _player.FirstVehicle;
            if (_own && _own.TryGetComponent(out VehicleDamage damage)) damage.KeepWhenCleared = true;
            _health.Set(SaveGame.Current.Health);
            ComeOutOf(home);
        }

        void Update()
        {
            _told.Step(Time.deltaTime);
            bool free = _player.Current == PlayerSession.Mode.OnFoot && Dark <= 0f;
            HouseHere here = Doorstep.Among(Around(free));
            House house = here.Index < 0 ? null : House.All[here.Index];
            At = free && !house ? Shop.At(transform.position) : null;
            Offer = At ? AtTheCounter() : AtTheHouse(here.Offer, house);
            Do(Doorstep.Deed(here.Offer, At, At && At.Price == 0, GameState.MenuOpen, _controls.Talk.WasPressedThisFrame()), house);
        }

        static string AtTheHouse(HomeOffer offer, House house)
        {
            return house ? HomeWords.Offer(offer, house.Name, SaveGame.Rupees(house.Price)) : "";
        }

        string AtTheCounter() => HomeWords.AtCounter(At.Sells, SaveGame.Rupees(At.Price), At.Price == 0);

        // How near he is to each house's bed and door.
        List<HouseNear> Around(bool free)
        {
            _near.Clear();
            Vector3 me = transform.position;
            for (int i = 0; free && i < House.All.Count; i++)
            {
                House h = House.All[i];
                _near.Add(new HouseNear(h.Owned, Vector3.Distance(h.Bed.position, me), Vector3.Distance(h.Outside.position, me)));
            }

            return _near;
        }

        void Do(HomeDeed deed, House house)
        {
            switch (deed)
            {
                case HomeDeed.OpenShop:
                    if (DressShop.Instance) DressShop.Instance.Show(At);
                    break;
                case HomeDeed.BuyAtCounter:
                    BuyAtTheCounter();
                    break;
                case HomeDeed.Sleep:
                    StartCoroutine(Sleep(house));
                    break;
                case HomeDeed.BuyHouse:
                    bool bought = house.Buy();
                    Tell(HomeWords.AfterTheDoor(bought, house.Name, SaveGame.Rupees(SaveGame.Current.Money)));
                    break;
            }
        }

        void BuyAtTheCounter()
        {
            bool bought = At.Buy(_health);
            if (bought) GetComponent<Talk>().Say(At.Thanks.said, At.Thanks.means);
            Tell(HomeWords.AfterTheCounter(bought, SaveGame.Rupees(SaveGame.Current.Money)));
        }

        void StandInside(House home) => _player.StandAt(home.Inside.position, home.Inside.eulerAngles.y);

        IEnumerator Sleep(House house)
        {
            yield return GoesDark();
            Tell(HomeWords.AfterSleep(SleepNow(house)));
            yield return new WaitForSeconds(0.8f);
            yield return GetsLight();
        }

        IEnumerator GoesDark()
        {
            for (Dark = Darkness.Begins; Dark < 1f; Dark = Darkness.Darker(Dark, Time.deltaTime)) yield return null;
        }

        IEnumerator GetsLight()
        {
            for (; Dark > 0f; Dark = Darkness.Lighter(Dark, Time.deltaTime)) yield return null;
        }
    }
}
