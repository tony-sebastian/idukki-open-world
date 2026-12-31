using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Idukki.Vehicles;
using Idukki.World;
using UnityEditor;
using UnityEngine;
using StringComparison = System.StringComparison;

namespace Idukki.Editor.Build
{
    /// <summary>Renders still previews of the build scene to &lt;repo&gt;/Builds/Previews so changes can be judged without running the game.</summary>
    public static class PreviewCapture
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
        [MenuItem("Idukki/Build/Capture Previews")]
        public static void Capture()
        {
            Idukki.Editor.World.WorldScenes.OpenStart();
            _approve = false;
            _framesToWait = 8;
            EditorApplication.update += WaitThenCapture;
        }

        /// <summary>An sRGB colour target, like the game's screen. A linear or HDR target would save linear values, which look much darker and harsher than the
        /// game.</summary>
        static RenderTexture NewTarget() => new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);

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
            var cam = Camera.main;
            Transform car = Object.FindAnyObjectByType<Idukki.Player.PlayerSession>().Vehicle.transform;
            var result = new List<(string, Texture2D)>();
            GameObject road = GameObject.Find(Idukki.Editor.World.ScenePopulator.RoadStart);
            if (road)
            {
                car.SetPositionAndRotation(road.transform.position, road.transform.rotation);
            }

            foreach (var behaviour in cam.GetComponents<MonoBehaviour>())
            {
                if (behaviour.GetType().Namespace != null && behaviour.GetType().Namespace.StartsWith("Idukki", StringComparison.Ordinal))
                {
                    behaviour.enabled = false;
                }
            }

            if (Physics.Raycast(car.position + Vector3.up * 30f, Vector3.down, out RaycastHit hit, 200f))
            {
                car.position = hit.point + Vector3.up * 0.58f; // rest on the road as it will after the physics settles
            }

            var body = Object.FindAnyObjectByType<Idukki.Player.PlayerBody>();
            if (body)
            {
                var pose = body.GetComponent<Animator>();
                pose.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                pose.Rebind();
                pose.SetBool("Driving", true);
                pose.Play("Drive", 0, 0.3f);
                pose.Update(0f);
                pose.Update(0.05f);
            }
            if (body)
            {
                body.transform.SetPositionAndRotation(car.TransformPoint(car.GetComponent<VehicleCabin>().BodySeat), car.rotation); // the driver goes with it
            }

            RenderTexture Target() => new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var warm = Target();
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

                var rt = Target();
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                cam.targetTexture = null;
                RenderTexture.active = null;
                rt.Release();
                result.Add((s.name, tex));
            }
            warm.Release();
            return result;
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
        [MenuItem("Idukki/Build/Capture Places")]
        public static void CapturePlaces()
        {
            Idukki.Editor.World.WorldScenes.OpenStart();
            _framesToWait = 8;
            EditorApplication.update += WaitThenPlaces;
        }

        static void Rivers(System.Action<Vector3, Quaternion, float, string> draw)
        {
            int n = 0;
            foreach (MeshCollider bridge in InOrder(Object.FindObjectsByType<MeshCollider>()))
            {
                if (!bridge.name.StartsWith("Bridge ", StringComparison.Ordinal) || n >= 4)
                {
                    continue;
                }

                Vector3 mid = bridge.bounds.center;
                Vector3 on = mid;
                Vector3 along = Vector3.forward;
                float best = 1e9f;
                foreach (WaterMap m in Object.FindObjectsByType<WaterMap>())
                {
                    if (m.name != "Water")
                    {
                        continue;
                    }

                    Vector4[] p = m.Points;
                    for (int i = 1; i < p.Length; i++)
                    {
                        float d = (p[i].x - mid.x) * (p[i].x - mid.x) + (p[i].z - mid.z) * (p[i].z - mid.z);
                        Vector3 step = new Vector3(p[i].x - p[i - 1].x, 0f, p[i].z - p[i - 1].z);
                        if (d < best && step.magnitude < 5f)
                        {
                            best = d;
                            on = new Vector3(p[i].x, p[i].y, p[i].z);
                            along = step.normalized;
                        }
                    }
                }
                if (best > 900f)
                {
                    continue;
                }

                n++;
                Vector3 side = Vector3.Cross(Vector3.up, along);
                Quaternion look = Quaternion.LookRotation(along);
                string at = $"river{n}_";
                Debug.Log($"IDUKKI_RIVER {n} {bridge.name} at {on:0.0}");
                draw(
                    on - along * 34f + Vector3.up * 3.2f + side * 5f,
                    Quaternion.LookRotation(along * 34f - side * 5f - Vector3.up * 2f),
                    62f,
                    at + "bank"
                );
                draw(on - along * 45f + Vector3.up * 26f, look * Quaternion.Euler(27f, 0f, 0f), 60f, at + "air");
                draw(on - along * 9f + Vector3.up * 0.35f, look * Quaternion.Euler(-4f, 0f, 0f), 70f, at + "under");
                Vector3 deep = on - along * 14f;
                if (Surface(deep, out float top))
                {
                    deep.y = top;
                }

                deep -= Vector3.up * 1.4f;
                draw(deep, look * Quaternion.Euler(-48f, 0f, 0f), 75f, at + "below_up");
                draw(deep, look * Quaternion.Euler(4f, 0f, 0f), 75f, at + "below_level");
                draw(deep + Vector3.up * 1.41f, look, 70f, at + "half");
            }
        }

        // Outside play nothing keeps a list of the water, so the pictures look for it themselves.
        static bool Surface(Vector3 at, out float top)
        {
            foreach (WaterMap m in Object.FindObjectsByType<WaterMap>())
            {
                if (m.Points.Length > 0 && m.SurfaceAt(at, out top))
                {
                    return true;
                }
            }

            top = 0f;
            return false;
        }

        static void SeeWater(Camera cam, Vector3 eye)
        {
            var view = cam.GetComponent<Idukki.Rendering.UnderwaterView>();
            if (view)
            {
                view.Look(Surface(eye, out float top) ? top : float.NegativeInfinity);
            }
        }

        static readonly string[] PlacesToSee =
        {
            "Kunnimanikkavu",
            "Elathottam",
            "Vadakkumala",
            "Mazhavilchattam",
            "Kattumadam",
            "Thenurava",
        };

        static void WaitThenPlaces()
        {
            EditorApplication.QueuePlayerLoopUpdate();
            if (--_framesToWait > 0)
            {
                return;
            }

            EditorApplication.update -= WaitThenPlaces;
            try
            {
                Directory.CreateDirectory(PreviewFolder);
                Camera cam = Camera.main;
                foreach (var behaviour in cam.GetComponents<MonoBehaviour>())
                {
                    if (behaviour.GetType().Namespace?.StartsWith("Idukki", StringComparison.Ordinal) == true)
                    {
                        behaviour.enabled = false;
                    }
                }

                string wanted = System.Environment.GetEnvironmentVariable("IDUKKI_PLACES");
                string[] names = string.IsNullOrEmpty(wanted) ? PlacesToSee : wanted.Split(',');
                void Draw(Vector3 eye, Quaternion look, float fov, string file)
                {
                    cam.transform.SetPositionAndRotation(eye, look);
                    cam.fieldOfView = fov;
                    SeeWater(cam, eye);
                    var rt = NewTarget();
                    cam.targetTexture = rt;
                    cam.Render();
                    cam.Render();
                    RenderTexture.active = rt;
                    var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                    tex.Apply();
                    cam.targetTexture = null;
                    RenderTexture.active = null;
                    rt.Release();
                    File.WriteAllBytes(Path.Combine(PreviewFolder, file + ".png"), tex.EncodeToPNG());
                    Object.DestroyImmediate(tex);
                }
                foreach (string name in names)
                {
                    if (name[0] == '#') // #x;z;x2;z2: no picture, the heights of the ground along a line, every two metres, and of the water there
                    {
                        float[] q = System.Array.ConvertAll(name.Substring(1).Split(';'), t =>
                            float.Parse(t, System.Globalization.CultureInfo.InvariantCulture)
                        );
                        var a = new Vector3(q[0], 0f, q[1]);
                        var b = new Vector3(q[2], 0f, q[3]);
                        Idukki.Editor.World.WorldScenes.Around(a, 300f);
                        Physics.SyncTransforms();
                        var line = new System.Text.StringBuilder("IDUKKI_LINE");
                        for (float d = 0f; d <= Vector3.Distance(a, b); d += 2f)
                        {
                            Vector3 p = Vector3.MoveTowards(a, b, d);
                            line.Append($" {d:0}:{Ground.Height(p, 0f):0.0}");
                            if (Surface(p, out float w))
                            {
                                line.Append($"~{w:0.0}");
                            }
                        }
                        Debug.Log(line);
                        continue;
                    }
                    if (name == "Track")
                    {
                        int k = 0;
                        TrailSurface[] all = Object.FindObjectsByType<TrailSurface>();
                        System.Array.Sort(all, (u, w) =>
                            int.Parse(u.name.Substring(6), CultureInfo.InvariantCulture)
                                .CompareTo(int.Parse(w.name.Substring(6), CultureInfo.InvariantCulture))
                        );
                        foreach (TrailSurface t in all)
                        {
                            Vector3 from = t.Point(2);
                            Vector3 to = t.Point(Mathf.Min(t.Count - 1, 30));
                            Draw(
                                from + Vector3.up * 2.1f,
                                Quaternion.LookRotation(to + Vector3.up * 0.2f - from - Vector3.up * 2.1f),
                                62f,
                                $"track_{++k:00}"
                            );
                        }
                        continue;
                    }
                    if (name == "Rivers")
                    {
                        Rivers(Draw);
                        continue;
                    } // every river bridge that is loaded: from the bank, from over it, from in the water under it, and from below the surface
                    if (name[0] == '=') // =Name;how many: the first so many things of that name beside a road, each seen along its length from the road
                    {
                        string[] q = name.Substring(1).Split(';');
                        int k = 0;
                        foreach (MeshFilter thing in InOrder(Object.FindObjectsByType<MeshFilter>()))
                        {
                            if (thing.name != q[0] || !thing.sharedMesh || k >= int.Parse(q[1], CultureInfo.InvariantCulture))
                            {
                                continue;
                            }

                            Vector3[] v = thing.sharedMesh.vertices;
                            Vector3 first = thing.transform.TransformPoint(v[0]);
                            Vector3 mid = thing.transform.TransformPoint(v[v.Length / 2]);
                            Vector3 road = mid;
                            float least = 1e9f;
                            if ((first - mid).magnitude < 9f)
                            {
                                continue;
                            }

                            k++;
                            foreach (RoadSamples r in Object.FindObjectsByType<RoadSamples>())
                            {
                                foreach (Vector3 p in r.Points)
                                {
                                    float d = (p - first).sqrMagnitude;
                                    if (d < least)
                                    {
                                        least = d;
                                        road = p;
                                    }
                                }
                            }

                            Vector3 eye = road + (first - mid).normalized * 3f + Vector3.up * 1.9f;
                            Draw(eye, Quaternion.LookRotation(mid + Vector3.up * 0.4f - eye), 58f, q[0].Replace(" ", "") + k);
                        }
                        continue;
                    }
                    if (name[0] == '$') // $x;z;how many: the open shops nearest to a point, each from the road, and down the street past the first of them
                    {
                        float[] q = System.Array.ConvertAll(name.Substring(1).Split(';'), t =>
                            float.Parse(t, System.Globalization.CultureInfo.InvariantCulture)
                        );
                        var middle = new Vector3(q[0], 0f, q[1]);
                        Idukki.Editor.World.WorldScenes.Around(middle, 300f);
                        Physics.SyncTransforms();
                        Shop[] shops = Object.FindObjectsByType<Shop>();
                        System.Array.Sort(shops, (u, w) =>
                            new Vector2(u.transform.position.x - middle.x, u.transform.position.z - middle.z).sqrMagnitude.CompareTo(
                                new Vector2(w.transform.position.x - middle.x, w.transform.position.z - middle.z).sqrMagnitude
                            )
                        );
                        for (int i = 0; i < Mathf.Min(shops.Length, (int)q[2]); i++)
                        {
                            Transform t = shops[i].transform;
                            Debug.Log($"IDUKKI_PREVIEW shop {i} {shops[i].Trade} {t.position}");
                            Draw(
                                t.TransformPoint(new Vector3(0.6f, 1.55f, 5.2f)),
                                t.rotation * Quaternion.Euler(4f, 187f, 0f),
                                58f,
                                $"shop_{i}"
                            );
                            if (i % 4 == 0)
                            {
                                Draw(
                                    t.TransformPoint(new Vector3(-9f, 1.9f, 5.5f)),
                                    t.rotation * Quaternion.Euler(2f, 118f, 0f),
                                    62f,
                                    $"street_{i}"
                                );
                            }
                        }
                        var faces = new List<LODGroup>(
                            System.Array.FindAll(Object.FindObjectsByType<LODGroup>(), g =>
                                g.name.StartsWith("Landmark", StringComparison.Ordinal)
                            )
                        );
                        faces.Sort(
                            (u, w) => (u.transform.position - middle).sqrMagnitude.CompareTo((w.transform.position - middle).sqrMagnitude)
                        );
                        for (int i = 0; i < Mathf.Min(faces.Count, 6); i++)
                        {
                            Transform t = faces[i].transform;
                            Debug.Log($"IDUKKI_PREVIEW landmark {i} {t.name} {t.position}");
                            Draw(
                                t.TransformPoint(new Vector3(5.5f, 2.3f, 8.5f)),
                                t.rotation * Quaternion.Euler(3f, 212f, 0f),
                                62f,
                                $"landmark_{i}"
                            );
                        }
                        continue;
                    }
                    // @x;height above ground;z;heading;pitch;field of view: any view in the scene; with ;w at the end the height is above the water
                    if (name[0] == '@')
                    {
                        bool wet = name.EndsWith(";w", StringComparison.Ordinal);
                        float[] n = System.Array.ConvertAll((wet ? name.Substring(1, name.Length - 3) : name.Substring(1)).Split(';'), t =>
                            float.Parse(t, System.Globalization.CultureInfo.InvariantCulture)
                        );
                        var spot = new Vector3(n[0], 0f, n[2]);
                        Idukki.Editor.World.WorldScenes.Around(spot, 500f);
                        Physics.SyncTransforms();
                        spot.y = (wet && Surface(spot, out float top) ? top : Ground.Height(spot, 0f)) + n[1];
                        Draw(
                            spot,
                            Quaternion.Euler(n[4], n[3], 0f),
                            n[5],
                            $"view_{n[0]:0}_{n[2]:0}{(wet ? "_w" + n[1].ToString("0.0", CultureInfo.InvariantCulture) : "")}"
                        );
                        continue;
                    }
                    WorldPlace place = System.Array.Find(Object.FindObjectsByType<WorldPlace>(), w =>
                        w.DisplayName.StartsWith(name, StringComparison.Ordinal)
                    );
                    if (!place)
                    {
                        Debug.LogWarning("IDUKKI_WARN no place " + name);
                        continue;
                    }
                    Vector3 at = place.transform.position;
                    Idukki.Editor.World.WorldScenes.Around(at, 600f);
                    Physics.SyncTransforms();
                    Vector3 best = at;
                    Vector3 next = at + Vector3.forward;
                    float near = float.MaxValue;
                    foreach (RoadSamples roads in Object.FindObjectsByType<RoadSamples>())
                    {
                        Vector3[] p = roads.Points;
                        for (int i = 0; i + 6 < p.Length; i++)
                        {
                            float d = new Vector2(p[i].x - at.x, p[i].z - at.z).sqrMagnitude;
                            if (d < near && (p[i + 6] - p[i]).magnitude < 16f)
                            {
                                near = d;
                                best = p[i];
                                next = p[i + 6];
                            }
                        }
                    }
                    Vector3 way = next - best;
                    way.y = 0f;
                    way.Normalize();
                    float height = Mathf.Max(best.y, Ground.Height(best, best.y));
                    foreach (
                        (Vector3 from, Vector3 to, string view) in new[]
                        {
                            (best + Vector3.up * 2.4f - way * 4f, best + Vector3.up * 1.4f + way * 20f, "road"),
                            (new Vector3(best.x, height + 90f, best.z) - way * 170f, best + way * 60f, "air"),
                        }
                    )
                    {
                        Vector3 eye = from;
                        eye.y = Mathf.Max(eye.y, Ground.Height(eye, eye.y) + 2f);
                        Draw(eye, Quaternion.LookRotation(to - eye), 60f, $"place_{name.Replace(' ', '_')}_{view}");
                    }
                }
                Debug.Log("IDUKKI_PREVIEW_OK places");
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

        /// <summary>
        /// Saves the current standard views as the approved pictures that the picture test compares against. Run it after a change
        /// that is meant to alter how the world looks, look at the pictures, and commit them with the change.
        /// </summary>
        [MenuItem("Idukki/Build/Approve Pictures (after an intended visual change)")]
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
        [MenuItem("Idukki/Build/Capture Tour (20 screenshots)")]
        public static void CaptureTour()
        {
            Idukki.Editor.World.WorldScenes.OpenStart();
            _framesToWait = 8;
            EditorApplication.update += WaitThenTour;
        }

        static void WaitThenTour()
        {
            EditorApplication.QueuePlayerLoopUpdate();
            if (--_framesToWait > 0)
            {
                return;
            }

            EditorApplication.update -= WaitThenTour;
            try
            {
                var cam = Camera.main;
                Transform car = Object.FindAnyObjectByType<Idukki.Player.PlayerSession>().Vehicle.transform;
                foreach (var behaviour in cam.GetComponents<MonoBehaviour>())
                {
                    if (
                        behaviour.GetType().Namespace != null
                        && behaviour.GetType().Namespace.StartsWith("Idukki", StringComparison.Ordinal)
                    )
                    {
                        behaviour.enabled = false;
                    }
                }

                if (Physics.Raycast(car.position + Vector3.up * 30f, Vector3.down, out RaycastHit hit, 200f))
                {
                    car.position = hit.point + Vector3.up * 0.58f;
                }

                string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds", "Previews"));
                Directory.CreateDirectory(dir);
                var views = new System.Collections.Generic.List<(Vector3 pos, Vector3 look, float fov)>();
                void Rel(Vector3 off, Vector3 look, float fov) =>
                    views.Add((car.position + car.rotation * off, car.position + car.rotation * look, fov));
                Rel(new Vector3(0f, 2.6f, -7.5f), new Vector3(0, 1.0f, 6f), 58f);
                Rel(new Vector3(0.36f, 0.86f, -0.12f), new Vector3(0.36f, 0.70f, 30f), 70f);
                Rel(new Vector3(-3.4f, 1.1f, 5.5f), new Vector3(0, 0.7f, 0), 50f);
                Rel(new Vector3(4.2f, 1.5f, -4.5f), new Vector3(0, 0.8f, 0.5f), 50f);
                Rel(new Vector3(-40f, 60f, -120f), new Vector3(0, 0, 160f), 55f);
                Rel(new Vector3(60f, 260f, -420f), new Vector3(0, 0, 300f), 50f);

                // The largest crossings, seen from beside the stream.
                GameObject bridgesRoot = GameObject.Find("Bridges");
                if (bridgesRoot)
                {
                    var spans = new System.Collections.Generic.List<Bounds>();
                    foreach (Transform b in bridgesRoot.transform)
                    {
                        spans.Add(b.GetComponent<MeshRenderer>().bounds);
                    }

                    spans.Sort((x, y) => y.size.sqrMagnitude.CompareTo(x.size.sqrMagnitude));
                    for (int i = 0; i < Mathf.Min(4, spans.Count); i++)
                    {
                        Bounds s = spans[i];
                        Vector3 across = s.size.x > s.size.z ? Vector3.forward : Vector3.right;
                        float back = Mathf.Max(s.size.x, s.size.z) * 0.9f + 7f;
                        Vector3 eye = s.center + across * back;
                        eye.y = Mathf.Max(s.max.y + 1.5f, Ground.Height(eye, s.max.y) + 1.7f);
                        views.Add((eye, s.center, 55f));
                    }
                }

                // Eye-level points on the roads, nearest first, taking one every so often so they spread out from the start.
                var points = new System.Collections.Generic.List<(Vector3 p, Vector3 fwd)>();
                foreach (MeshFilter mf in GameObject.Find("Roads").GetComponentsInChildren<MeshFilter>())
                {
                    if (mf.name.StartsWith("Junction", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    Vector3[] v = mf.sharedMesh.vertices; // junctions are fans, not strips
                    for (int i = 0; i + 3 < v.Length; i += 2)
                    {
                        Vector3 a = mf.transform.TransformPoint((v[i] + v[i + 1]) * 0.5f);
                        Vector3 b = mf.transform.TransformPoint((v[i + 2] + v[i + 3]) * 0.5f);
                        if ((b - a).sqrMagnitude > 0.01f)
                        {
                            points.Add((a, (b - a).normalized));
                        }
                    }
                }
                points.Sort((x, y) => (x.p - car.position).sqrMagnitude.CompareTo((y.p - car.position).sqrMagnitude));
                Vector3 last = car.position;
                int taken = 0;
                float spacing = 70f;
                foreach (var pt in points)
                {
                    if (views.Count >= 20)
                    {
                        break;
                    }

                    bool far = true;
                    foreach (var v in views)
                    {
                        if ((v.pos - pt.p).sqrMagnitude < spacing * spacing)
                        {
                            far = false;
                            break;
                        }
                    }

                    if (!far || (pt.p - car.position).magnitude < 25f)
                    {
                        continue;
                    }

                    Vector3 fwd = taken % 2 == 0 ? pt.fwd : -pt.fwd;
                    Vector3 left = Vector3.Cross(fwd, Vector3.up);
                    Vector3 eye = pt.p + Vector3.up * 1.65f + left * 1.1f; // standing on the left side of the road, where traffic drives in India
                    views.Add((eye, eye + fwd * 40f + Vector3.down * 1.5f, 62f));
                    taken++;
                }

                var warm = NewTarget();
                cam.targetTexture = warm;
                cam.transform.position = views[0].pos;
                cam.Render();
                cam.Render();
                cam.targetTexture = null;
                for (int i = 0; i < views.Count; i++)
                {
                    cam.transform.position = views[i].pos;
                    cam.transform.LookAt(views[i].look);
                    cam.fieldOfView = views[i].fov;
                    cam.nearClipPlane = i == 1 ? 0.08f : 0.3f;
                    var rt = NewTarget();
                    cam.targetTexture = rt;
                    cam.Render();
                    RenderTexture.active = rt;
                    var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                    tex.Apply();
                    File.WriteAllBytes(Path.Combine(dir, $"tour_{i + 1:00}.png"), tex.EncodeToPNG());
                    cam.targetTexture = null;
                    RenderTexture.active = null;
                }
                Debug.Log("IDUKKI_TOUR_OK " + views.Count);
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

        /// <summary>
        /// Pictures of road junctions for review: the twelve largest built as one surface and every round patch, each seen from a
        /// standing height a few metres back along its longest side. Written to Builds/Previews/junction_NN.png.
        /// </summary>
        [MenuItem("Idukki/Build/Capture Junctions")]
        public static void CaptureJunctions()
        {
            Idukki.Editor.World.WorldScenes.OpenStart();
            _framesToWait = 8;
            EditorApplication.update += WaitThenJunctions;
        }

        static void WaitThenJunctions()
        {
            EditorApplication.QueuePlayerLoopUpdate();
            if (--_framesToWait > 0)
            {
                return;
            }

            EditorApplication.update -= WaitThenJunctions;
            try
            {
                var cam = Camera.main;
                foreach (var behaviour in cam.GetComponents<MonoBehaviour>())
                {
                    if (
                        behaviour.GetType().Namespace != null
                        && behaviour.GetType().Namespace.StartsWith("Idukki", StringComparison.Ordinal)
                    )
                    {
                        behaviour.enabled = false;
                    }
                }

                string dir = PreviewFolder;
                Directory.CreateDirectory(dir);
                foreach (string old in Directory.GetFiles(dir, "junction_*.png"))
                {
                    File.Delete(old);
                }

                var surfaces = new List<Bounds>();
                var patches = new List<Bounds>();
                foreach (MeshRenderer r in GameObject.Find("Roads").GetComponentsInChildren<MeshRenderer>())
                {
                    if (r.name == "Junction")
                    {
                        surfaces.Add(r.bounds);
                    }
                    else if (r.name.StartsWith("Junction", StringComparison.Ordinal))
                    {
                        patches.Add(r.bounds);
                    }
                }
                surfaces.Sort((x, y) => (y.size.x * y.size.z).CompareTo(x.size.x * x.size.z));
                if (surfaces.Count > 12)
                {
                    surfaces.RemoveRange(12, surfaces.Count - 12);
                }

                surfaces.AddRange(patches);
                var warm = NewTarget();
                cam.targetTexture = warm;
                cam.transform.position = surfaces[0].center + Vector3.up * 5f;
                cam.Render();
                cam.Render();
                cam.targetTexture = null;
                for (int i = 0; i < surfaces.Count; i++)
                {
                    Bounds b = surfaces[i];
                    Vector3 back = (b.size.x > b.size.z ? Vector3.right : Vector3.forward) * (Mathf.Max(b.size.x, b.size.z) * 0.5f + 7f);
                    Vector3 eye = b.center + back;
                    eye.y = Mathf.Max(b.max.y, Ground.Height(eye, b.max.y)) + 2.6f;
                    cam.transform.position = eye;
                    cam.transform.LookAt(b.center);
                    cam.fieldOfView = 62f;
                    cam.nearClipPlane = 0.3f;
                    var rt = NewTarget();
                    cam.targetTexture = rt;
                    cam.Render();
                    RenderTexture.active = rt;
                    var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                    tex.Apply();
                    File.WriteAllBytes(Path.Combine(dir, $"junction_{i + 1:00}.png"), tex.EncodeToPNG());
                    cam.targetTexture = null;
                    RenderTexture.active = null;
                    Debug.Log(
                        $"IDUKKI_JUNCTION_PICTURE {i + 1:00} {(i < surfaces.Count - patches.Count ? "surface" : "round patch")} at east "
                            + $"{b.center.x:0}, north {b.center.z:0}"
                    );
                }
                Debug.Log("IDUKKI_JUNCTION_PICTURES_OK " + surfaces.Count);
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
    }
}
