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
            foreach (FollowCamera.View view in Enum.GetValues(typeof(FollowCamera.View)))
            {
                if (cam) cam.SetView(view);
                for (int f = 0; f < SettleFrames; f++) yield return null;
                yield return new WaitForEndOfFrame();
                var tex = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(_folder, "player_" + view.ToString().ToLowerInvariant() + ".png"), tex.EncodeToPNG()); Destroy(tex);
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
                player.GetIn(true);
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
