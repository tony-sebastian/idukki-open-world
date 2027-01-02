using System;
using System.Collections.Generic;
using Idukki.Controls;
using Idukki.Core;
using Idukki.DevTools;
using Idukki.Rendering;
using Idukki.Rules.Display;
using Idukki.World;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Idukki.UI
{
    /// <summary>
    /// The pause menu and the settings behind it (UI/Menu/PauseMenu.uxml). Esc or the gear opens it and pauses the world; Settings has Graphics, Controls and
    /// Sound (MenuParts). Every change takes effect at once and is saved at once, so there is no Apply button. Each page can be shown from code
    /// (<see cref="Show"/>), which is how tests and build checks reach them. On a phone what only a computer has is not there.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class PauseMenu : MonoBehaviour
    {
        const float StatusEvery = 0.5f;

        [NoAutoStaticsCleanup]
        static readonly Dictionary<Page, string> Pages = new Dictionary<Page, string>
        {
            { Page.Pause, "page-pause" },
            { Page.Graphics, "page-settings" },
            { Page.Controls, "page-settings" },
            { Page.Sound, "page-settings" },
            { Page.ConfirmQuit, "page-quit" },
            { Page.Credits, "page-credits" },
        };

        [NoAutoStaticsCleanup]
        static readonly Dictionary<Page, string> Tabs = new Dictionary<Page, string>
        {
            { Page.Graphics, "graphics" },
            { Page.Controls, "controls" },
            { Page.Sound, "sound" },
        };

        [SerializeField]
        TextAsset _creditsText;

        GameControls _controls;
        VisualElement _overlay;
        VisualElement _corner;
        Label _fps;
        MenuGraphics _graphics;
        MenuKeys _keys;
        Page _settingsTab = Page.Graphics;
        float _nextStatus;

        /// <summary>Raised when the player presses any menu button: the hook for click sounds.</summary>
        public event Action Clicked;

        public enum Page
        {
            Closed,
            Pause,
            Graphics,
            Controls,
            Sound,
            ConfirmQuit,
            Credits,
        }

        public Page Current { get; private set; } = Page.Closed;

        /// <summary>The menu's root element, for tests.</summary>
        public VisualElement Root { get; private set; }

        public void Configure(TextAsset credits) => _creditsText = credits;

        void OnEnable()
        {
            _controls = GameControls.Instance;
            Root = GetComponent<UIDocument>().rootVisualElement;
            if (Root == null)
            {
                return;
            }

            Root.style.flexGrow = 1;
            Root.pickingMode = PickingMode.Ignore;
            Root.EnableInClassList("touch", TouchScreen.Asked);
            _overlay = Root.Q("overlay");
            _corner = Root.Q("corner");
            _fps = Root.Q<Label>("fps");
            Root.Q<Label>("game").text = Rules.GameName.Title.ToUpperInvariant();
            Root.Q<Label>("version").text = "Development build " + Application.version;
            var form = new MenuForm(Root, Click);
            Ways(form);
            _graphics = new MenuGraphics(Root, form, () => Show(Page.Closed));
            _keys = new MenuKeys(Root.Q<ScrollView>("keys"), _controls, Click);
            form.Click("keys-reset", () =>
            {
                _controls.ResetToDefaults();
                _keys.Refresh();
            });
            form.Slide("mouse", GameSettings.MouseSensitivity, v => GameSettings.MouseSensitivity = v, "0.0");
            form.Switch("invert-y", GameSettings.InvertLookY, on => GameSettings.InvertLookY = on);
            form.Volume("vol-master", GameSettings.MasterVolume, v => GameSettings.MasterVolume = v);
            form.Volume("vol-vehicles", GameSettings.EffectsVolume, v => GameSettings.EffectsVolume = v);
            form.Volume("vol-nature", GameSettings.NatureVolume, v => GameSettings.NatureVolume = v);
            form.Volume("vol-music", GameSettings.MusicVolume, v => GameSettings.MusicVolume = v);
            MenuCredits.Fill(Root.Q<ScrollView>("credits"), _creditsText.text);
            Present();
        }

        void OnDisable()
        {
            _keys?.Stop();
            if (Current == Page.Closed)
            {
                return;
            }

            Current = Page.Closed;
            Pause(false);
        }

        void Click() => Clicked?.Invoke();

        void Ways(MenuForm form)
        {
            form.Click("gear", () => Show(Page.Pause));
            form.Click("resume", () => Show(Page.Closed));
            form.Click("open-settings", () => Show(_settingsTab));
            form.Click("open-credits", () => Show(Page.Credits));
            form.Click("credits-back", () => Show(Page.Pause));
            form.Click("back", () => Show(Page.Pause));
            form.Click("quit", () => Show(Page.ConfirmQuit));
            form.Click("quit-no", () => Show(Page.Pause));
            form.Click("quit-yes", Quit);
            foreach (KeyValuePair<Page, string> tab in Tabs)
            {
                form.Click("tab-" + tab.Value, () => Show(tab.Key));
            }
        }

        void Update()
        {
            if (Root == null)
            {
                return;
            }

            bool another = OtherScreens.HaveTheKeys;
            _corner.There(Current == Page.Closed && !another);
            if (another)
            {
                return;
            }

            if (!_keys.Busy && _controls.Pause.WasPressedThisFrame())
            {
                Back();
            }

            if (Time.unscaledTime < _nextStatus)
            {
                return;
            }

            _nextStatus = Time.unscaledTime + StatusEvery;
            bool shown = GameSettings.ShowFps && Current == Page.Closed;
            QualityLevels levels = QualityLevels.Instance;
            _fps.text = QualityWords.Recorded(RideRecorder.Now);
            _fps.text += shown ? QualityWords.Corner(levels.Fps, levels.Automatic, QualityLevels.NameOf(levels.Current)) : "";
            if (Current == Page.Graphics)
            {
                _graphics.Refresh();
            }
        }

        /// <summary>One step back: from the pause page to the game, from the game and from every other page to the pause page.</summary>
        public void Back()
        {
            Show(Current == Page.Pause ? Page.Closed : Page.Pause);
        }

        /// <summary>Shows a page, or closes the menu with <see cref="Page.Closed"/>. Pauses the world while anything is open.</summary>
        public void Show(Page page)
        {
            if (Root == null || page == Current)
            {
                return;
            }

            Diagnostics.GameLog.Say("menu", "page " + page + " (was " + Current + ")");
            _keys.Stop();
            Current = page;
            if (Tabs.ContainsKey(page))
            {
                _settingsTab = page;
            }

            Pause(page != Page.Closed);
            Present();
        }

        void Pause(bool paused)
        {
            GameState.MenuOpen = paused;
            Time.timeScale = paused ? 0f : 1f;
            AudioListener.pause = paused;
            _controls.Paused = paused;
            if (!paused)
            {
                return;
            }

            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;
        }

        void Present()
        {
            bool open = Current != Page.Closed;
            _overlay.There(open);
            _overlay.schedule.Execute(() => _overlay.EnableInClassList("overlay--shown", Current != Page.Closed));
            Pages.TryGetValue(Current, out string shown);
            foreach (string page in Pages.Values)
            {
                Root.Q(page).There(page == shown);
            }

            foreach (KeyValuePair<Page, string> tab in Tabs)
            {
                Root.Q("tabpage-" + tab.Value).There(tab.Key == Current);
                Root.Q("tab-" + tab.Value).EnableInClassList("tab--on", tab.Key == Current);
            }

            switch (Current)
            {
                case Page.Pause:
                    Root.Q<Label>("pause-place").text = WorldPlace.NameNear(Camera.main.transform.position);
                    Root.Q<Button>("resume").Focus();
                    break;
                case Page.Graphics:
                    _graphics.Begin();
                    break;
                case Page.Controls:
                    _keys.Refresh();
                    break;
                case Page.ConfirmQuit:
                    Root.Q<Button>("quit-no").Focus();
                    break;
            }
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
