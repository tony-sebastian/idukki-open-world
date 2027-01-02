using System.Collections.Generic;
using System.IO;
using System.Linq;
using Idukki.Player;
using Idukki.UI;
using OpenWorld.Vehicles;
using OpenWorld.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Idukki.Editor.Build
{
    /// <summary>
    /// Pictures of the running game with everything that lies over it, as a long phone shows it: with <see cref="PlayHere"/> and the start options
    /// -idukki-hud -idukki-touch -idukki-phone. On foot, beside a vehicle, driving, and the large map. With -idukki-wet it has just rained; with -idukki-menu
    /// only the menu.
    /// They come to Builds/Previews/hud_*.png.
    /// </summary>
    public static class HudView
    {
        const int Wide = 2400;
        const int High = 1080;
        const float SettlesIn = 40f;

        static RenderTexture _picture;
        static float _next = SettlesIn;
        static readonly Queue<(string Name, System.Action Do)> Steps = new Queue<(string, System.Action)>();

        [InitializeOnLoadMethod]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-idukki-hud") < 0)
            {
                return;
            }

            EditorApplication.update += Look;
        }

        static void Look()
        {
            if (!EditorApplication.isPlaying || Time.realtimeSinceStartup < _next)
            {
                return;
            }

            if (!_picture)
            {
                Begin();
                return;
            }

            (string name, System.Action act) = Steps.Dequeue();
            if (name.Length > 0)
            {
                Keep(name);
            }

            act?.Invoke();
            _next = Time.realtimeSinceStartup + 25f;
            if (Steps.Count > 0)
            {
                return;
            }

            EditorApplication.update -= Look;
            Debug.Log("IDUKKI_HUD done");
        }

        static void Begin()
        {
            _picture = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Camera.main.targetTexture = _picture;
            foreach (UIDocument document in Object.FindObjectsByType<UIDocument>())
            {
                document.panelSettings.targetTexture = _picture;
            }

            foreach (UIDocument document in Object.FindObjectsByType<UIDocument>())
            {
                document.panelSettings.clearColor = false;
            }

            var player = Object.FindAnyObjectByType<PlayerSession>();
            VehicleController near = VehicleController
                .All.Where(v => v && !v.Occupied)
                .OrderBy(v => Vector3.Distance(v.transform.position, player.transform.position))
                .First();
            bool wet = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-idukki-wet") >= 0;
            if (wet)
            {
                Weather.Instance.Set(Weather.Kind.Downpour, true); // the ground is wet with it
                Weather.Instance.Set(Weather.Kind.Clear);
                Time.timeScale = 12f; // the clouds go; the road is still wet
            }

            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-idukki-menu") >= 0)
            {
                Menu();
                return;
            }

            BusStop stop = BusStop.All.OrderBy(b => Vector3.Distance(b.transform.position, player.transform.position)).First();
            RoadGraph road = RoadGraph.Instance;
            Vector3 middle = Enumerable
                .Range(0, road.Count)
                .Select(road.Point)
                .OrderBy(p => Vector3.Distance(p, stop.transform.position))
                .First();
            Steps.Enqueue(("", () => Time.timeScale = 1f));
            Steps.Enqueue(("", () => player.StandAt(middle, stop.transform.eulerAngles.y + 90f)));
            Steps.Enqueue(("hud_on_the_road", null));
            if (wet)
            {
                UnderAParkedOne(player, middle);
            }

            Steps.Enqueue(
                ("hud_on_foot", () =>
                    player.StandAt(near.transform.TransformPoint(new Vector3(1.6f, 0f, 0.4f)), near.transform.eulerAngles.y)
                )
            );
            Steps.Enqueue(("hud_beside_a_vehicle", () => player.GetInto(near)));
            Steps.Enqueue(("hud_driving", () => WorldMap.Instance.Show(true)));
            Steps.Enqueue(("hud_map", () => WorldMap.Instance.Show(false)));
            Menu();
            _next = Time.realtimeSinceStartup + 10f;
        }

        /// <summary>From the side and low: the ground under a parked auto has to be dry.</summary>
        static void UnderAParkedOne(PlayerSession player, Vector3 middle)
        {
            VehicleController parked = VehicleController
                .All.Where(v => v && v.name.Contains("Auto"))
                .OrderBy(v => Vector3.Distance(v.transform.position, middle))
                .First();
            Vector3 beside = parked.transform.TransformPoint(new Vector3(-4.5f, 0.3f, 0f));
            Steps.Enqueue(("", () => player.StandAt(beside, parked.transform.eulerAngles.y + 90f)));
            Steps.Enqueue(("", null));
            Steps.Enqueue(("hud_dry_under_it", null));
        }

        static void Menu()
        {
            var menu = Object.FindAnyObjectByType<PauseMenu>();
            Steps.Enqueue(("", () => menu.Show(PauseMenu.Page.Pause)));
            Steps.Enqueue(("hud_pause", () => menu.Show(PauseMenu.Page.Graphics)));
            Steps.Enqueue(("hud_graphics", () => menu.Show(PauseMenu.Page.Controls)));
            Steps.Enqueue(("hud_controls", () => Object.FindAnyObjectByType<TouchArranger>()?.Begin(menu)));
            Steps.Enqueue(("hud_arrange", null));
            _next = Time.realtimeSinceStartup + 10f;
        }

        static void Keep(string name)
        {
            var picture = new Texture2D(Wide, High, TextureFormat.RGB24, false);
            RenderTexture.active = _picture;
            picture.ReadPixels(new Rect(0f, 0f, Wide, High), 0, 0);
            RenderTexture.active = null;
            Directory.CreateDirectory("Builds/Previews");
            File.WriteAllBytes($"Builds/Previews/{name}.png", picture.EncodeToPNG());
            Debug.Log("IDUKKI_HUD " + name);
        }
    }
}
