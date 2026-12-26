using UnityEngine;
using UnityEngine.InputSystem;

namespace Idukki.Rendering
{
    /// <summary>
    /// The game runs full screen at the display's own resolution. F11 switches between full screen and a window, and the choice is remembered.
    /// Set from code at start-up because Unity otherwise restores whatever window the previous version of the game left behind.
    /// </summary>
    public sealed class DisplayMode : MonoBehaviour
    {
        const string PrefKey = "Idukki.Windowed";
        const int WindowWidth = 1600, WindowHeight = 900;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-screen-fullscreen") >= 0) return;      // an explicit command-line choice wins (build checks)
            new GameObject("Display Mode").AddComponent<DisplayMode>().Apply(PlayerPrefs.GetInt(PrefKey, 0) == 1);
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.f11Key.wasPressedThisFrame) { bool windowed = Screen.fullScreenMode != FullScreenMode.Windowed; PlayerPrefs.SetInt(PrefKey, windowed ? 1 : 0); PlayerPrefs.Save(); Apply(windowed); }
        }

        void Apply(bool windowed)
        {
            if (windowed) Screen.SetResolution(WindowWidth, WindowHeight, FullScreenMode.Windowed);
            else { Resolution native = Screen.currentResolution; Screen.SetResolution(native.width, native.height, FullScreenMode.FullScreenWindow); }
        }
    }
}
