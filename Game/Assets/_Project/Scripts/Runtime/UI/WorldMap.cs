using System.Collections.Generic;
using Idukki.Controls;
using Idukki.Core;
using Idukki.Player;
using Idukki.Vehicles;
using Idukki.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Idukki.UI
{
    /// <summary>
    /// The large map (M): the whole world with the names of its places, roads and rivers, the player, his houses and his vehicle. Drag to move, wheel
    /// to zoom, click to mark a spot; the way there by road is then drawn here and on the small map. The game waits while it is open.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class WorldMap : MonoBehaviour
    {
        const float ZoomMost = 3f, WheelStep = 1.18f, Reached = 25f, OffTheWay = 60f;

        [SerializeField] Texture2D _picture;
        [SerializeField] Vector2 _size;

        public static WorldMap Instance { get; private set; }
        public bool Open { get; private set; }
        /// <summary>The spot the player has marked, and the way to it.</summary>
        public static Vector3? Goal { get; private set; }
        public static readonly List<Vector3> Way = new List<Vector3>();
        /// <summary>Goes up each time the way changes, so that whoever draws it knows.</summary>
        public static int WayVersion { get; private set; }

        public static int ClosedOnFrame { get; private set; } = -1;

        public VisualElement Root { get; private set; }
        VisualElement _map, _window, _sheet, _image, _marks, _arrow; RouteLine _line; Label _title, _money, _scaleText, _help; VisualElement _scaleLine; GameControls _controls; Vector2 _centre; float _zoom = 0.3f; bool _dragging; Vector2 _pressedAt, _last; float _check;
        readonly List<(VisualElement mark, Vector2 at, float from)> _all = new List<(VisualElement, Vector2, float)>();

        public void Configure(Texture2D picture, Vector2 size) { _picture = picture; _size = size; }

        void Awake() { Instance = this; if (WorldStreamer.Instance) MapProjection.Corner = WorldStreamer.Instance.Corner; _controls = GameControls.Instance; Goal = null; Way.Clear(); WayVersion++; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void OnEnable()
        {
            Root = GetComponent<UIDocument>().rootVisualElement; if (Root == null) return; Root.style.flexGrow = 1; Root.pickingMode = PickingMode.Ignore;
            _map = Root.Q("map"); _window = Root.Q("window"); _sheet = Root.Q("sheet"); _image = Root.Q("picture"); _marks = Root.Q("marks"); _title = Root.Q<Label>("title"); _money = Root.Q<Label>("money"); _scaleLine = Root.Q("scale-line"); _scaleText = Root.Q<Label>("scale-text"); _help = Root.Q<Label>("help");
            _image.style.width = _size.x; _image.style.height = _size.y; if (_picture) _image.style.backgroundImage = new StyleBackground(_picture);
            _line = new RouteLine(); _marks.parent.Insert(1, _line); _window.RegisterCallback<GeometryChangedEvent>(_ => { if (Open) Refresh(); });
            _window.RegisterCallback<WheelEvent>(e => { Zoom(e.delta.y > 0f ? 1f / WheelStep : WheelStep, e.localMousePosition); e.StopPropagation(); });
            _window.RegisterCallback<PointerDownEvent>(e => { _dragging = true; _pressedAt = _last = e.localPosition; _window.CapturePointer(e.pointerId); });
            _window.RegisterCallback<PointerMoveEvent>(e => { if (!_dragging) return; Vector2 now = e.localPosition; _centre -= (now - _last) / _zoom; _last = now; Refresh(); });
            _window.RegisterCallback<PointerUpEvent>(e => { if (!_dragging) return; _dragging = false; _window.ReleasePointer(e.pointerId); if (((Vector2)e.localPosition - _pressedAt).magnitude < 6f) Mark(OnGround(e.localPosition)); });
            Show(false);
        }

        void Update()
        {
            if (Root == null) return; bool menu = GameState.MenuOpen && !Open;
            if (!menu && _controls.Map.WasPressedThisFrame()) { Show(!Open); return; }
            if (Open && _controls.Pause.WasPressedThisFrame()) { Show(false); return; }
            if (Open)
            {
                Keyboard k = Keyboard.current; Gamepad g = Gamepad.current; Vector2 push = g != null ? new Vector2(g.leftStick.x.ReadValue(), -g.leftStick.y.ReadValue()) : Vector2.zero;
                if (k != null) { if (k.aKey.isPressed || k.leftArrowKey.isPressed) push.x -= 1f; if (k.dKey.isPressed || k.rightArrowKey.isPressed) push.x += 1f; if (k.wKey.isPressed || k.upArrowKey.isPressed) push.y -= 1f; if (k.sKey.isPressed || k.downArrowKey.isPressed) push.y += 1f; }
                float grow = (k != null && (k.equalsKey.isPressed || k.numpadPlusKey.isPressed) ? 1f : 0f) - (k != null && (k.minusKey.isPressed || k.numpadMinusKey.isPressed) ? 1f : 0f) + (g != null ? g.rightStick.y.ReadValue() : 0f);
                if (push.sqrMagnitude > 0.02f) { _centre += push * (900f / _zoom * Time.unscaledDeltaTime); Refresh(); } if (Mathf.Abs(grow) > 0.1f) Zoom(Mathf.Pow(3f, grow * Time.unscaledDeltaTime), _window.layout.size * 0.5f);
            }
            else Follow();
        }

        // Keeps the way up to date as he goes: dropped once there, worked out again if he leaves it.
        void Follow()
        {
            if (Goal == null || (_check -= Time.deltaTime) > 0f || !PlayerSession.Instance) return; _check = 1f; Vector3 me = PlayerSession.Instance.transform.position, left = Goal.Value - me; left.y = 0f;
            if (left.magnitude < Reached) { Unmark(); return; }
            int near = -1; float best = OffTheWay * OffTheWay; for (int i = 0; i < Way.Count; i++) { float d = (Way[i] - me).sqrMagnitude; if (d < best) { best = d; near = i; } }
            if (near > 6) { Way.RemoveRange(0, near); WayVersion++; } else if (near < 0) FindWay();
        }

        /// <summary>Opens or closes the map. The world stands still while it is open.</summary>
        public void Show(bool open)
        {
            bool was = Open; Open = open; if (was && !open) ClosedOnFrame = Time.frameCount; _map.style.display = open ? DisplayStyle.Flex : DisplayStyle.None; if (open == was) return;
            GameState.MenuOpen = open; Time.timeScale = open ? 0f : 1f; AudioListener.pause = open; _controls.Paused = open; if (!open) return;
            string key(string label) { foreach (GameControls.Entry e in _controls.Rebindable) if (e.Label == label) return GameControls.KeyName(e, false); return ""; }
            _help.text = $"Drag to move    Wheel to zoom    Click to mark a spot    {key("Map")} to close"; _money.text = SaveGame.Rupees(SaveGame.Current.Money); if (PlayerSession.Instance) _centre = MapProjection.ToMap(PlayerSession.Instance.transform.position, _size);
            BuildMarks(); _map.schedule.Execute(() => { Fit(); Refresh(); }).StartingIn(0);
        }

        /// <summary>Marks a spot and works out the way to it; the same spot again takes the mark away.</summary>
        public void Mark(Vector3 at)
        {
            if (Goal != null && (Goal.Value - at).magnitude < 14f / _zoom) { Unmark(); if (Open) { BuildMarks(); Refresh(); } return; }
            Goal = at; FindWay(); if (Open) { BuildMarks(); Refresh(); }
        }

        /// <summary>Takes the mark off the map.</summary>
        public void Clear() { if (Goal != null) Unmark(); if (Open) { BuildMarks(); Refresh(); } }

        void Unmark() { Goal = null; Way.Clear(); WayVersion++; }

        void FindWay() { Way.Clear(); if (Goal != null && RoadGraph.Instance && PlayerSession.Instance) Route.Find(RoadGraph.Instance, PlayerSession.Instance.transform.position, Goal.Value, Way); WayVersion++; }

        Vector3 OnGround(Vector2 inWindow) { Vector2 m = _centre + (inWindow - _window.layout.size * 0.5f) / _zoom; return MapProjection.ToWorld(m, _size); }
        Vector2 InWindow(Vector2 onMap) => (onMap - _centre) * _zoom + _window.layout.size * 0.5f;
        float ZoomLeast => Mathf.Max(0.02f, Mathf.Max(_window.layout.width / _size.x, _window.layout.height / _size.y));       // the sheet always fills the window

        void Fit() => _zoom = Mathf.Clamp(_zoom, ZoomLeast, ZoomMost);

        void Zoom(float by, Vector2 about)
        {
            Vector2 under = _centre + (about - _window.layout.size * 0.5f) / _zoom; _zoom = Mathf.Clamp(_zoom * by, ZoomLeast, ZoomMost); _centre = under - (about - _window.layout.size * 0.5f) / _zoom; Refresh();
        }

        void BuildMarks()
        {
            _marks.Clear(); _all.Clear();
            void Add(string css, string dot, string name, Vector3 at, float fromZoom)
            {
                var m = new VisualElement { pickingMode = PickingMode.Ignore }; m.AddToClassList("mark"); m.AddToClassList("mark--" + css); if (dot != null) { var d = new VisualElement { pickingMode = PickingMode.Ignore }; d.AddToClassList("dot"); d.AddToClassList("dot--" + dot); m.Add(d); }
                if (name != null) { var l = new Label(name) { pickingMode = PickingMode.Ignore }; l.AddToClassList("mark__name"); m.Add(l); } _marks.Add(m); _all.Add((m, MapProjection.ToMap(at, _size), fromZoom));
            }
            // The houses first: their names are never left out, so the others give way to them.
            foreach (House h in House.All) Add("spot", h.Owned ? "home" : "sale", h.Name, h.transform.position, 0f);
            var names = FindFirstObjectByType<MapNames>();
            if (names) foreach (MapNames.Entry e in names.Entries) if (e.What == MapNames.Kind.Important) Add("important", "important", e.Name, new Vector3(e.At.x, 0f, e.At.y), e.Weight); else if (e.What != MapNames.Kind.Hidden) Add(e.What == MapNames.Kind.Place ? "place" : e.What == MapNames.Kind.Road ? "road" : e.What == MapNames.Kind.Water ? "water" : "note", e.What == MapNames.Kind.Place ? "place" : null, e.Name, new Vector3(e.At.x, 0f, e.At.y), e.Weight);
            PlayerSession player = PlayerSession.Instance; if (player) { VehicleController car = player.FirstVehicle; if (car && car.gameObject.activeSelf && player.Vehicle != car) Add("spot", "car", null, car.transform.position, 0f); }
            if (Goal != null) Add("spot", "goal", null, Goal.Value, 0f);
            if (player) { var m = new VisualElement { pickingMode = PickingMode.Ignore }; m.AddToClassList("mark"); _arrow = new MapArrow(); _arrow.AddToClassList("mark__arrow"); _arrow.style.rotate = new Rotate(MapProjection.Heading(player.transform.forward)); m.Add(_arrow); _marks.Add(m); _all.Add((m, MapProjection.ToMap(player.transform.position, _size), 0f)); }
        }

        void Refresh()
        {
            Vector2 window = _window.layout.size; if (float.IsNaN(window.x) || window.x < 1f) return; Fit(); Vector2 half = window * 0.5f / _zoom; _centre = new Vector2(Mathf.Clamp(_centre.x, Mathf.Min(half.x, _size.x * 0.5f), Mathf.Max(_size.x - half.x, _size.x * 0.5f)), Mathf.Clamp(_centre.y, Mathf.Min(half.y, _size.y * 0.5f), Mathf.Max(_size.y - half.y, _size.y * 0.5f)));
            Vector2 corner = InWindow(Vector2.zero); _sheet.style.translate = new Translate(corner.x, corner.y); _sheet.style.scale = new Scale(new Vector3(_zoom, _zoom, 1f));
            // Names give way to one another: the more important first, and one that would lie on another is left out until there is room.
            var taken = new List<Rect>();
            foreach ((VisualElement mark, Vector2 at, float from) in _all)
            {
                Vector2 p = InWindow(at); bool shown = _zoom >= from && p.x > -200f && p.y > -60f && p.x < window.x + 200f && p.y < window.y + 60f; var label = mark.Q<Label>();
                if (shown && label != null) { float wide = Mathf.Min(300f, label.text.Length * (mark.ClassListContains("mark--place") || mark.ClassListContains("mark--important") ? 15f : 9.5f)) * 0.5f; var room = new Rect(p.x - wide, p.y - 14f, wide * 2f, 50f); bool clash = taken.Exists(r => r.Overlaps(room)); if (clash && mark.ClassListContains("mark--spot")) clash = false; bool important = mark.ClassListContains("mark--important"); if (important) label.style.display = clash ? DisplayStyle.None : DisplayStyle.Flex; if (clash) shown = important; else taken.Add(room); }
                mark.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None; mark.style.left = p.x; mark.style.top = p.y;
            }
            var way = new List<Vector2>(); foreach (Vector3 w in Way) way.Add(InWindow(MapProjection.ToMap(w, _size))); _line.style.width = window.x; _line.style.height = window.y; _line.Show(way, 5f);
            float metres = 100f; foreach (float m in new[] { 100f, 200f, 500f, 1000f, 2000f, 5000f }) if (m * _zoom < 260f) metres = m; _scaleLine.style.width = metres * _zoom; _scaleText.text = metres >= 1000f ? $"{metres / 1000f:0} km" : $"{metres:0} m";
        }
    }
}
