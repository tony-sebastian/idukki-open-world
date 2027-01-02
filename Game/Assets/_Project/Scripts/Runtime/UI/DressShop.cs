using Idukki.Core;
using Idukki.Player;
using Idukki.Rules.Home;
using Idukki.Rules.Saves;
using Idukki.World;
using OpenWorld.Cameras;
using OpenWorld.Controls;
using OpenWorld.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Idukki.UI
{
    /// <summary>
    /// Buying clothes at a textile shop: he is seen from in front, a click tries something on, and what he buys he wears. The world goes on meanwhile. What
    /// is said is a rule (Rules/Home/ClothesWords).
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed partial class DressShop : MonoBehaviour
    {
        VisualElement _screen;
        ClothesList _list;
        Label _money;
        Label _note;
        Button _buy;
        Wardrobe _clothes;
        OnFootCamera _view;
        PlayerSession _player;
        bool _dragging;

        [AutoStaticsCleanup]
        public static DressShop Instance { get; private set; }

        [AutoStaticsCleanup]
        public static int ClosedOnFrame { get; private set; } = -1;

        public bool Open { get; private set; }

        public VisualElement Root { get; private set; }

        /// <summary>Opens at a shop, or, with null, closes: he keeps on what he owns.</summary>
        public void Show(Shop shop)
        {
            bool open = shop;
            if (Root == null || open == Open || !Find())
            {
                return;
            }

            Open = open;
            GameState.MenuOpen = open;
            GameControls.Instance.Paused = open;
            _screen.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
            _screen.pickingMode = open ? PickingMode.Position : PickingMode.Ignore;
            _dragging = false;
            if (_view)
            {
                _view.FromInFront = open;
            }

            if (open)
            {
                Enter(shop);
            }
            else
            {
                Leave();
            }
        }

        void Awake()
        {
            Instance = this;
            HomeLife.TriesClothes += Show;
        }

        void OnDestroy()
        {
            HomeLife.TriesClothes -= Show;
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
            _screen = Root.Q("dress");
            _screen.style.display = DisplayStyle.None;
            _list = new ClothesList(Root.Q<ScrollView>("dress-list"));
            _money = Root.Q<Label>("dress-money");
            _note = Root.Q<Label>("dress-note");
            _buy = Root.Q<Button>("dress-buy");
            _buy.clicked += Buy;
            Root.Q<Button>("dress-close").clicked += () => Show(null);
            _screen.RegisterCallback<PointerDownEvent>(e => _dragging = e.target == _screen);
            _screen.RegisterCallback<PointerUpEvent>(_ => _dragging = false);
            _screen.RegisterCallback<PointerMoveEvent>(e => TurnHim(e.deltaPosition.x));
        }

        void Update()
        {
            if (!Open)
            {
                return;
            }

            bool leaves = !_player || _player.Current != PlayerSession.Mode.OnFoot;
            if (leaves || GameControls.Instance.Pause.WasPressedThisFrame())
            {
                Show(null);
            }
        }

        static Vector3 Level(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.01f ? v.normalized : Vector3.forward;
        }

        // Him, what he has to wear, and the camera that looks at him.
        bool Find()
        {
            _player = PlayerSession.Instance;
            _clothes = _player ? _player.GetComponent<Wardrobe>() : null;
            _view = Camera.main ? Camera.main.GetComponent<OnFootCamera>() : null;
            return _clothes && _clothes.All.Length > 0;
        }

        void Enter(Shop shop)
        {
            _player.transform.rotation = Quaternion.LookRotation(Level(shop.Stand.position - shop.Keeper.position));
            if (_view)
            {
                _view.TurnRound = 14f;
            }

            _list.Fill(_clothes, TryOn);
            _note.text = ClothesWords.HowTo;
            Refresh();
        }

        void Leave()
        {
            ClosedOnFrame = Time.frameCount;
            _clothes.Show(_clothes.Mine());
        }

        void TurnHim(float by)
        {
            if (_dragging && _view)
            {
                _view.TurnRound += by * 0.4f;
            }
        }

        void TryOn(int piece)
        {
            _clothes.Show(piece);
            Refresh();
        }

        void Refresh()
        {
            int mine = _clothes.Mine();
            _money.text = ClothesWords.Purse(Rupees.Written(SaveGame.Current.Money));
            _list.Refresh(_clothes, mine);
            _buy.text = ClothesWords.OnTheButton(_clothes.Owns(_clothes.On));
            _buy.SetEnabled(_clothes.On != mine);
        }

        void Buy()
        {
            bool bought = !_clothes.Owns(_clothes.On);
            if (!_clothes.Wear(_clothes.On))
            {
                _note.text = ClothesWords.NotEnough;
                return;
            }

            _note.text = ClothesWords.AfterIt(bought);
            Refresh();
        }
    }
}
