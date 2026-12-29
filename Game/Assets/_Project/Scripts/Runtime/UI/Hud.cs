using Idukki.Core;
using Idukki.Player;
using Idukki.Vehicles;
using Idukki.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace Idukki.UI
{
    /// <summary>
    /// The driving HUD (UI/Hud/Hud.uxml): a minimap that turns with the view, the player's health, the nearest place and height above
    /// sea level, and the vehicle's speed, gear and revs. Only transforms and a few texts change per frame, so it costs almost nothing.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class Hud : MonoBehaviour
    {
        const float WindowRadius = 147f;              // inside the 300 px ring (Hud.uss)
        const float NearMetres = 120f, FarMetres = 300f, FarAtKmh = 90f;   // ground the map shows from centre to rim: more at speed

        [SerializeField] PlayerSession _player;
        [SerializeField] PlayerHealth _health;
        [SerializeField] Texture2D _map;
        [SerializeField] Vector2 _worldSize;
        [SerializeField] float _seaLevel;

        public VisualElement Root { get; private set; }
        public Texture2D Map => _map;

        VehicleController _damageOf; VehicleDamage _damage; VisualElement _engine, _engineFill; Label _engineText;
        VisualElement _police; int _policeShown;
        VisualElement _hud, _rotor, _zoom, _image, _arrow, _healthBar, _healthFill, _revs, _revsFill, _hurt, _down, _dash; Label _north, _place, _speed, _gear, _prompt, _said, _means; VisualElement _subtitle; People.Talk _talk; int _offered; string _saidShown = ""; bool _promptShown;
        readonly System.Collections.Generic.List<VisualElement> _pieces = new System.Collections.Generic.List<VisualElement>(); int _tilesShown = -1; RouteLine _way; VisualElement _goal; int _wayShown = -1; PlayerWalker _walker; VisualElement _breath, _breathFill; HomeLife _home; FareWork _work; string _homeOffer; Label _notice; VisualElement _sleep; WorldPlace[] _places; Texture2D _vignette; float _metres = NearMetres, _flash, _nextPlace; int _shownSpeed = -1, _shownGear = int.MinValue; string _nearest = "";

        public void Configure(PlayerSession player, PlayerHealth health, Texture2D map, Vector2 worldSize, float seaLevel)
        {
            _player = player; _health = health; _map = map; _worldSize = worldSize; _seaLevel = seaLevel;
        }

        void OnEnable()
        {
            Root = GetComponent<UIDocument>().rootVisualElement; if (Root == null) return;
            Root.style.flexGrow = 1; Root.pickingMode = PickingMode.Ignore;
            _hud = Root.Q("hud"); _rotor = Root.Q("map-rotor"); _zoom = Root.Q("map-zoom"); _image = Root.Q("map-image"); _arrow = Root.Q("map-arrow");
            _healthFill = Root.Q("health-fill"); _healthBar = _healthFill.parent; _revsFill = Root.Q("revs-fill"); _revs = _revsFill.parent; _hurt = Root.Q("hurt"); _down = Root.Q("down"); _dash = Root.Q("dash");
            _notice = Root.Q<Label>("notice"); _sleep = Root.Q("sleep"); _north = Root.Q<Label>("north"); _place = Root.Q<Label>("place"); _speed = Root.Q<Label>("speed"); _gear = Root.Q<Label>("gear"); _prompt = Root.Q<Label>("prompt"); _subtitle = Root.Q<VisualElement>("subtitle"); _said = Root.Q<Label>("said"); _means = Root.Q<Label>("means");

            if (WorldStreamer.Instance) MapProjection.Corner = WorldStreamer.Instance.Corner;
            // The map is laid out at one pixel per metre and scaled by the zoom element, so nothing is laid out again while driving.
            _image.style.width = _worldSize.x; _image.style.height = _worldSize.y; if (_map) _image.style.backgroundImage = new StyleBackground(_map);
            _places = FindObjectsByType<WorldPlace>(FindObjectsSortMode.None);
            foreach (WorldPlace place in _places)
            {
                Vector2 at = MapProjection.ToMap(place.transform.position, _worldSize); var dot = new VisualElement { pickingMode = PickingMode.Ignore };
                dot.AddToClassList("place-dot"); dot.style.left = at.x; dot.style.top = at.y; _image.Add(dot);
            }
            _way = new RouteLine(); _way.style.width = _worldSize.x; _way.style.height = _worldSize.y; _image.Add(_way); _goal = new VisualElement { pickingMode = PickingMode.Ignore }; _goal.AddToClassList("goal-dot"); _image.Add(_goal);
            _vignette = MakeVignette(); _hurt.style.backgroundImage = new StyleBackground(_vignette);
            if (_health) _health.Damaged += OnDamaged;
        }

        void OnDisable() { if (_health) _health.Damaged -= OnDamaged; if (_vignette) Destroy(_vignette); }

        void OnDamaged(float amount) => _flash = Mathf.Clamp01(_flash + 0.35f + amount / 60f);

        void LateUpdate()
        {
            if (Root == null) return;
            _hud.style.display = GameState.MenuOpen ? DisplayStyle.None : DisplayStyle.Flex; if (GameState.MenuOpen) return;
            Camera cam = Camera.main; VehicleController _vehicle = _player ? _player.Vehicle : null;       // null on foot
            Transform subject = _vehicle ? _vehicle.transform : _player ? _player.transform : cam ? cam.transform : null; if (!subject || !cam) return;
            float dt = Time.unscaledDeltaTime, kmh = _vehicle ? _vehicle.SpeedKmh : 0f;

            // What the player can do right now, with the key that does it.
            bool canGetIn = _player && _player.CanGetIn, canRight = !canGetIn && _player && _player.CanRight; if (_player && !_talk) _talk = _player.GetComponent<People.Talk>();
            int offer = (canRight ? 4 : 0) + (canGetIn ? 1 : 0) + (_talk && _talk.Near && !_talk.Speaking && !_talk.AtCounter ? 2 : 0);
            if (offer != _offered)
            {
                _offered = offer; _prompt.style.display = offer != 0 ? DisplayStyle.Flex : DisplayStyle.None; var controls = Controls.GameControls.Instance;
                string Key(UnityEngine.InputSystem.InputAction action) => Controls.GameControls.KeyName(System.Linq.Enumerable.First(controls.Rebindable, e => e.Action == action), false);
                string getIn = Key(controls.EnterExit) + "   Get in", speak = Key(controls.Talk) + "   Talk";
                _prompt.text = offer >= 4 ? Key(controls.EnterExit) + "   Push it back onto its wheels" : offer == 3 ? getIn + "          " + speak : offer == 2 ? speak : getIn;
            }
            // At home: sleep, buy; and what came of it.
            if (_player && !_home) { _home = _player.GetComponent<HomeLife>(); _work = _player.GetComponent<FareWork>(); }
            if (_home)
            {
                bool forWork = _work && _work.Offer.Length > 0; string can = forWork ? _work.Offer : _home.Offer, news = _home.Notice.Length == 0 && _work ? _work.Notice : _home.Notice;
                if (can != _homeOffer && offer == 0) { _homeOffer = can; _prompt.style.display = _homeOffer.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None; var c = Controls.GameControls.Instance; _prompt.text = Controls.GameControls.KeyName(System.Linq.Enumerable.First(c.Rebindable, e => e.Action == (forWork ? c.Work : c.Talk)), false) + "   " + _homeOffer; }
                if (offer != 0) _homeOffer = null;
                if (news != _notice.text) { _notice.text = news; _notice.style.display = news.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None; }
                _sleep.style.opacity = _home.Dark; _sleep.style.display = _home.Dark > 0f ? DisplayStyle.Flex : DisplayStyle.None;
            }
            // What somebody has just said: their words, and what they mean.
            string said = _talk && _talk.Speaking ? _talk.Said : "";
            if (said != _saidShown) { _saidShown = said; _subtitle.style.display = said.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None; string script = GameSettings.MalayalamLetters ? Malayalam.Of(said) : null; _said.EnableInClassList("hud__said--malayalam", script != null); _said.text = script ?? said; _means.text = _talk ? _talk.Means : ""; }

            // Each square that is loaded lays its own, finer piece of map over the sheet.
            if (_tilesShown != WorldTile.Version)
            {
                _tilesShown = WorldTile.Version; foreach (VisualElement old in _pieces) old.RemoveFromHierarchy(); _pieces.Clear();
                foreach (WorldTile tile in WorldTile.Loaded)
                {
                    if (!tile.Map) continue; Vector2 top = MapProjection.ToMap(new Vector3(tile.Corner.x, 0f, tile.Corner.y + tile.Size), _worldSize); var piece = new VisualElement { pickingMode = PickingMode.Ignore }; piece.style.position = Position.Absolute; piece.style.left = top.x; piece.style.top = top.y; piece.style.width = tile.Size; piece.style.height = tile.Size;
                    piece.style.backgroundImage = new StyleBackground(tile.Map); _image.Insert(0, piece); _pieces.Add(piece);
                }
            }
            // Minimap: the view's heading is up; the arrow shows which way the vehicle points within it.
            float viewHeading = MapProjection.Heading(cam.transform.forward), heading = MapProjection.Heading(subject.forward);
            _metres = Mathf.Lerp(_metres, Mathf.Lerp(NearMetres, FarMetres, Mathf.Clamp01(kmh / FarAtKmh)), 1f - Mathf.Exp(-1.5f * dt));
            float scale = WindowRadius / _metres; Vector2 at = MapProjection.ToMap(subject.position, _worldSize);
            _rotor.style.rotate = new Rotate(-viewHeading); _zoom.style.scale = new Scale(new Vector3(scale, scale, 1f)); _image.style.translate = new Translate(-at.x, -at.y);
            _arrow.style.rotate = new Rotate(heading - viewHeading);
            Vector2 n = MapProjection.OnRim(0f, viewHeading, 150f); _north.style.left = 150f + n.x - 15f; _north.style.top = 150f + n.y - 15f;

            if (_wayShown != WorldMap.WayVersion)
            {
                _wayShown = WorldMap.WayVersion; var line = new System.Collections.Generic.List<Vector2>(); foreach (Vector3 w in WorldMap.Way) line.Add(MapProjection.ToMap(w, _worldSize)); _way.Show(line, 6f);
                _goal.style.display = WorldMap.Goal != null ? DisplayStyle.Flex : DisplayStyle.None; if (WorldMap.Goal is { } goal) { Vector2 g = MapProjection.ToMap(goal, _worldSize); _goal.style.left = g.x; _goal.style.top = g.y; }
            }

            // Health
            if (_player) { if (!_walker) { _walker = _player.GetComponent<PlayerWalker>(); _breath = Root.Q("breath"); _breathFill = Root.Q("breath-fill"); } bool gasping = _walker && _walker.Breath < 0.995f; _breath.style.display = gasping ? DisplayStyle.Flex : DisplayStyle.None; if (gasping) _breathFill.style.width = Length.Percent(_walker.Breath * 100f); }
            if (_health)
            {
                float f = _health.Fraction; _healthFill.style.width = Length.Percent(f * 100f);
                _healthBar.EnableInClassList("health--low", f < 0.3f); _healthBar.EnableInClassList("health--hurt", f >= 0.3f && f < 0.6f);
                _flash = Mathf.Max(0f, _flash - dt * 1.6f); _hurt.style.opacity = Mathf.Max(_flash, Mathf.Clamp01((0.3f - f) / 0.3f) * 0.42f);
                _down.style.display = _health.IsDown ? DisplayStyle.Flex : DisplayStyle.None;
            }

            // The police: how badly they want him, and how near they are to giving up.
            var law = Law.Instance; int level = law ? law.Level : 0; _police ??= Root.Q("police"); if (level != _policeShown) { _policeShown = level; _police.style.display = level > 0 ? DisplayStyle.Flex : DisplayStyle.None; for (int i = 0; i < 3; i++) _police.Q("lamp-" + i).EnableInClassList("lamp--on", i < level); }
            if (level > 0) { _police.Q<Label>("police-text").text = law.InSight ? "Police: they see you" : "Police: looking for you"; _police.Q("police-fill").style.width = Length.Percent((1f - law.Forgotten) * 100f); _police.EnableInClassList("police--seen", law.InSight && Time.unscaledTime % 0.8f < 0.4f); }

            // Vehicle
            _dash.style.display = _vehicle ? DisplayStyle.Flex : DisplayStyle.None;
            if (_vehicle)
            {
                int speed = Mathf.RoundToInt(kmh); if (speed != _shownSpeed) { _shownSpeed = speed; _speed.text = speed.ToString(); }
                if (_vehicle.Gear != _shownGear) { _shownGear = _vehicle.Gear; _gear.text = _shownGear < 0 ? "R" : _shownGear.ToString(); }
                float revs = Mathf.InverseLerp(0f, _vehicle.Spec.GovernedRpm, _vehicle.EngineRpm); _revsFill.style.width = Length.Percent(revs * 100f);
                // What crashes have done to it: shown once there is something to show.
                if (_damageOf != _vehicle) { _damageOf = _vehicle; _damage = _vehicle.GetComponent<VehicleDamage>(); _engine ??= Root.Q("engine"); _engineFill ??= Root.Q("engine-fill"); _engineText ??= Root.Q<Label>("engine-text"); }
                float whole = _damage && GameSettings.VehicleDamage ? _damage.Health : VehicleDamage.Full; bool hurt = whole < VehicleDamage.Full - 0.5f; _engine.style.display = hurt ? DisplayStyle.Flex : DisplayStyle.None;
                if (hurt)
                {
                    bool burns = _damage.OnFire || _damage.Wrecked, fails = whole < VehicleDamage.Fails; _engineFill.style.width = Length.Percent(whole); _engine.EnableInClassList("engine--bad", fails || burns); _engine.EnableInClassList("engine--worn", !fails && whole < VehicleDamage.Smokes);
                    string state = _damage.Wrecked ? "Wrecked" : burns ? "On fire: get out" : fails ? "Engine failing" : whole < VehicleDamage.Smokes ? "Engine smoking" : "Damaged"; if (_engineText.text != state) _engineText.text = state;
                }
                _revs.EnableInClassList("revs--high", _vehicle.EngineRpm > _vehicle.Spec.ShiftUpRpm + 300f);
            }

            // Place and height, twice a second
            if (Time.unscaledTime >= _nextPlace)
            {
                _nextPlace = Time.unscaledTime + 0.5f; float best = float.MaxValue;
                foreach (WorldPlace p in _places) { float d = (p.transform.position - subject.position).sqrMagnitude; if (d < best) { best = d; _nearest = p.DisplayName; } }
                string height = Mathf.RoundToInt(subject.position.y + _seaLevel) + " m"; string clock = World.Daylight.Instance ? "  \u00b7  " + World.Daylight.Instance.Clock : ""; _place.text = (_nearest.Length > 0 ? _nearest + "  \u00b7  " + height : height) + clock;
            }
        }

        // A soft dark-edged frame: clear in the middle, opaque at the corners. Tinted red by the stylesheet.
        static Texture2D MakeVignette()
        {
            const int n = 96; var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave }; var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f, r = Mathf.Sqrt(u * u + v * v) / 1.25f;
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, r)) * 255f));
                }
            tex.SetPixels32(px); tex.Apply(); return tex;
        }
    }
}
