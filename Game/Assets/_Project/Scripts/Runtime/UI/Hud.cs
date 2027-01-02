using Idukki.Life;
using Idukki.Player;
using OpenWorld.Core;
using OpenWorld.Player;
using OpenWorld.Vehicles;
using OpenWorld.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace Idukki.UI
{
    /// <summary>
    /// What lies over the picture while he plays (UI/Hud/Hud.uxml): the small map, how he is, the vehicle's panel, the police, what he can do here, and
    /// what is said. Each is a part of its own (HudParts); this makes them and lets them step. On a phone everything lies where no thumb covers it.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class Hud : MonoBehaviour
    {
        [SerializeField]
        PlayerSession _player;

        [SerializeField]
        PlayerHealth _health;

        [SerializeField]
        Texture2D _map;

        [SerializeField]
        Vector2 _worldSize;

        [SerializeField]
        float _seaLevel;

        VisualElement _hud;
        HudMap _round;
        HudBody _body;
        HudDash _dash;
        HudPolice _police;
        HudOffers _offers;
        HudSubtitle _subtitle;
        HudPlace _place;

        public VisualElement Root { get; private set; }

        public Texture2D Map => _map;

        public void Configure(PlayerSession player, PlayerHealth health, Texture2D map, Vector2 worldSize, float seaLevel)
        {
            _player = player;
            _health = health;
            _map = map;
            _worldSize = worldSize;
            _seaLevel = seaLevel;
        }

        void OnEnable()
        {
            Root = GetComponent<UIDocument>().rootVisualElement;
            if (Root == null)
            {
                return;
            }

            Root.style.flexGrow = 1;
            Root.pickingMode = PickingMode.Ignore;
            _hud = Root.Q("hud");
            _hud.EnableInClassList("hud--touch", TouchScreen.Asked);
            if (WorldStreamer.Instance)
            {
                MapProjection.Corner = WorldStreamer.Instance.Corner;
            }

            WorldPlace[] places = FindObjectsByType<WorldPlace>();
            _round = new HudMap(Root, _map, _worldSize, places);
            _body = new HudBody(Root, _health, _player.GetComponent<PlayerWalker>());
            _dash = new HudDash(Root);
            _police = new HudPolice(Root);
            _offers = new HudOffers(Root, _player, TouchScreen.Asked);
            _subtitle = new HudSubtitle(Root, _player.GetComponent<Player.Talk>());
            _place = new HudPlace(Root, places, _seaLevel);
        }

        void OnDisable()
        {
            _body?.Forget();
            _body = null;
        }

        void LateUpdate()
        {
            if (_body == null)
            {
                return;
            }

            _hud.There(!GameState.MenuOpen);
            Camera view = Camera.main;
            if (GameState.MenuOpen || !view)
            {
                return;
            }

            VehicleController vehicle = _player.Vehicle; // null on foot
            Transform subject = vehicle ? vehicle.transform : _player.transform;
            float dt = Time.unscaledDeltaTime;
            _round.Step(view.transform, subject, vehicle ? vehicle.SpeedKmh : 0f, dt);
            _body.Step(dt);
            _dash.Step(vehicle);
            _police.Step(Law.Instance);
            _offers.Step();
            _subtitle.Step();
            _place.Step(subject.position);
        }
    }
}
