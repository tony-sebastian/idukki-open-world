using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Idukki.Core;
using Idukki.Rules.Home;
using Idukki.Rules.Saves;
using Idukki.World;
using OpenWorld.Controls;
using OpenWorld.Core;
using OpenWorld.Player;
using OpenWorld.Rendering;
using OpenWorld.World;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>
    /// The player and his houses. The game begins in the house he last slept in: he opens the door himself. At his bed he
    /// can sleep, which heals him and saves the game; at the door of a house that is for sale he can buy it; at the counter of a shop he can have what it
    /// sells. What is offered where, what the key does and what is said are rules (<c>Rules/Home</c>); this component finds the houses and does it.
    /// </summary>
    [RequireComponent(typeof(PlayerSession), typeof(PlayerWalker))]
    public sealed partial class HomeLife : MonoBehaviour
    {
        const float WarningFor = 12f; // seconds

        readonly Notice _told = new Notice();
        readonly Night _night = new Night();
        readonly HisVehicle _own = new HisVehicle();
        readonly List<HouseNear> _near = new List<HouseNear>();
        PlayerSession _player;
        PlayerHealth _health;
        GameControls _controls;

        /// <summary>What can be done here, for the HUD ("Sleep and save"); empty if nothing.</summary>
        public string Offer { get; private set; } = "";

        /// <summary>What has just happened ("Saved"); empty after a few seconds.</summary>
        public string Notice => _told.Words;

        /// <summary>1 while the screen is dark, asleep.</summary>
        public float Dark => _night.Dark;

        /// <summary>The shop at whose counter he stands, if it has something for him.</summary>
        public Shop At { get; private set; }

        /// <summary>He wants to see the clothes of this shop.</summary>
        [AutoStaticsCleanup]
        public static event System.Action<Shop> TriesClothes;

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
            yield return _night.Falls();
            meanwhile();
            yield return null;
            while (!Outside.GroundIsThere)
            {
                yield return null;
            }

            yield return new WaitForSeconds(0.9f);
            Tell(words);
            yield return _night.Lifts();
        }

        /// <summary>The screen goes dark, something is done that takes its time, and it is light again.</summary>
        public IEnumerator InTheDark(IEnumerator meanwhile)
        {
            yield return _night.Falls();
            yield return meanwhile;
            yield return _night.Lifts();
        }

        /// <summary>Has his own vehicle standing in the yard of the house he is at, repaired, unless it is there already and whole.</summary>
        public void BringVehicleHome() => _own.BringTo(Home());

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
            _health = GetComponent<PlayerHealth>();
            _controls = GameControls.Instance;
        }

        IEnumerator Start()
        {
            House first = Home();
            if (first)
            {
                StandInside(first); // so that the right square of the world is loaded
            }

            yield return null;
            while (!Outside.GroundIsThere)
            {
                yield return null;
            }

            House home = Home();
            if (!home)
            {
                yield break;
            }

            _own.Is(_player.FirstVehicle);
            _health.Set(SaveGame.Current.Health);
            StandInside(home); // again, now that there is a floor
        }

        void Update()
        {
            _told.Step(Time.deltaTime);
            Warn();
            bool free = _player.Current == PlayerSession.Mode.OnFoot && Dark <= 0f;
            HouseHere here = Doorstep.Among(Around(free));
            House house = here.Index < 0 ? null : House.All[here.Index];
            At = free && !house ? Shop.At(transform.position) : null;
            Offer = At ? AtTheCounter() : AtTheHouse(here.Offer, house);
            Do(Doorstep.Deed(here.Offer, At, At && At.Price == 0, GameState.MenuOpen, _controls.Talk.WasPressedThisFrame()), house);
        }

        // That the device is too slow for the game, said once (Rules/Picture/TooSlow).
        void Warn()
        {
            string slow = QualityLevels.Instance ? QualityLevels.Instance.Slow.Take() : "";
            if (slow.Length > 0)
            {
                _told.Say(slow, WarningFor);
            }
        }

        static string AtTheHouse(HomeOffer offer, House house)
        {
            return house ? HomeWords.Offer(offer, house.Name, Rupees.Written(house.Price)) : "";
        }

        string AtTheCounter() => HomeWords.AtCounter(At.Sells, Rupees.Written(At.Price), At.Price == 0);

        // How near he is to each house's bed and door.
        List<HouseNear> Around(bool free)
        {
            _near.Clear();
            Vector3 me = transform.position;
            for (int i = 0; free && i < House.All.Count; i++)
            {
                House h = House.All[i];
                _near.Add(
                    new HouseNear(
                        h.Owned,
                        Vector3.Distance(h.Bed.position, me),
                        Vector3.Distance(h.Outside.position, me),
                        Vector3.Distance(h.Leaf, me),
                        h.DoorIsOpen
                    )
                );
            }

            return _near;
        }

        void Do(HomeDeed deed, House house)
        {
            switch (deed)
            {
                case HomeDeed.OpenShop:
                    TriesClothes?.Invoke(At);
                    break;
                case HomeDeed.BuyAtCounter:
                    BuyAtTheCounter();
                    break;
                case HomeDeed.Sleep:
                    StartCoroutine(Sleep(house));
                    break;
                case HomeDeed.TurnDoor:
                    house.TurnDoor();
                    break;
                case HomeDeed.BuyHouse:
                    bool bought = house.Buy();
                    Tell(HomeWords.AfterTheDoor(bought, house.Name, Rupees.Written(SaveGame.Current.Money)));
                    break;
            }
        }

        void BuyAtTheCounter()
        {
            bool bought = At.Buy();
            if (bought)
            {
                _health.Set(_health.Current + At.Heals);
                GetComponent<Talk>().Say(At.Thanks.said, At.Thanks.means);
            }

            Tell(HomeWords.AfterTheCounter(bought, Rupees.Written(SaveGame.Current.Money)));
        }

        /// <summary>Puts him in the front room, before the door.</summary>
        public void StandInside(House home) => _player.StandAt(home.Inside.position, home.Inside.eulerAngles.y);

        IEnumerator Sleep(House house)
        {
            yield return _night.Falls();
            Tell(HomeWords.AfterSleep(SleepNow(house)));
            yield return new WaitForSeconds(0.8f);
            yield return _night.Lifts();
        }
    }
}
