using System.Collections;
using System.Linq;
using Idukki.Controls;
using Idukki.Core;
using Idukki.Vehicles;
using Idukki.World;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>
    /// The player and his houses. The game begins in the house he last slept in: the door opens and he walks out onto the veranda. At his bed he
    /// can sleep, which heals him and saves the game; at the door of a house that is for sale he can buy it; at the counter of a shop he can have what it sells.
    /// </summary>
    [RequireComponent(typeof(PlayerSession), typeof(PlayerWalker))]
    public sealed class HomeLife : MonoBehaviour
    {
        const float AtBed = 1.7f, AtDoor = 3f, NoticeFor = 4f;

        PlayerSession _player; PlayerWalker _walker; PlayerHealth _health; GameControls _controls; float _noticeUntil; VehicleController _own;

        /// <summary>What can be done here, for the HUD ("Sleep and save"); empty if nothing.</summary>
        public string Offer { get; private set; } = "";
        /// <summary>What has just happened ("Saved"); empty after a few seconds.</summary>
        public string Notice { get; private set; } = "";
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
            for (Dark = 0.01f; Dark < 1f; Dark = Mathf.Min(1f, Dark + Time.deltaTime * 1.4f)) yield return null; meanwhile(); yield return null; while (WorldStreamer.Instance && !WorldStreamer.Instance.Ready) yield return null; yield return new WaitForSeconds(0.9f); Say(words); for (; Dark > 0f; Dark = Mathf.Max(0f, Dark - Time.deltaTime * 1.1f)) yield return null;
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
            if (Notice.Length > 0 && Time.time > _noticeUntil) Notice = "";
            House house = null; bool bed = false; Offer = "";
            if (_player.Current == PlayerSession.Mode.OnFoot && Dark <= 0f)
                foreach (House h in House.All)
                {
                    if (h.Owned && (h.Bed.position - transform.position).sqrMagnitude < AtBed * AtBed) { house = h; bed = true; Offer = "Sleep and save"; }
                    else if (!h.Owned && (h.Outside.position - transform.position).sqrMagnitude < AtDoor * AtDoor) { house = h; Offer = $"Buy {h.Name} for {SaveGame.Rupees(h.Price)}"; }
                }
            At = _player.Current == PlayerSession.Mode.OnFoot && Dark <= 0f && !house ? Shop.At(transform.position) : null; if (At) Offer = At.Price > 0 ? $"{At.Sells}, {SaveGame.Rupees(At.Price)}" : At.Sells;
            if (At && At.Price == 0) { if (!GameState.MenuOpen && _controls.Talk.WasPressedThisFrame() && UI.DressShop.Instance) UI.DressShop.Instance.Show(At); return; }
            if (At && !GameState.MenuOpen && _controls.Talk.WasPressedThisFrame()) { if (At.Buy(_health)) { var (said, means) = At.Thanks; GetComponent<People.Talk>().Say(said, means); Say($"You have {SaveGame.Rupees(SaveGame.Current.Money)} left"); } else Say($"You have {SaveGame.Rupees(SaveGame.Current.Money)}, not enough"); return; }
            if (!house || GameState.MenuOpen || !_controls.Talk.WasPressedThisFrame()) return;
            if (bed) StartCoroutine(Sleep(house));
            else if (house.Buy()) Say($"{house.Name} is yours");
            else Say($"You have {SaveGame.Rupees(SaveGame.Current.Money)}, not enough");
        }

        /// <summary>Has his own vehicle standing in the yard of the house he is at, repaired, unless it is there already and whole.</summary>
        public void BringVehicleHome()
        {
            House home = Home(); if (!_own || !home) return; bool hurt = _own.TryGetComponent(out VehicleDamage damage) && damage.Health < VehicleDamage.Full; bool there = _own.gameObject.activeSelf && (_own.transform.position - home.Parking.position).sqrMagnitude < 30f * 30f && _own.transform.up.y > 0.8f; if (there && !hurt) return;
            _own.gameObject.SetActive(true); if (damage) damage.Repair(); _own.Refuel(); _own.Teleport(home.Parking.position, home.Parking.rotation);
        }

        IEnumerator Sleep(House house)
        {
            for (Dark = 0.01f; Dark < 1f; Dark = Mathf.Min(1f, Dark + Time.deltaTime * 1.4f)) yield return null;
            Say(SleepNow(house) ? "Saved" : "The game could not be saved: is the disk full?"); yield return new WaitForSeconds(0.8f);
            for (; Dark > 0f; Dark = Mathf.Max(0f, Dark - Time.deltaTime * 1.1f)) yield return null;
        }

        /// <summary>Heals, remembers the house and writes the save. False if it could not be written.</summary>
        public bool SleepNow(House house) { _health.Restore(); SaveGame.Current.Health = _health.Current; SaveGame.Current.Home = house.Name; BringVehicleHome(); if (Daylight.Instance) { Daylight.Instance.ToMorning(); SaveGame.Current.Hour = Daylight.Instance.Hour; } return SaveGame.Write(); }

        void Say(string notice) { Notice = notice; _noticeUntil = Time.time + NoticeFor; }
    }
}
