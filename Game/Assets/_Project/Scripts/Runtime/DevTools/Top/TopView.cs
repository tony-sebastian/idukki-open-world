using Idukki.Core;
using Idukki.Diagnostics;
using Idukki.Rules.Diagnostics;
using Idukki.Rules.Display;
using Idukki.Rules.Touch;
using Idukki.UI;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Idukki.DevTools
{
    /// <summary>
    /// The view from above while he plays (the owner, 2027-01-01): a window he can slide, pull larger and close, with what the game draws at this moment and
    /// what it leaves out. Opened in Settings > Graphics only; while it is open the ride is recorded too, and every second says what was seen from above. On a
    /// computer the pointer is free while Alt is held. Costs nothing while closed.
    /// </summary>
    public sealed partial class TopView : MonoBehaviour
    {
        const string Kept = "Idukki.TopView";
        const float Every = 0.1f;
        const int EverythingEvery = 5;
        const int SaysEvery = 10;

        readonly FingersTaken _fingers = new FingersTaken();
        readonly TopWatch _watch = new TopWatch();
        readonly TopShare _share = new TopShare();
        FloatingWindow _place;
        TopEye _eye;
        TopTrees _trees;
        TopWindow _window;
        VisualElement _root;
        bool _records;
        float _next;
        int _looks;

        /// <summary>The one that is open, or null.</summary>
        [AutoStaticsCleanup]
        public static TopView Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-idukki-top") >= 0)
            {
                Show(true);
            }
        }

        public static void Show(bool open)
        {
            if (open == (bool)Instance)
            {
                return;
            }

            if (!open)
            {
                Destroy(Instance.gameObject);
                return;
            }

            var go = new GameObject("View from above");
            go.SetActive(false);
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = FindAnyObjectByType<Hud>().GetComponent<UIDocument>().panelSettings;
            document.sortingOrder = 4; // over the buttons of a phone, under the menus
            go.AddComponent<TopView>();
            go.SetActive(true);
        }

        void OnEnable()
        {
            Instance = this;
            _place = FloatingWindow.Read(PlayerPrefs.GetString(Kept, ""));
            _eye = new TopEye();
            _trees = new TopTrees();
            _window = new TopWindow(_place, _eye.Picture, _trees.Picture, () => Show(false));
            _root = GetComponent<UIDocument>().rootVisualElement;
            _root.pickingMode = PickingMode.Ignore;
            _root.style.flexGrow = 1f;
            _root.Add(_window);
            _records = !RideRecorder.Instance;
            RideRecorder.Begin(false);
            GameLog.Always("top", "the view from above is open");
        }

        void OnDisable()
        {
            PlayerPrefs.SetString(Kept, _place.Write());
            GameState.PointerFree = false;
            GameLog.Always("top", "the view from above is closed");
            if (_records && RideRecorder.Instance)
            {
                GameLog.Always("top", "recording saved: " + RideRecorder.Instance.Stop());
            }

            _eye.Destroy();
            _trees.Destroy();
            Instance = null;
        }

        void LateUpdate()
        {
            GameState.PointerFree = Keyboard.current != null && Keyboard.current.altKey.isPressed;
            _window.Lie(_root.contentRect.size);
            _eye.Rest();
            Camera his = Camera.main;
            if (!his || (_next -= Time.unscaledDeltaTime) > 0f)
            {
                return;
            }

            _next = Every;
            Look(his);
        }

        void Look(Camera his)
        {
            Vector2 left = Way(his, 0f);
            Vector2 ahead = Way(his, 0.5f);
            var north = new Vector2(ahead.x, -ahead.y);
            float half = Vector2.Dot(left, ahead);
            _eye.Mix(north, half); // of what was drawn since the last look
            _eye.Draw(his, _place.Across, _looks % EverythingEvery == 0);
            _trees.Draw(his, _place.Across);
            _window.Say(left, Way(his, 1f), ahead, Numbers(), _share.Outside);
            _watch.Look(his.transform.eulerAngles.y, _trees.Changed, _trees.Came);
            if (++_looks % SaysEvery != 0)
            {
                return;
            }

            GameLog.Always("top", _watch.Say(_trees.Counted, _place.Across, _share.Outside));
            _share.Ask(_eye.Drawn, north, half);
        }

        string Numbers()
        {
            string line = "";
            foreach (TopTrees.Now now in new[] { TopTrees.Now.Whole, TopTrees.Now.Simpler, TopTrees.Now.Flat })
            {
                string colour = ColorUtility.ToHtmlStringRGB(TopTrees.Colours[(int)now]);
                line += $"<color=#{colour}>{now} {_trees.Counted[(int)now]}</color>  ";
            }

            return line;
        }

        // Which way over the ground a place in the middle of his picture lies, from its left edge (0) to its right (1). Down in the window is south.
        static Vector2 Way(Camera his, float across)
        {
            Vector3 way = his.ViewportPointToRay(new Vector3(across, 0.5f)).direction;
            return new Vector2(way.x, -way.z).normalized;
        }

        /// <summary>Whether this finger works the window, and not the game. Places in shares of the screen's height, from the lower left corner.</summary>
        public static bool Takes(int finger, float right, float up) =>
            Instance && Instance._fingers.Takes(finger, Instance._place.Holds(right, 1f - up));

        /// <summary>The game has asked about all fingers that are down.</summary>
        public static void FingersDone()
        {
            if (Instance)
            {
                Instance._fingers.Done();
            }
        }
    }
}
