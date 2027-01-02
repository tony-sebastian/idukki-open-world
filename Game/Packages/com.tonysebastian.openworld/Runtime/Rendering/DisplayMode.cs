using OpenWorld.Rules;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OpenWorld.Rendering
{
    /// <summary>
    /// The game runs full screen at the display's own resolution. F11 switches between full screen and a window, and the choice is remembered.
    /// Set from code at start-up because Unity otherwise restores whatever window the previous version of the game left behind.
    /// </summary>
    public sealed class DisplayMode : MonoBehaviour
    {
        const string PrefKey = ThisGame.Keys + "Windowed";
        const int WindowWidth = 1600;
        const int WindowHeight = 900;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-screen-fullscreen") >= 0)
            {
                return; // an explicit command-line choice wins (build checks)
            }

            new GameObject("Display Mode").AddComponent<DisplayMode>();
            Apply(PlayerPrefs.GetInt(PrefKey, 0) == 1);
        }

        public static bool Windowed => Screen.fullScreenMode == FullScreenMode.Windowed;

        /// <summary>Switches between a window and full screen at the display's own resolution, and remembers it.</summary>
        public static void SetWindowed(bool windowed)
        {
            PlayerPrefs.SetInt(PrefKey, windowed ? 1 : 0);
            PlayerPrefs.Save();
            Apply(windowed);
        }

        static void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.f11Key.wasPressedThisFrame)
            {
                SetWindowed(!Windowed);
            }
        }

        const string SizeKey = ThisGame.Keys + "Resolution";

        // The sizes this display offers, small to large, each once whatever its refresh rates.
        static System.Collections.Generic.List<Vector2Int> Sizes()
        {
            var all = new System.Collections.Generic.List<Vector2Int>();
            foreach (Resolution r in Screen.resolutions)
            {
                var s = new Vector2Int(r.width, r.height);
                if (r.width >= 1024 && r.height >= 720 && !all.Contains(s))
                {
                    all.Add(s);
                }
            }
            Vector2Int own = Own;
            if (!all.Contains(own))
            {
                all.Add(own);
            }

            all.Sort((a, b) => (a.x * a.y).CompareTo(b.x * b.y));
            return all;
        }

        static Vector2Int Own
        {
            get
            {
                Resolution r = Screen.currentResolution;
                return new Vector2Int(r.width, r.height);
            }
        }

        /// <summary>The size the game runs at: the player's choice, or the display's own.</summary>
        public static Vector2Int Size
        {
            get
            {
                if (Windowed)
                {
                    return new Vector2Int(Screen.width, Screen.height);
                }

                string[] p = PlayerPrefs.GetString(SizeKey, "").Split('x');
                return p.Length == 2 && int.TryParse(p[0], out int w) && int.TryParse(p[1], out int h) ? new Vector2Int(w, h) : Own;
            }
        }
        public static string Name =>
            $"{Size.x} x {Size.y}"
            + (
                Windowed ? "  (window)"
                : Size == Own ? "  (this display)"
                : ""
            );

        static int At(System.Collections.Generic.List<Vector2Int> sizes)
        {
            int best = 0;
            Vector2Int now = Size;
            for (int i = 0; i < sizes.Count; i++)
            {
                if (Mathf.Abs(sizes[i].x * sizes[i].y - now.x * now.y) < Mathf.Abs(sizes[best].x * sizes[best].y - now.x * now.y))
                {
                    best = i;
                }
            }

            return best;
        }

        public static bool CanStep(int by)
        {
            if (Windowed)
            {
                return false;
            }

            var s = Sizes();
            int i = At(s) + by;
            return i >= 0 && i < s.Count;
        }

        /// <summary>To the next larger or smaller size the display offers, at once, and remembered.</summary>
        public static void Step(int by)
        {
            if (!CanStep(by))
            {
                return;
            }

            var s = Sizes();
            Vector2Int to = s[At(s) + by];
            PlayerPrefs.SetString(SizeKey, to == Own ? "" : to.x + "x" + to.y);
            PlayerPrefs.Save();
            Screen.SetResolution(to.x, to.y, FullScreenMode.FullScreenWindow);
            OpenWorld.Core.GameLog.Note("screen", "the player chose the size " + to.x + "x" + to.y);
        }

        static void Apply(bool windowed)
        {
            if (windowed)
            {
                OpenWorld.Core.GameLog.Note("screen", "asking for a window of " + WindowWidth + "x" + WindowHeight);
                Screen.SetResolution(WindowWidth, WindowHeight, FullScreenMode.Windowed);
                return;
            }
            string[] p = PlayerPrefs.GetString(SizeKey, "").Split('x');
            Vector2Int to = p.Length == 2 && int.TryParse(p[0], out int w) && int.TryParse(p[1], out int h) ? new Vector2Int(w, h) : Own;
            Screen.SetResolution(to.x, to.y, FullScreenMode.FullScreenWindow);
            OpenWorld.Core.GameLog.Note(
                "screen",
                "asking for full screen at "
                    + to.x
                    + "x"
                    + to.y
                    + " (saved size '"
                    + PlayerPrefs.GetString(SizeKey, "")
                    + "', the display's own "
                    + Own.x
                    + "x"
                    + Own.y
                    + ")"
            );
        }
    }
}
