using System.Collections.Generic;
using Idukki.Cameras;
using Idukki.Controls;
using Idukki.Core;
using Idukki.Player;
using Idukki.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace Idukki.UI
{
    /// <summary>Buying clothes at a textile shop: he is seen from in front, a click tries something on, and what he buys he wears. The world goes on meanwhile.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class DressShop : MonoBehaviour
    {
        public static DressShop Instance { get; private set; }
        public static int ClosedOnFrame { get; private set; } = -1;
        public bool Open { get; private set; }
        public VisualElement Root { get; private set; }

        VisualElement _screen; ScrollView _list; Label _money, _note; Button _buy; readonly List<VisualElement> _rows = new List<VisualElement>(); Wardrobe _clothes; OnFootCamera _view; PlayerSession _player; float _dragged; bool _dragging;

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        void OnEnable()
        {
            Root = GetComponent<UIDocument>().rootVisualElement; if (Root == null) return; Root.style.flexGrow = 1; Root.pickingMode = PickingMode.Ignore; _screen = Root.Q("dress"); _list = Root.Q<ScrollView>("dress-list"); _money = Root.Q<Label>("dress-money"); _note = Root.Q<Label>("dress-note"); _buy = Root.Q<Button>("dress-buy");
            _buy.clicked += Buy; Root.Q<Button>("dress-close").clicked += () => Show(null); _screen.style.display = DisplayStyle.None;
            _screen.RegisterCallback<PointerDownEvent>(e => { if (e.target == _screen) _dragging = true; }); _screen.RegisterCallback<PointerUpEvent>(_ => _dragging = false); _screen.RegisterCallback<PointerMoveEvent>(e => { if (_dragging && _view) _view.TurnRound += e.deltaPosition.x * 0.4f; });
        }

        /// <summary>Opens at a shop, or, with null, closes: he keeps on what he owns.</summary>
        public void Show(Shop shop)
        {
            bool open = shop; if (Root == null || open == Open) return; _player = PlayerSession.Instance; if (!_player) return; _clothes = _player.GetComponent<Wardrobe>(); if (!_clothes || _clothes.All.Length == 0) return; _view = Camera.main ? Camera.main.GetComponent<OnFootCamera>() : null;
            Open = open; GameState.MenuOpen = open; GameControls.Instance.Paused = open; _screen.style.display = open ? DisplayStyle.Flex : DisplayStyle.None; _screen.pickingMode = open ? PickingMode.Position : PickingMode.Ignore; _dragging = false;
            if (open) { _player.transform.rotation = Quaternion.LookRotation(Flat(shop.Stand.position - shop.Keeper.position)); if (_view) { _view.FromInFront = true; _view.TurnRound = 14f; } List(); _note.text = "Click to try it on. Drag beside him to turn him."; }
            else { ClosedOnFrame = Time.frameCount; _clothes.Show(_clothes.Mine()); if (_view) _view.FromInFront = false; }
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 0.01f ? v.normalized : Vector3.forward; }

        void Update() { if (Open && (GameControls.Instance.Pause.WasPressedThisFrame() || !_player || _player.Current != PlayerSession.Mode.OnFoot)) Show(null); }

        void List()
        {
            _list.Clear(); _rows.Clear();
            for (int i = 0; i < _clothes.All.Length; i++)
            {
                int mine = i; var row = new Button(() => { _clothes.Show(mine); Refresh(); }); row.AddToClassList("dress__row"); var name = new Label(_clothes.All[i].Name) { pickingMode = PickingMode.Ignore }; name.AddToClassList("dress__name"); var price = new Label { pickingMode = PickingMode.Ignore, name = "price" }; price.AddToClassList("dress__price"); row.Add(name); row.Add(price); _list.Add(row); _rows.Add(row);
            }
            Refresh();
        }

        void Refresh()
        {
            int on = _clothes.On, mine = _clothes.Mine(); _money.text = "You have " + SaveGame.Rupees(SaveGame.Current.Money);
            for (int i = 0; i < _rows.Count; i++) { _rows[i].EnableInClassList("dress__row--on", i == on); _rows[i].Q<Label>("price").text = i == mine ? "Wearing" : _clothes.Owns(i) ? "Yours" : SaveGame.Rupees(_clothes.All[i].Price); }
            _buy.text = _clothes.Owns(on) ? "Wear" : "Buy and wear"; _buy.SetEnabled(on != mine);
        }

        void Buy()
        {
            bool bought = !_clothes.Owns(_clothes.On); if (!_clothes.Wear(_clothes.On)) { _note.text = "You have not enough money for this."; return; } _note.text = bought ? "It is yours." : "You are wearing it."; Refresh();
        }
    }
}
