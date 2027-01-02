using System.Collections.Generic;
using System.IO;
using Idukki.World;
using OpenWorld.Vehicles;
using OpenWorld.World;
using UnityEditor;
using UnityEngine;
using StringComparison = System.StringComparison;

namespace Idukki.Editor.Build
{
    /// <summary>Renders still previews of the build scene to &lt;repo&gt;/Builds/Previews so changes can be judged without running the game.</summary>
    public static partial class PreviewCapture
    {
        const int Width = 1280;
        const int Height = 720;

        static int _framesToWait;
        static bool _approve;

        /// <summary>Things of one kind in an order that is the same every time: Unity gives them in any order.</summary>
        static T[] InOrder<T>(T[] found)
            where T : Component
        {
            System.Array.Sort(found, (a, b) =>
            {
                Vector3 p = a.transform.position;
                Vector3 q = b.transform.position;
                int c = string.CompareOrdinal(a.name, b.name);
                if (c == 0)
                {
                    c = p.x.CompareTo(q.x);
                }

                return c != 0 ? c : p.z.CompareTo(q.z);
            });
            return found;
        }

        /// <summary>Opens the build scene, lets the editor run a few frames so lighting settings take effect, then captures.</summary>
        [MenuItem("OpenWorld/Build/Capture Previews")]
        public static void Capture()
        {
            Idukki.Editor.World.WorldScenes.OpenStart();
            _approve = false;
            _framesToWait = 8;
            EditorApplication.update += WaitThenCapture;
        }

        /// <summary>An sRGB colour target, like the game's screen. A linear or HDR target would save linear values, which look much darker and harsher than the
        /// game.</summary>
        static RenderTexture NewTarget(int width, int height) =>
            new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);

        static void WaitThenCapture()
        {
            EditorApplication.QueuePlayerLoopUpdate();
            if (--_framesToWait > 0)
            {
                return;
            }

            EditorApplication.update -= WaitThenCapture;
            CaptureNow();
        }

        // (camera offset in the vehicle's space, look-at offset, field of view, label)
        static readonly (Vector3 off, Vector3 look, float fov, string name)[] Shots =
        {
            (new Vector3(0.36f, 0.88f, -0.22f), new Vector3(0.36f, 0.72f, 30f), 70f, "driver"),
            (new Vector3(0f, 2.6f, -7.5f), new Vector3(0, 1.0f, 6f), 58f, "chase"),
            (new Vector3(-3.4f, 1.1f, 5.5f), new Vector3(0, 0.7f, 0), 50f, "jeep"),
            (new Vector3(2.5f, 1.7f, 26f), new Vector3(0, 1.2f, 80f), 60f, "street"),
            (new Vector3(5.5f, 1.3f, 2f), new Vector3(9f, 0.2f, 14f), 55f, "ground"),
            (new Vector3(-7.4f, 2.6f, 17.5f), new Vector3(0.5f, 1.5f, 3f), 62f, "home"),
            (new Vector3(-3.9f, 2.0f, 0.1f), new Vector3(0f, 1.3f, 2.6f), 75f, "homeinside"),
            (new Vector3(-40f, 60f, -120f), new Vector3(0, 0, 160f), 55f, "valley"),
            (new Vector3(60f, 260f, -420f), new Vector3(0, 0, 300f), 50f, "aerial"),
        };

        /// <summary>Where the approved pictures live (in the repository, outside Assets so Unity does not import them).</summary>
        public static string ApprovedFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "TestData", "ApprovedPictures"));
        public static string PreviewFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds", "Previews"));

        /// <summary>The views the picture test compares, and the size it renders them at.</summary>
        public static readonly string[] CheckedViews = { "driver", "chase", "street", "home", "valley", "aerial" };
        public const int CheckWidth = 640;
        public const int CheckHeight = 360;

        /// <summary>
        /// Draws the standard views of the open scene (all of them, or only those named) with the game's camera, light and post-processing.
        /// The scene is changed in memory (camera scripts off, vehicle set on the road) and must not be saved afterwards.
        /// </summary>
        public static List<(string name, Texture2D picture)> RenderStandardViews(int width, int height, string[] only = null)
        {
            Camera cam = StillCamera();
            Transform car = Object.FindAnyObjectByType<Idukki.Player.PlayerSession>().Vehicle.transform;
            var result = new List<(string, Texture2D)>();
            GameObject road = GameObject.Find(Idukki.Editor.World.ScenePopulator.RoadStart);
            if (road)
            {
                car.SetPositionAndRotation(road.transform.position, road.transform.rotation);
            }

            RestOnTheRoad(car);
            var body = Object.FindAnyObjectByType<Idukki.Player.PlayerBody>();
            if (body)
            {
                SitAtTheWheel(body, car);
            }

            RenderTexture warm = NewTarget(width, height);
            cam.targetTexture = warm;
            cam.Render();
            cam.Render();
            cam.targetTexture = null; // the first frames after load are drawn before textures and terrain data have streamed in
            foreach (var s in Shots)
            {
                if (only != null && System.Array.IndexOf(only, s.name) < 0)
                {
                    continue;
                }

                Aim(cam, s, car, body);
                result.Add((s.name, Picture(cam, width, height, 1)));
            }
            warm.Release();
            return result;
        }

        static void SitAtTheWheel(Idukki.Player.PlayerBody body, Transform car)
        {
            var pose = body.GetComponent<Animator>();
            pose.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            pose.Rebind();
            pose.SetBool("Driving", true);
            pose.Play("Drive", 0, 0.3f);
            pose.Update(0f);
            pose.Update(0.05f);
            body.transform.SetPositionAndRotation(car.TransformPoint(car.GetComponent<VehicleCabin>().BodySeat), car.rotation); // the driver goes with it
        }

        static void Aim(Camera cam, (Vector3 off, Vector3 look, float fov, string name) s, Transform car, Idukki.Player.PlayerBody body)
        {
            var home = s.name.StartsWith("home", StringComparison.Ordinal)
                ? System.Array.Find(Object.FindObjectsByType<House>(), h => h.Price == 0)
                : null;
            Transform about = home ? home.transform : car;
            Vector3 p = about.position + about.rotation * s.off;
            float ground = Ground.Height(p, p.y - 2f) + 1.2f;
            if (s.off.magnitude > 20f && p.y < ground)
            {
                p.y = ground;
            }

            cam.transform.position = p;
            cam.transform.LookAt(about.position + about.rotation * s.look);
            cam.fieldOfView = s.fov;
            cam.nearClipPlane = s.name == "driver" ? 0.08f : 0.3f;
            if (body)
            {
                foreach (Renderer part in body.GetComponentsInChildren<Renderer>())
                {
                    // through his own eyes his head is not there; a pose cannot be changed between two pictures of one frame
                    part.enabled = s.name != "driver";
                }
            }
        }

        static void CaptureNow()
        {
            try
            {
                if (_approve)
                {
                    Directory.CreateDirectory(ApprovedFolder);
                    foreach ((string name, Texture2D picture) in RenderStandardViews(CheckWidth, CheckHeight, CheckedViews))
                    {
                        File.WriteAllBytes(Path.Combine(ApprovedFolder, name + ".jpg"), picture.EncodeToJPG(88));
                    }

                    Debug.Log("IDUKKI_APPROVED " + ApprovedFolder);
                }
                else
                {
                    Directory.CreateDirectory(PreviewFolder);
                    foreach ((string name, Texture2D picture) in RenderStandardViews(Width, Height))
                    {
                        File.WriteAllBytes(Path.Combine(PreviewFolder, "preview_" + name + ".png"), picture.EncodeToPNG());
                    }

                    Debug.Log("IDUKKI_PREVIEW_OK");
                }
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(0);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError("IDUKKI_FAIL " + e);
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(3);
                }
            }
        }

        /// <summary>Towns, villages and lakes all over the world, each from the road and from the air: Builds/Previews/place_*.png. For a look after a change
        /// to the importer.</summary>
        [MenuItem("OpenWorld/Build/Capture Places")]
        public static void CapturePlaces()
        {
            Idukki.Editor.World.WorldScenes.OpenStart();
            AfterSomeFrames(TakePlaces);
        }

        /// <summary>
        /// Saves the current standard views as the approved pictures that the picture test compares against. Run it after a change
        /// that is meant to alter how the world looks, look at the pictures, and commit them with the change.
        /// </summary>
        [MenuItem("OpenWorld/Build/Approve Pictures (after an intended visual change)")]
        public static void ApprovePictures()
        {
            Idukki.Editor.World.WorldScenes.OpenStart();
            _approve = true;
            _framesToWait = 8;
            EditorApplication.update += WaitThenCapture;
        }

        /// <summary>
        /// A set of twenty screenshots for review: the six standard views plus eye-level views along the roads around the start,
        /// spread out by distance. Written to Builds/Previews/tour_NN.png. Same camera, light and quality as the game on High.
        /// </summary>
        [MenuItem("OpenWorld/Build/Capture Tour (20 screenshots)")]
        public static void CaptureTour()
        {
            Idukki.Editor.World.WorldScenes.OpenStart();
            AfterSomeFrames(TakeTour);
        }

        /// <summary>
        /// Pictures of road junctions for review: the twelve largest built as one surface and every round patch, each seen from a
        /// standing height a few metres back along its longest side. Written to Builds/Previews/junction_NN.png.
        /// </summary>
        [MenuItem("OpenWorld/Build/Capture Junctions")]
        public static void CaptureJunctions()
        {
            Idukki.Editor.World.WorldScenes.OpenStart();
            AfterSomeFrames(TakeJunctions);
        }

        /// <summary>The camera of the game with none of the game's own scripts moving it.</summary>
        static Camera StillCamera()
        {
            Camera cam = Camera.main;
            foreach (var behaviour in cam.GetComponents<MonoBehaviour>())
            {
                if (behaviour.GetType().Namespace?.StartsWith("Idukki", StringComparison.Ordinal) == true)
                {
                    behaviour.enabled = false;
                }
            }
            return cam;
        }

        /// <summary>The first frames after load are drawn before textures and terrain data have streamed in.</summary>
        static void WarmUp(Camera cam, Vector3 at)
        {
            cam.targetTexture = NewTarget(Width, Height);
            cam.transform.position = at;
            cam.Render();
            cam.Render();
            cam.targetTexture = null;
        }

        static Texture2D Picture(Camera cam, int width, int height, int frames)
        {
            RenderTexture rt = NewTarget(width, height);
            cam.targetTexture = rt;
            for (int i = 0; i < frames; i++)
            {
                cam.Render();
            }

            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            rt.Release();
            return tex;
        }

        static void Save(Camera cam, string file, int frames = 1)
        {
            Texture2D tex = Picture(cam, Width, Height, frames);
            File.WriteAllBytes(file, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        /// <summary>Rests on the road as it will after the physics settles.</summary>
        static void RestOnTheRoad(Transform car)
        {
            if (Physics.Raycast(car.position + Vector3.up * 30f, Vector3.down, out RaycastHit hit, 200f))
            {
                car.position = hit.point + Vector3.up * 0.58f;
            }
        }

        /// <summary>Lets the scene settle for some frames, takes the pictures once, and ends an editor that was started for them.</summary>
        static void AfterSomeFrames(System.Action take)
        {
            int frames = 8;
            void Wait()
            {
                EditorApplication.QueuePlayerLoopUpdate();
                if (--frames > 0)
                {
                    return;
                }

                EditorApplication.update -= Wait;
                int code = 0;
                try
                {
                    take();
                }
                catch (System.Exception e)
                {
                    Debug.LogError("IDUKKI_FAIL " + e);
                    code = 3;
                }
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(code);
                }
            }
            EditorApplication.update += Wait;
        }

        static void TakePlaces()
        {
            Directory.CreateDirectory(PreviewFolder);
            string wanted = System.Environment.GetEnvironmentVariable("IDUKKI_PLACES");
            var film = new PlacesFilm(StillCamera());
            foreach (string name in string.IsNullOrEmpty(wanted) ? PlacesToSee : wanted.Split(','))
            {
                film.Take(name);
            }
            Debug.Log("IDUKKI_PREVIEW_OK places");
        }
    }
}
