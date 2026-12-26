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

        /// <summary>
        /// A set of twenty screenshots for review: the six standard views plus eye-level views along the roads around the start,
        /// spread out by distance. Written to Builds/Previews/tour_NN.png. Same camera, light and quality as the game on High.
        /// </summary>
        [MenuItem("Idukki/Build/Capture Tour (20 screenshots)")]
        public static void CaptureTour()
        {
            EditorSceneManager.OpenScene(EditorBuildSettings.scenes[0].path);
            _framesToWait = 8; EditorApplication.update += WaitThenTour;
        }

        static void WaitThenTour()
        {
            EditorApplication.QueuePlayerLoopUpdate();
            if (--_framesToWait > 0) return;
            EditorApplication.update -= WaitThenTour;
            try
            {
                var cam = Camera.main; Transform car = Object.FindFirstObjectByType<VehicleController>().transform;
                foreach (var behaviour in cam.GetComponents<MonoBehaviour>()) if (behaviour.GetType().Namespace != null && behaviour.GetType().Namespace.StartsWith("Idukki")) behaviour.enabled = false;
                if (Physics.Raycast(car.position + Vector3.up * 30f, Vector3.down, out RaycastHit hit, 200f)) car.position = hit.point + Vector3.up * 0.58f;
                string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds", "Previews")); Directory.CreateDirectory(dir);
                var views = new System.Collections.Generic.List<(Vector3 pos, Vector3 look, float fov)>();
                void Rel(Vector3 off, Vector3 look, float fov) => views.Add((car.position + car.rotation * off, car.position + car.rotation * look, fov));
                Rel(new Vector3(0f, 2.6f, -7.5f), new Vector3(0, 1.0f, 6f), 58f); Rel(new Vector3(0.36f, 0.86f, -0.12f), new Vector3(0.36f, 0.70f, 30f), 70f);
                Rel(new Vector3(-3.4f, 1.1f, 5.5f), new Vector3(0, 0.7f, 0), 50f); Rel(new Vector3(4.2f, 1.5f, -4.5f), new Vector3(0, 0.8f, 0.5f), 50f);
                Rel(new Vector3(-40f, 60f, -120f), new Vector3(0, 0, 160f), 55f); Rel(new Vector3(60f, 260f, -420f), new Vector3(0, 0, 300f), 50f);

                // The largest crossings, seen from beside the stream.
                GameObject bridgesRoot = GameObject.Find("Bridges");
                if (bridgesRoot)
                {
                    var spans = new System.Collections.Generic.List<Bounds>(); foreach (Transform b in bridgesRoot.transform) spans.Add(b.GetComponent<MeshRenderer>().bounds);
                    spans.Sort((x, y) => y.size.sqrMagnitude.CompareTo(x.size.sqrMagnitude));
                    for (int i = 0; i < Mathf.Min(4, spans.Count); i++)
                    {
                        Bounds s = spans[i]; Vector3 across = s.size.x > s.size.z ? Vector3.forward : Vector3.right; float back = Mathf.Max(s.size.x, s.size.z) * 0.9f + 7f;
                        Vector3 eye = s.center + across * back; eye.y = Mathf.Max(s.max.y + 1.5f, Ground.Height(eye, s.max.y) + 1.7f);
                        views.Add((eye, s.center, 55f));
                    }
                }

                // Eye-level points on the roads, nearest first, taking one every so often so they spread out from the start.
                var points = new System.Collections.Generic.List<(Vector3 p, Vector3 fwd)>();
                foreach (MeshFilter mf in GameObject.Find("Roads").GetComponentsInChildren<MeshFilter>())
                {
                    if (mf.name == "Junction") continue; Vector3[] v = mf.sharedMesh.vertices;
                    for (int i = 0; i + 3 < v.Length; i += 2)
                    {
                        Vector3 a = mf.transform.TransformPoint((v[i] + v[i + 1]) * 0.5f), b = mf.transform.TransformPoint((v[i + 2] + v[i + 3]) * 0.5f);
                        if ((b - a).sqrMagnitude > 0.01f) points.Add((a, (b - a).normalized));
                    }
                }
                points.Sort((x, y) => (x.p - car.position).sqrMagnitude.CompareTo((y.p - car.position).sqrMagnitude));
                Vector3 last = car.position; int taken = 0; float spacing = 70f;
                foreach (var pt in points)
                {
                    if (views.Count >= 20) break;
                    bool far = true; foreach (var v in views) if ((v.pos - pt.p).sqrMagnitude < spacing * spacing) { far = false; break; }
                    if (!far || (pt.p - car.position).magnitude < 25f) continue;
                    Vector3 fwd = taken % 2 == 0 ? pt.fwd : -pt.fwd, left = Vector3.Cross(fwd, Vector3.up);
                    Vector3 eye = pt.p + Vector3.up * 1.65f + left * 1.1f;       // standing on the left side of the road, where traffic drives in India
                    views.Add((eye, eye + fwd * 40f + Vector3.down * 1.5f, 62f)); taken++;
                }

                var warm = NewTarget(); cam.targetTexture = warm; cam.transform.position = views[0].pos; cam.Render(); cam.Render(); cam.targetTexture = null;
                for (int i = 0; i < views.Count; i++)
                {
                    cam.transform.position = views[i].pos; cam.transform.LookAt(views[i].look); cam.fieldOfView = views[i].fov; cam.nearClipPlane = i == 1 ? 0.08f : 0.3f;
                    var rt = NewTarget(); cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
                    var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0); tex.Apply();
                    File.WriteAllBytes(Path.Combine(dir, $"tour_{i + 1:00}.png"), tex.EncodeToPNG()); cam.targetTexture = null; RenderTexture.active = null;
                }
                Debug.Log("IDUKKI_TOUR_OK " + views.Count); if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (System.Exception e) { Debug.LogError("IDUKKI_FAIL " + e); if (Application.isBatchMode) EditorApplication.Exit(3); }
        }
    }
}
