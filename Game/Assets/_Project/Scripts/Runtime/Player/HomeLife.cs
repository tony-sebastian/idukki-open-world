using System.Collections;
using System.Linq;
using Idukki.Controls;
using Idukki.Core;
using Idukki.World;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>
    /// The player and his houses. The game begins in the house he last slept in: the door opens and he walks out onto the veranda. At his bed he
    /// can sleep, which heals him and saves the game; at the door of a house that is for sale he can buy it.
    /// </summary>
    [RequireComponent(typeof(PlayerSession), typeof(PlayerWalker))]
    public sealed class HomeLife : MonoBehaviour
    {
        const float AtBed = 1.7f, AtDoor = 3f, NoticeFor = 4f;

        PlayerSession _player; PlayerWalker _walker; PlayerHealth _health; GameControls _controls; float _noticeUntil;

        /// <summary>What can be done here, for the HUD ("Sleep and save"); empty if nothing.</summary>
        public string Offer { get; private set; } = "";
        /// <summary>What has just happened ("Saved"); empty after a few seconds.</summary>
        public string Notice { get; private set; } = "";
        /// <summary>1 while the screen is dark, asleep.</summary>
        public float Dark { get; private set; }

        void Awake() { _player = GetComponent<PlayerSession>(); _walker = GetComponent<PlayerWalker>(); _health = GetComponent<PlayerHealth>(); _controls = GameControls.Instance; }

        void Start()
        {
            House home = Home(); if (!home) return;
            _health.Set(SaveGame.Current.Health); ComeOutOf(home);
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
            if (!house || GameState.MenuOpen || !_controls.Talk.WasPressedThisFrame()) return;
            if (bed) StartCoroutine(Sleep(house));
            else if (house.Buy()) Say($"{house.Name} is yours");
            else Say($"You have {SaveGame.Rupees(SaveGame.Current.Money)}, not enough");
        }

        IEnumerator Sleep(House house)
        {
            for (Dark = 0.01f; Dark < 1f; Dark = Mathf.Min(1f, Dark + Time.deltaTime * 1.4f)) yield return null;
            Say(SleepNow(house) ? "Saved" : "The game could not be saved: is the disk full?"); yield return new WaitForSeconds(0.8f);
            for (; Dark > 0f; Dark = Mathf.Max(0f, Dark - Time.deltaTime * 1.1f)) yield return null;
        }

        /// <summary>Heals, remembers the house and writes the save. False if it could not be written.</summary>
        public bool SleepNow(House house) { _health.Restore(); SaveGame.Current.Health = _health.Current; SaveGame.Current.Home = house.Name; return SaveGame.Write(); }

        void Say(string notice) { Notice = notice; _noticeUntil = Time.time + NoticeFor; }
    }
}
