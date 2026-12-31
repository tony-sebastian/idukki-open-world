using System.Collections.Generic;
using Idukki.Controls;
using Idukki.Core;
using Idukki.Rendering;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Idukki.UI
{
    /// <summary>
    /// The pause menu and the settings behind it (UI/Menu/PauseMenu.uxml). Esc or the gear opens it and pauses the world; Settings
    /// has Graphics, Controls (keys the player can change) and Sound. Every change takes effect at once and is saved at once, so there
    /// is no Apply button. Each page can be shown from code (<see cref="Show"/>), which is how tests and build checks reach them.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class PauseMenu : MonoBehaviour
    {
        public enum Page { Closed, Pause, Graphics, Controls, Sound, ConfirmQuit, Credits }

        [SerializeField] TextAsset _creditsText; VisualElement _credits;
        public void Configure(TextAsset credits) => _creditsText = credits;

        public Page Current { get; private set; } = Page.Closed;
        /// <summary>The menu's root element, for tests.</summary>
        public VisualElement Root { get; private set; }
        /// <summary>Raised when the player presses any menu button: the hook for click sounds.</summary>
        public event System.Action Clicked;

        GameControls _controls; VisualElement _overlay, _corner, _pause, _settings, _quit, _facts; Label _fps, _status, _place;
        readonly Dictionary<Page, (Button tab, VisualElement page)> _tabs = new Dictionary<Page, (Button, VisualElement)>();
        readonly List<(Button button, int choice)> _quality = new List<(Button, int)>();
        readonly List<(GameControls.Entry entry, bool alternate, Button button)> _keys = new List<(GameControls.Entry, bool, Button)>();
        readonly List<(GameControls.Entry entry, Button button)> _pads = new List<(GameControls.Entry, Button)>();
        InputActionRebindingExtensions.RebindingOperation _listening; int _listenEndedFrame = -1; float _nextStatus; Page _settingsTab = Page.Graphics;

        void OnEnable()
        {
            _controls = GameControls.Instance; Root = GetComponent<UIDocument>().rootVisualElement; if (Root == null) return;
            Root.style.flexGrow = 1; Root.pickingMode = PickingMode.Ignore;
            Root.EnableInClassList("touch", TouchScreen.Asked);
            _overlay = Root.Q("overlay"); _corner = Root.Q("corner"); _pause = Root.Q("page-pause"); _settings = Root.Q("page-settings"); _quit = Root.Q("page-quit"); _credits = Root.Q("page-credits");
            _facts = Root.Q("level-facts"); Root.Q<Label>("version").text = "Development build " + Application.version; _fps = Root.Q<Label>("fps"); _status = Root.Q<Label>("quality-status"); _place = Root.Q<Label>("pause-place");

            Click("gear", () => Show(Page.Pause)); Click("resume", () => Show(Page.Closed)); Click("open-settings", () => Show(_settingsTab));
            Click("measure", () => { DevTools.CostProbe.Begin(new[] { (int)QualityLevels.Instance.Current }); Show(Page.Closed); }); Click("open-credits", () => Show(Page.Credits)); Click("credits-back", () => Show(Page.Pause)); BuildCredits(); Click("quit", () => Show(Page.ConfirmQuit)); Click("quit-no", () => Show(Page.Pause)); Click("quit-yes", Quit); Click("back", () => Show(Page.Pause));
            Tab(Page.Graphics, "graphics"); Tab(Page.Controls, "controls"); Tab(Page.Sound, "sound");

            // Graphics
            _quality.Clear(); _quality.Add((Root.Q<Button>("q-auto"), -1)); for (int i = 0; i < 5; i++) _quality.Add((Root.Q<Button>("q-" + i), i));
            foreach ((Button button, int choice) in _quality) { int c = choice; button.clicked += () => { Clicked?.Invoke(); if (QualityLevels.Instance) QualityLevels.Instance.Choose(c); RefreshGraphics(); }; }
            Switch("fullscreen", !DisplayMode.Windowed, on => { DisplayMode.SetWindowed(!on); ShowSize(); });
            Click("size-less", () => { DisplayMode.Step(-1); ShowSize(); }); Click("size-more", () => { DisplayMode.Step(1); ShowSize(); }); ShowSize();
            Switch("show-fps", GameSettings.ShowFps, on => GameSettings.ShowFps = on);

            Switch("malayalam", GameSettings.MalayalamLetters, on => GameSettings.MalayalamLetters = on);
            Switch("gore", GameSettings.Gore, on => GameSettings.Gore = on);
            Switch("vehicle-damage", GameSettings.VehicleDamage, on => GameSettings.VehicleDamage = on);

            // Controls
            Slide("mouse", "mouse-value", GameSettings.MouseSensitivity, v => GameSettings.MouseSensitivity = v, v => v.ToString("0.0"));
            Switch("invert-y", GameSettings.InvertLookY, on => GameSettings.InvertLookY = on);
            BuildKeyList(); Click("keys-reset", () => { _controls.ResetToDefaults(); RefreshKeys(); });

            // Sound (shown as 0 to 100)
            Slide("vol-master", "vol-master-value", GameSettings.MasterVolume * 100f, v => GameSettings.MasterVolume = v / 100f, Whole);
            Slide("vol-vehicles", "vol-vehicles-value", GameSettings.EffectsVolume * 100f, v => GameSettings.EffectsVolume = v / 100f, Whole);
            Slide("vol-nature", "vol-nature-value", GameSettings.NatureVolume * 100f, v => GameSettings.NatureVolume = v / 100f, Whole);
            Slide("vol-music", "vol-music-value", GameSettings.MusicVolume * 100f, v => GameSettings.MusicVolume = v / 100f, Whole);

            Present();
        }

        void OnDisable() { StopListening(); if (Current != Page.Closed) { Current = Page.Closed; ApplyPause(false); } }

        void ShowSize() { Root.Q<Label>("size").text = DisplayMode.Name; Root.Q<Button>("size-less").SetEnabled(DisplayMode.CanStep(-1)); Root.Q<Button>("size-more").SetEnabled(DisplayMode.CanStep(1)); }

        static string Whole(float v) => Mathf.RoundToInt(v).ToString();

        void Click(string name, System.Action action) { Root.Q<Button>(name).clicked += () => { Clicked?.Invoke(); action(); }; }

        void Tab(Page page, string name)
        {
            Button tab = Root.Q<Button>("tab-" + name); _tabs[page] = (tab, Root.Q("tabpage-" + name)); tab.clicked += () => { Clicked?.Invoke(); Show(page); };
        }

        void Switch(string name, bool value, System.Action<bool> changed)
        {
            Toggle t = Root.Q<Toggle>(name); t.SetValueWithoutNotify(value); t.RegisterValueChangedCallback(e => changed(e.newValue));
        }

        void Slide(string name, string valueName, float value, System.Action<float> changed, System.Func<float, string> text)
        {
            Slider s = Root.Q<Slider>(name); Label shown = Root.Q<Label>(valueName); s.SetValueWithoutNotify(value); shown.text = text(value);
            s.RegisterValueChangedCallback(e => { changed(e.newValue); shown.text = text(e.newValue); });
        }

        void BuildKeyList()
        {
            ScrollView list = Root.Q<ScrollView>("keys"); list.Clear(); _keys.Clear(); _pads.Clear(); ControlContext? group = null;
            foreach (GameControls.Entry entry in _controls.Rebindable)
            {
                if (group != entry.Context)
                {
                    group = entry.Context; var heading = new Label(group == ControlContext.Driving ? "At the wheel" : group == ControlContext.OnFoot ? "On foot" : "Anywhere");
                    heading.AddToClassList("keys__group"); list.Add(heading);
                }
                var row = new VisualElement(); row.AddToClassList("key-row");
                var label = new Label(entry.Label); label.AddToClassList("key-row__label"); row.Add(label);
                for (int slot = 0; slot < 2; slot++)
                {
                    bool alternate = slot == 1; GameControls.Entry e = entry;
                    var key = new Button(); key.AddToClassList("btn"); key.AddToClassList("key"); key.clicked += () => Listen(e, alternate, key);
                    row.Add(key); _keys.Add((entry, alternate, key));
                }
                var pad = new Button(); pad.AddToClassList("btn"); pad.AddToClassList("key"); pad.AddToClassList("key--pad"); GameControls.Entry mine = entry; pad.clicked += () => ListenPad(mine, pad); row.Add(pad); _pads.Add((entry, pad));
                list.Add(row);
            }
            RefreshKeys();
        }

        // Credits.txt (Tools/dev/make_credits.py): "# " starts a heading, every other line is one entry.
        void BuildCredits()
        {
            ScrollView list = Root.Q<ScrollView>("credits"); list.Clear(); if (!_creditsText) return;
            foreach (string line in _creditsText.text.Split('\n')) { string text = line.Trim(); if (text.Length == 0) continue; bool heading = text.StartsWith("# "); var l = new Label(heading ? text.Substring(2) : text); l.AddToClassList(heading ? "keys__group" : "credit"); list.Add(l); }
        }

        void RefreshKeys()
        {
            foreach ((GameControls.Entry entry, bool alternate, Button button) in _keys)
            {
                button.text = GameControls.KeyName(entry, alternate); button.RemoveFromClassList("key--listening");
                button.EnableInClassList("key--empty", GameControls.Path(entry, alternate).Length == 0);
            }
            foreach ((GameControls.Entry entry, Button button) in _pads) { bool fixedOne = entry.Pad < 0; button.text = fixedOne ? "Stick or trigger" : GameControls.PadName(entry); button.SetEnabled(!fixedOne); button.RemoveFromClassList("key--listening"); }
        }

        void Listen(GameControls.Entry entry, bool alternate, Button button)
        {
            if (_listening != null) return;
            Clicked?.Invoke(); button.text = "Press a key"; button.AddToClassList("key--listening");
            _listening = _controls.ListenForKey(entry, alternate, () => { _listening = null; _listenEndedFrame = Time.frameCount; RefreshKeys(); });
        }

        void ListenPad(GameControls.Entry entry, Button button)
        {
            if (_listening != null || entry.Pad < 0) return; Clicked?.Invoke(); if (Gamepad.current == null) { button.text = "No gamepad"; return; } button.text = "Press a button"; button.AddToClassList("key--listening");
            _listening = _controls.ListenForPad(entry, () => { _listening = null; _listenEndedFrame = Time.frameCount; RefreshKeys(); });
        }

        void StopListening() { if (_listening != null) { var op = _listening; _listening = null; op.Cancel(); } }

        void Update()
        {
            if (Root == null) return;
            if (_corner != null && Current == Page.Closed) _corner.style.display = WorldMap.Instance && WorldMap.Instance.Open ? DisplayStyle.None : DisplayStyle.Flex;
            if (WorldMap.Instance && (WorldMap.Instance.Open || Time.frameCount == WorldMap.ClosedOnFrame)) return;        // the map has the Esc key while it is open
            if (DressShop.Instance && (DressShop.Instance.Open || Time.frameCount == DressShop.ClosedOnFrame)) return;
            // Esc while a key is being chosen cancels that, and must not also close the page.
            if (_listening == null && Time.frameCount != _listenEndedFrame && _controls.Pause.WasPressedThisFrame()) Back();
            if (Time.unscaledTime < _nextStatus) return;
            _nextStatus = Time.unscaledTime + 0.5f; QualityLevels q = QualityLevels.Instance; string fps = q && q.Fps > 0f ? Mathf.RoundToInt(q.Fps) + " fps" : "";
            _fps.text = GameSettings.ShowFps && Current == Page.Closed ? fps : "";
            if (Current == Page.Graphics) RefreshGraphics();
        }

        /// <summary>One step back: a settings page or the quit question returns to the pause page, the pause page resumes, and from play it pauses.</summary>
        public void Back()
        {
            switch (Current)
            {
                case Page.Closed: Show(Page.Pause); break;
                case Page.Pause: Show(Page.Closed); break;
                default: Show(Page.Pause); break;
            }
        }

        /// <summary>Shows a page, or closes the menu with <see cref="Page.Closed"/>. Pauses the world while anything is open.</summary>
        public void Show(Page page)
        {
            if (Root == null || page == Current) return;
            Diagnostics.GameLog.Say("menu", "page " + page + " (was " + Current + ")");
            StopListening(); bool wasOpen = Current != Page.Closed; Current = page; bool open = page != Page.Closed;
            if (page == Page.Graphics || page == Page.Controls || page == Page.Sound) _settingsTab = page;
            if (open != wasOpen) ApplyPause(open);
            Present();
        }

        void ApplyPause(bool paused)
        {
            GameState.MenuOpen = paused; Time.timeScale = paused ? 0f : 1f; AudioListener.pause = paused;
            _controls.Paused = paused;
            if (paused) { UnityEngine.Cursor.lockState = CursorLockMode.None; UnityEngine.Cursor.visible = true; }
        }

        void Present()
        {
            bool open = Current != Page.Closed, settings = Current == Page.Graphics || Current == Page.Controls || Current == Page.Sound;
            _corner.style.display = open ? DisplayStyle.None : DisplayStyle.Flex;
            _overlay.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
            if (open) _overlay.schedule.Execute(() => _overlay.AddToClassList("overlay--shown")); else _overlay.RemoveFromClassList("overlay--shown");
            _pause.style.display = Current == Page.Pause ? DisplayStyle.Flex : DisplayStyle.None;
            _settings.style.display = settings ? DisplayStyle.Flex : DisplayStyle.None;
            _credits.style.display = Current == Page.Credits ? DisplayStyle.Flex : DisplayStyle.None;
            _quit.style.display = Current == Page.ConfirmQuit ? DisplayStyle.Flex : DisplayStyle.None;
            foreach (KeyValuePair<Page, (Button tab, VisualElement page)> t in _tabs)
            {
                bool on = t.Key == Current; t.Value.page.style.display = on ? DisplayStyle.Flex : DisplayStyle.None; t.Value.tab.EnableInClassList("tab--on", on);
            }
            switch (Current)
            {
                case Page.Pause: _place.text = InTheDistrict(NearestPlace()); Root.Q<Button>("resume").Focus(); break;
                case Page.Graphics: ShowSize(); Root.Q<Toggle>("fullscreen").SetValueWithoutNotify(!DisplayMode.Windowed); RefreshGraphics(); break;
                case Page.Controls: RefreshKeys(); break;
                case Page.ConfirmQuit: Root.Q<Button>("quit-no").Focus(); break;
            }
        }

        void RefreshGraphics()
        {
            QualityLevels q = QualityLevels.Instance; if (!q) { _status.text = ""; return; }
            int chosen = q.Automatic ? -1 : (int)q.Current;
            foreach ((Button button, int choice) in _quality) button.EnableInClassList("choice--on", choice == chosen);
            int rate = Mathf.RoundToInt(q.Fps); string fps = q.Fps <= 0f ? "measuring the frame rate" : rate == 1 ? "1 frame a second" : rate + " frames a second";
            (string name, string value)[] facts = QualityLevels.Describe(q.Current);
            if (_facts.childCount != facts.Length)
            {
                _facts.Clear();
                foreach ((string name, string _) in facts)
                {
                    var tile = new VisualElement(); tile.AddToClassList("fact"); var caption = new Label(name); caption.AddToClassList("fact__name"); var value = new Label(); value.AddToClassList("fact__value");
                    tile.Add(caption); tile.Add(value); _facts.Add(tile);
                }
            }
            for (int i = 0; i < facts.Length; i++) _facts[i].Q<Label>(className: "fact__value").text = facts[i].value;
            _status.text = q.Automatic ? "Auto is using " + QualityLevels.NameOf(q.Current) + " on this device: " + fps + ". It finds the highest level that runs smoothly."
                                       : QualityLevels.NameOf(q.Current) + ": " + fps + ". A lower level draws less grass, nearer shadows and a softer picture.";
        }

        // The game is about the whole district; the village is only where he happens to be.
        static string InTheDistrict(string place) => string.IsNullOrEmpty(place) ? "Kunnimanikkavu" : place;

        static string NearestPlace()
        {
            Camera cam = Camera.main; if (!cam) return "";
            string best = ""; float bestDistance = float.MaxValue;
            foreach (World.WorldPlace place in FindObjectsByType<World.WorldPlace>())
            {
                float d = (place.transform.position - cam.transform.position).sqrMagnitude; if (d < bestDistance) { bestDistance = d; best = place.DisplayName; }
            }
            return best;
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
