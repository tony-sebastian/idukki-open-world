using System.IO;
using Idukki.Vehicles;
using Idukki.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Idukki.Editor.Build
{
    /// <summary>Renders still previews of the build scene to &lt;repo&gt;/Builds/Previews so changes can be judged without running the game.</summary>
    public static class PreviewCapture
    {
        const int Width = 1280, Height = 720;

        static int _framesToWait;

        /// <summary>Opens the build scene, lets the editor run a few frames so lighting settings take effect, then captures.</summary>
        [MenuItem("Idukki/Build/Capture Previews")]
        public static void Capture()
        {
            EditorSceneManager.OpenScene(EditorBuildSettings.scenes[0].path);
            _framesToWait = 8; EditorApplication.update += WaitThenCapture;
        }

        /// <summary>An sRGB colour target, like the game's screen. A linear or HDR target would save linear values, which look much darker and harsher than the game.</summary>
        static RenderTexture NewTarget() => new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);

        static void WaitThenCapture()
        {
            EditorApplication.QueuePlayerLoopUpdate();
            if (--_framesToWait > 0) return;
            EditorApplication.update -= WaitThenCapture; CaptureNow();
        }

        static void CaptureNow()
        {
            try
            {
                var cam = Camera.main; Transform car = Object.FindFirstObjectByType<VehicleController>().transform;
                foreach (var behaviour in cam.GetComponents<MonoBehaviour>()) if (behaviour.GetType().Namespace != null && behaviour.GetType().Namespace.StartsWith("Idukki")) behaviour.enabled = false;
                if (Physics.Raycast(car.position + Vector3.up * 30f, Vector3.down, out RaycastHit hit, 200f)) car.position = hit.point + Vector3.up * 0.58f;       // rest on the road as it will after the physics settles
                string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds", "Previews")); Directory.CreateDirectory(dir);
                // (camera offset in the vehicle's space, look-at offset, field of view, label)
                (Vector3 off, Vector3 look, float fov, string name)[] shots =
                {
                    (new Vector3(0.36f, 0.86f, -0.12f), new Vector3(0.36f, 0.70f, 30f), 70f, "driver"),
                    (new Vector3(0f, 2.6f, -7.5f), new Vector3(0, 1.0f, 6f), 58f, "chase"),
                    (new Vector3(-3.4f, 1.1f, 5.5f), new Vector3(0, 0.7f, 0), 50f, "jeep"),
                    (new Vector3(2.5f, 1.7f, 26f), new Vector3(0, 1.2f, 80f), 60f, "street"),
                    (new Vector3(5.5f, 1.3f, 2f), new Vector3(9f, 0.2f, 14f), 55f, "ground"),
                    (new Vector3(-40f, 60f, -120f), new Vector3(0, 0, 160f), 55f, "valley"),
                    (new Vector3(60f, 260f, -420f), new Vector3(0, 0, 300f), 50f, "aerial"),
                };
                var warm = NewTarget(); cam.targetTexture = warm; cam.Render(); cam.Render(); cam.targetTexture = null;   // the first frames after load are drawn before textures and terrain data have streamed in
                foreach (var s in shots)
                {
                    Vector3 p = car.position + car.rotation * s.off; float ground = Ground.Height(p, p.y - 2f) + 1.2f; if (s.off.magnitude > 20f && p.y < ground) p.y = ground;
                    cam.transform.position = p; cam.transform.LookAt(car.position + car.rotation * s.look); cam.fieldOfView = s.fov; cam.nearClipPlane = s.name == "driver" ? 0.08f : 0.3f;
                    var rt = NewTarget(); cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
                    var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0); tex.Apply();
                    File.WriteAllBytes(Path.Combine(dir, "preview_" + s.name + ".png"), tex.EncodeToPNG()); cam.targetTexture = null; RenderTexture.active = null;
                }
                Debug.Log("IDUKKI_PREVIEW_OK"); if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (System.Exception e) { Debug.LogError("IDUKKI_FAIL " + e); if (Application.isBatchMode) EditorApplication.Exit(3); }
        }
    }
}
