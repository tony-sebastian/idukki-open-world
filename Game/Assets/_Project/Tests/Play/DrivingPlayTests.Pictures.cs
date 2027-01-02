using System.Collections;
using System.Linq;
using OpenWorld.World;
using UnityEngine;

namespace Idukki.Tests.Play
{
    public sealed partial class DrivingPlayTests
    {
        // A picture for the eye, taken by a camera of its own: Builds/Previews/look_<name>.png.
        static IEnumerator ShowMe(string name, Vector3 from, Vector3 to)
        {
            yield return null;
            Camera eye = AnEye(from, to);
            // Nobody is in the picture of the game's own camera here, and who is not seen is not animated: for this picture everybody near is. It is taken when
            // everything has been put in its place for the frame.
            Animator[] near = Object.FindObjectsByType<Animator>().Where(a => (a.transform.position - to).sqrMagnitude < 900f).ToArray();
            AnimatorCullingMode[] was = near.Select(a => a.cullingMode).ToArray();
            foreach (Animator a in near)
            {
                a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }

            yield return null;
            yield return null;
            var last = eye.gameObject.AddComponent<LastOfAll>();
            last.Do = () =>
            {
                eye.Render();
                eye.Render();
            };
            while (last.Do != null)
            {
                yield return null;
            }

            for (int i = 0; i < near.Length; i++)
            {
                if (near[i])
                {
                    near[i].cullingMode = was[i];
                }
            }

            Saved(eye.targetTexture, name);
            Object.Destroy(eye.targetTexture);
            eye.targetTexture = null;
            Object.Destroy(eye.gameObject);
        }

        // As the game's camera sees, with what that does under water.
        static Camera AnEye(Vector3 from, Vector3 to)
        {
            var eye = new GameObject("Eye").AddComponent<Camera>();
            eye.CopyFrom(Camera.main);
            eye.cullingMask = ~0;
            eye.clearFlags = CameraClearFlags.Skybox;
            eye.fieldOfView = 55f;
            eye.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
            eye.enabled = false;
            if (Camera.main.TryGetComponent(out OpenWorld.Rendering.UnderwaterView lens))
            {
                var own = eye.gameObject.AddComponent<OpenWorld.Rendering.UnderwaterView>();
                own.CopyFrom(lens);
                own.Look(WaterMap.Find(from, out Water w) ? w.Surface : float.NegativeInfinity);
            }

            eye.targetTexture = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            return eye;
        }

        static void Saved(RenderTexture seen, string name)
        {
            RenderTexture.active = seen;
            var t = new Texture2D(seen.width, seen.height, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, seen.width, seen.height), 0, 0);
            RenderTexture.active = null;
            string dir = System.IO.Path.Combine(Application.dataPath, "../../Builds/Previews");
            System.IO.Directory.CreateDirectory(dir);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "look_" + name + ".png"), t.EncodeToPNG());
            Object.Destroy(t);
        }
    }

    /// <summary>Does something once at the very end of a frame's LateUpdate.</summary>
    [DefaultExecutionOrder(32000)]
    public sealed class LastOfAll : MonoBehaviour
    {
        public System.Action Do;

        void LateUpdate()
        {
            Do?.Invoke();
            Do = null;
        }
    }
}
