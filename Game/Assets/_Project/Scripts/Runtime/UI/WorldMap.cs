using System.Collections.Generic;
using System.Linq;
using Idukki.Core;
using Idukki.Player;
using Idukki.Rules.Saves;
using OpenWorld.Controls;
using OpenWorld.Core;
using OpenWorld.Rules.Display;
using OpenWorld.World;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Idukki.UI
{
    /// <summary>
    /// The large map (M): the whole world with the names of its places, roads and rivers, the player, his houses and his vehicle. Drag to move, wheel or two
    /// fingers to zoom, a short press to mark a spot; the way there by road is then drawn here and on the small map, and a button takes him there at once. The
    /// game waits while it is open.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed partial class WorldMap : MonoBehaviour
    {
        const float ZoomAtFirst = 0.3f;
        const float SameSpot = 14f; // points: a press so near to the mark takes it away
        const float LooksEvery = 1f;

        [SerializeField]
        Texture2D _picture;

        [SerializeField]
        Vector2 _size;

        VisualElement _map;
        VisualElement _window;
        VisualElement _ground;
        VisualElement _scaleLine;
        RouteLine _line;
        Label _money;
        Label _scaleText;
        Label _help;
        Button _teleport;
        GameControls _controls;
        MapSheet _sheet;
        MapMarks _marks;
        MapHands _hands;
        float _check;

        [AutoStaticsCleanup]
        public static WorldMap Instance { get; private set; }

        /// <summary>The spot the player has marked, and the way to it.</summary>
        public static Vector3? Goal => MarkedSpot.Goal;

        public static List<Vector3> Way => MarkedSpot.Way;

        [AutoStaticsCleanup]
        public static int ClosedOnFrame { get; private set; } = -1;

        public bool Open { get; private set; }

        public VisualElement Root { get; private set; }

        public void Configure(Texture2D picture, Vector2 size)
        {
            _picture = picture;
            _size = size;
        }

        void Awake()
        {
            Instance = this;
            if (WorldStreamer.Instance)
            {
                MapProjection.Corner = WorldStreamer.Instance.Corner;
            }

            _controls = GameControls.Instance;
            MarkedSpot.Clear();
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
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
            Root.EnableInClassList("touch", TouchScreen.Asked);
            _map = Root.Q("map");
            _window = Root.Q("window");
            _ground = Root.Q("sheet");
            _money = Root.Q<Label>("money");
            _scaleLine = Root.Q("scale-line");
            _scaleText = Root.Q<Label>("scale-text");
            _help = Root.Q<Label>("help");
            _teleport = Root.Q<Button>("teleport");
            _teleport.clicked += Travel;
            Root.Q<Button>("map-close").clicked += () => Show(false);
            VisualElement picture = Root.Q("picture");
            picture.style.width = _size.x;
            picture.style.height = _size.y;
            if (_picture)
            {
                picture.style.backgroundImage = new StyleBackground(_picture);
            }

            VisualElement marks = Root.Q("marks");
            _line = new RouteLine();
            _window.Insert(_window.IndexOf(marks), _line);
            _sheet = new MapSheet(_size.ToRule(), ZoomAtFirst);
            _marks = new MapMarks(marks, _size);
            _hands = new MapHands(_window, _sheet, Refresh, at =>
                Mark(MapProjection.ToWorld(_sheet.ToSheet(at.ToRule()).ToEngine(), _size))
            );
            _window.RegisterCallback<GeometryChangedEvent>(_ => Refresh());
            _map.There(false);
        }

        void Update()
        {
            if (Root == null)
            {
                return;
            }

            if (Open)
            {
                if (_controls.Map.WasPressedThisFrame() || _controls.Pause.WasPressedThisFrame())
                {
                    Show(false);
                }
                else
                {
                    _hands.Step(Time.unscaledDeltaTime);
                }

                return;
            }

            if (!GameState.MenuOpen && _controls.Map.WasPressedThisFrame())
            {
                Show(true);
            }

            _check -= Time.deltaTime;
            if (_check > 0f || !PlayerSession.Instance)
            {
                return;
            }

            _check = LooksEvery;
            MarkedSpot.Follow(PlayerSession.Instance.transform.position);
        }

        /// <summary>Opens or closes the map. The world stands still while it is open.</summary>
        public void Show(bool open)
        {
            if (open == Open)
            {
                return;
            }

            Open = open;
            _map.There(open);
            GameState.MenuOpen = open;
            Time.timeScale = open ? 0f : 1f;
            AudioListener.pause = open;
            _controls.Paused = open;
            if (open)
            {
                Begin();
                return;
            }

            ClosedOnFrame = Time.frameCount;
            _hands.LetGo();
        }

        void Begin()
        {
            PlayerSession player = PlayerSession.Instance;
            string key = GameControls.KeyName(_controls.Rebindable.First(e => e.Action == _controls.Map), false);
            _help.text = MapHelp.Words(key, TouchScreen.Asked);
            _money.text = Rupees.Written(SaveGame.Current.Money);
            _sheet.Show(MapProjection.ToMap(player.transform.position, _size).ToRule());
            _marks.Build(player);
            _map.schedule.Execute(Refresh).StartingIn(0);
        }

        /// <summary>Marks a spot and works out the way to it; the same spot again takes the mark away.</summary>
        public void Mark(Vector3 at)
        {
            bool same = Goal is { } goal && (goal - at).magnitude < SameSpot / _sheet.Zoom;
            if (same)
            {
                MarkedSpot.Clear();
            }
            else
            {
                MarkedSpot.Mark(at, PlayerSession.Instance.transform.position);
            }

            Anew();
        }

        /// <summary>Takes him to the marked spot at once.</summary>
        public static void Travel()
        {
            if (Goal is { } goal)
            {
                MapTravel.Make().Go(goal);
            }
        }

        /// <summary>Takes the mark off the map.</summary>
        public void Clear()
        {
            MarkedSpot.Clear();
            Anew();
        }

        void Anew()
        {
            if (!Open)
            {
                return;
            }

            _marks.Build(PlayerSession.Instance);
            Refresh();
        }

        // The button to go there stands at the marked spot, and only there.
        void LayTheButton(Vector2 window)
        {
            bool there = false;
            if (Goal is { } goal && MapTravel.Can(goal))
            {
                System.Numerics.Vector2 mark = _sheet.ToWindow(MapProjection.ToMap(goal, _size).ToRule());
                there = BesideAMark.IsSeen(mark, window.ToRule());
                Vector2 size = new Vector2(_teleport.resolvedStyle.width, _teleport.resolvedStyle.height);
                Vector2 at = BesideAMark.Place(mark, size.ToRule(), window.ToRule()).ToEngine();
                _teleport.style.left = _window.layout.x + at.x;
                _teleport.style.top = _window.layout.y + at.y;
            }

            _teleport.style.visibility = there ? Visibility.Visible : Visibility.Hidden; // not taken out: then its size would not be known
        }

        void Refresh()
        {
            Vector2 window = _window.layout.size;
            if (!Open || !(window.x >= 1f))
            {
                return; // (not laid out yet: no number at all)
            }

            _sheet.Fit(window.ToRule());
            Vector2 corner = _sheet.ToWindow(System.Numerics.Vector2.Zero).ToEngine();
            _ground.style.translate = new Translate(corner.x, corner.y);
            _ground.style.scale = new Scale(new Vector3(_sheet.Zoom, _sheet.Zoom, 1f));
            _marks.Lay(_sheet);
            LayTheButton(window);
            _line.style.width = window.x;
            _line.style.height = window.y;
            _line.Show(Way.Select(p => _sheet.ToWindow(MapProjection.ToMap(p, _size).ToRule()).ToEngine()), 5f);
            float metres = MapScale.Metres(_sheet.Zoom);
            _scaleLine.style.width = metres * _sheet.Zoom;
            _scaleText.text = MapScale.Words(metres);
        }
    }
}
