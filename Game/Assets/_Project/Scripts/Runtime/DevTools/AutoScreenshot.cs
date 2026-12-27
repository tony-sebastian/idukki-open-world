using System;
using System.Collections;
using System.IO;
using Idukki.Cameras;
using UnityEngine;

namespace Idukki.DevTools
{
    /// <summary>
    /// Build verification: start the game with  -idukki-shot &lt;folder&gt;  and it saves one screenshot per camera view into that folder, then quits.
    /// This is how a build is checked on a machine with nobody at the keyboard (see docs/BUILD.md). It does nothing without the argument.
    /// </summary>
    public sealed class AutoScreenshot : MonoBehaviour
    {
        const int SettleFrames = 45;       // lets the vehicle drop onto its suspension and textures finish streaming
        string _folder;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            string[] args = Environment.GetCommandLineArgs(); int i = Array.IndexOf(args, "-idukki-shot");
            if (i < 0 || i + 1 >= args.Length) return;
            new GameObject("Auto Screenshot").AddComponent<AutoScreenshot>()._folder = args[i + 1];
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(_folder); var cam = FindFirstObjectByType<FollowCamera>();
            // He starts in his house: a picture of that, then into the jeep on the road.
            while (World.WorldStreamer.Instance && !World.WorldStreamer.Instance.Ready) yield return null; for (int f = 0; f < 4 * SettleFrames; f++) yield return null; yield return new WaitForEndOfFrame();
            var first = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(_folder, "start.png"), first.EncodeToPNG()); Destroy(first); var he = Player.PlayerSession.Instance; GameObject road = GameObject.Find("Road Start");
            if (he && he.FirstVehicle && road) { he.GetInto(he.FirstVehicle); he.FirstVehicle.Teleport(road.transform.position, road.transform.rotation); }
            foreach (FollowCamera.View view in Enum.GetValues(typeof(FollowCamera.View)))
            {
                if (cam) cam.SetView(view);
                for (int f = 0; f < SettleFrames; f++) yield return null;
                yield return new WaitForEndOfFrame();
                var tex = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(_folder, "player_" + view.ToString().ToLowerInvariant() + ".png"), tex.EncodeToPNG()); Destroy(tex);
            }
            // The birds: the nearest one in the sky through a long lens, and the same patch of sky as the eye sees it.
            var sky = Nature.BirdLife.Instance;
            if (sky && cam)
            {
                for (int f = 0; f < 40; f++) yield return null;         // let a party set off
                Transform nearest = null; float best = float.MaxValue; Camera lens = cam.GetComponent<Camera>();
                foreach ((string kind, Transform body, Transform left, Transform right) in sky.Birds()) { float d = Vector3.Distance(body.position, lens.transform.position); if (d < best) { best = d; nearest = body; } }
                if (nearest)
                {
                    cam.enabled = false; float fov = lens.fieldOfView; lens.transform.position += Vector3.up * 4.5f;        // out through the roof: the last view was from the driver's seat
                    foreach ((string file, float angle) in new[] { ("player_bird.png", Mathf.Clamp(Mathf.Atan(2.2f / Mathf.Max(5f, best)) * Mathf.Rad2Deg * 2f, 1.2f, 30f)), ("player_sky.png", 50f) })
                    {
                        lens.fieldOfView = angle; lens.transform.LookAt(nearest.position); yield return null; lens.transform.LookAt(nearest.position);
                        yield return new WaitForEndOfFrame();
                        var shot = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(_folder, file), shot.EncodeToPNG()); Destroy(shot);
                    }
                    lens.fieldOfView = fov; cam.enabled = true;
                }
            }
            // The driver, seen through the windscreen from in front of the vehicle.
            var driver = FindFirstObjectByType<Player.PlayerBody>();
            if (driver && cam)
            {
                cam.SetView(FollowCamera.View.Chase); yield return null; cam.enabled = false; Transform seat = driver.transform;
                cam.transform.position = seat.TransformPoint(new Vector3(-1.6f, 1.25f, 3.4f)); cam.transform.LookAt(seat.TransformPoint(new Vector3(0f, 0.85f, 0f))); cam.GetComponent<Camera>().fieldOfView = 40f;
                for (int f = 0; f < 4; f++) yield return null;
                yield return new WaitForEndOfFrame();
                var front = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(_folder, "player_front.png"), front.EncodeToPNG()); Destroy(front);
                cam.enabled = true;
            }
            // The large map, with a way marked on it.
            UI.WorldMap map = UI.WorldMap.Instance;
            if (map)
            {
                foreach (World.House h in World.House.All) if (h.Price > 0) map.Mark(h.transform.position);
                map.Show(true); for (int f = 0; f < 6; f++) yield return null; yield return new WaitForEndOfFrame(); var sheet = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(_folder, "map.png"), sheet.EncodeToPNG()); Destroy(sheet); map.Show(false); yield return null;
            }
            // The HUD after a hard knock (low health, red edge).
            var health = FindFirstObjectByType<Player.PlayerHealth>();
            if (health)
            {
                if (cam) cam.SetView(FollowCamera.View.Chase);
                health.Damage(78f); for (int f = 0; f < 3; f++) yield return null;
                yield return new WaitForEndOfFrame();
                var hurt = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(_folder, "hud_hurt.png"), hurt.EncodeToPNG()); Destroy(hurt);
                health.Restore();
            }
            // On foot beside the vehicle.
            var player = Player.PlayerSession.Instance;
            if (player && player.GetOut())
            {
                for (int f = 0; f < 12; f++) yield return null;
                yield return new WaitForEndOfFrame();
                var foot = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(_folder, "player_onfoot.png"), foot.EncodeToPNG()); Destroy(foot);
                // The person, face on, so a build check shows who the player is.
                var footCam = FindFirstObjectByType<OnFootCamera>(); Camera lens = footCam ? footCam.GetComponent<Camera>() : null;
                if (lens)
                {
                    footCam.enabled = false; float fov = lens.fieldOfView; Transform me = player.transform;
                    lens.transform.position = me.TransformPoint(new Vector3(0.9f, 1.25f, 2.3f)); lens.transform.LookAt(me.TransformPoint(new Vector3(0f, 0.95f, 0f))); lens.fieldOfView = 42f;
                    for (int f = 0; f < 4; f++) yield return null;
                    yield return new WaitForEndOfFrame();
                    var face = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(_folder, "player_person.png"), face.EncodeToPNG()); Destroy(face);
                    // Somebody who lives here: the driver waiting by the auto near the start, spoken to, with his answer on the screen.
                    People.Person local = null; foreach (People.Person p in People.Person.All) if (p.name.Contains("start")) local = p;
                    var talk = player.GetComponent<People.Talk>();
                    if (local && talk)
                    {
                        Vector3 beside = local.transform.position - local.transform.right * 1.7f; player.GetComponent<Player.PlayerWalker>().Teleport(beside + Vector3.up * 0.1f, Quaternion.LookRotation(local.transform.position - beside).eulerAngles.y);
                        for (int f = 0; f < 14; f++) yield return null;
                        talk.Speak(local); lens.transform.position = local.transform.TransformPoint(new Vector3(1.9f, 1.45f, 3.3f)); lens.transform.LookAt(local.transform.TransformPoint(new Vector3(-0.5f, 1.0f, 0f))); lens.fieldOfView = 46f;
                        for (int f = 0; f < 4; f++) yield return null;
                        yield return new WaitForEndOfFrame();
                        var met = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(_folder, "player_people.png"), met.EncodeToPNG()); Destroy(met);
                    }
                    lens.fieldOfView = fov; footCam.enabled = true;
                }
                player.GetIn(true);
            }
            // The auto rickshaw near the start: from behind with the driver in it, from the front, and from its seat.
            Vehicles.VehicleController auto = null; foreach (Vehicles.VehicleController v in Vehicles.VehicleController.All) if (v.name.Contains("start")) auto = v;
            if (auto && player && cam && player.GetOut())
            {
                var cabin = auto.GetComponent<Vehicles.VehicleCabin>();
                player.GetComponent<Player.PlayerWalker>().Teleport(auto.transform.TransformPoint(new Vector3(cabin.DoorSide, -0.36f, cabin.SeatPoint.z)), auto.transform.eulerAngles.y);
                yield return null; yield return null;
                if (player.GetIn())
                {
                    cam.SetView(FollowCamera.View.Chase); for (int f = 0; f < SettleFrames; f++) yield return null;
                    yield return new WaitForEndOfFrame();
                    var behind = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(_folder, "player_auto.png"), behind.EncodeToPNG()); Destroy(behind);
                    cam.enabled = false; Camera lens = cam.GetComponent<Camera>(); float fov = lens.fieldOfView;
                    lens.transform.position = auto.transform.TransformPoint(new Vector3(-2.3f, 1.0f, 3.4f)); lens.transform.LookAt(auto.transform.TransformPoint(new Vector3(0f, 0.45f, 0f))); lens.fieldOfView = 40f;
                    for (int f = 0; f < 4; f++) yield return null;
                    yield return new WaitForEndOfFrame();
                    var front = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(_folder, "player_auto_front.png"), front.EncodeToPNG()); Destroy(front);
                    lens.fieldOfView = fov; cam.enabled = true; cam.SetView(FollowCamera.View.Driver); for (int f = 0; f < SettleFrames; f++) yield return null;
                    yield return new WaitForEndOfFrame();
                    var seat = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(_folder, "player_auto_driver.png"), seat.EncodeToPNG()); Destroy(seat);
                    cam.SetView(FollowCamera.View.Chase);
                }
            }
            // Other places of the world, which have to be loaded first: how long that takes and what it costs is written to the log.
            var streamer = World.WorldStreamer.Instance; var roads = World.RoadGraph.Instance;
            if (streamer && roads && player && player.Vehicle && cam)
            {
                foreach (string name in new[] { "Kattappana", "Nedumkandam", "Anchuruli", "Kailasam" })
                {
                    World.WorldPlace place = Array.Find(FindObjectsByType<World.WorldPlace>(FindObjectsSortMode.None), w => w.DisplayName == name); int at = place ? World.Route.Nearest(roads, place.transform.position) : -1; if (at < 0) continue;
                    var next = new System.Collections.Generic.List<int>(); roads.Next(at, next); Vector3 here = roads.Point(at), way = next.Count > 0 ? roads.Point(next[0]) - here : Vector3.forward; way.y = 0f;
                    float asked = Time.realtimeSinceStartup; player.Vehicle.Teleport(here + Vector3.up * 0.8f, Quaternion.LookRotation(way)); yield return null; yield return null; while (!streamer.Ready) yield return null; float ready = Time.realtimeSinceStartup - asked;
                    cam.SetView(FollowCamera.View.Chase); for (int f = 0; f < SettleFrames; f++) yield return null; yield return new WaitForEndOfFrame(); var there = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(_folder, "place_" + name.ToLowerInvariant() + ".png"), there.EncodeToPNG()); Destroy(there);
                    Debug.Log($"IDUKKI_STREAM {name}: ground there after {ready:0.0} s, {World.WorldTile.Loaded.Count} squares loaded, {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576} MB");
                }
            }
            // Every menu page too, so a build check shows the screens a player will use.
            var menu = FindFirstObjectByType<UI.PauseMenu>();
            if (menu)
                foreach (UI.PauseMenu.Page page in new[] { UI.PauseMenu.Page.Pause, UI.PauseMenu.Page.Graphics, UI.PauseMenu.Page.Controls, UI.PauseMenu.Page.Sound, UI.PauseMenu.Page.ConfirmQuit, UI.PauseMenu.Page.Closed })
                {
                    menu.Show(page);
                    for (int f = 0; f < 4; f++) yield return null;
                    yield return new WaitForEndOfFrame();
                    var tex = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(_folder, "menu_" + page.ToString().ToLowerInvariant() + ".png"), tex.EncodeToPNG()); Destroy(tex);
                }
            Debug.Log("IDUKKI_SHOT_OK " + _folder); Application.Quit(0);
        }
    }
}
