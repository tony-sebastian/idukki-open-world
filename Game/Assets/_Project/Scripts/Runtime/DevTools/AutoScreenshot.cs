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
            Debug.Log("IDUKKI_SHOT_OK " + _folder); Application.Quit(0);
        }
    }
}
