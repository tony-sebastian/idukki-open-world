using System.Collections.Generic;
using System.IO;
using OpenWorld.World;
using UnityEngine;
using StringComparison = System.StringComparison;

namespace Idukki.Editor.Build
{
    public static partial class PreviewCapture
    {
        static void TakeJunctions()
        {
            Camera cam = StillCamera();
            Directory.CreateDirectory(PreviewFolder);
            foreach (string old in Directory.GetFiles(PreviewFolder, "junction_*.png"))
            {
                File.Delete(old);
            }

            (List<Bounds> surfaces, int patches) = JunctionsToSee();
            WarmUp(cam, surfaces[0].center + Vector3.up * 5f);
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
                Save(cam, Path.Combine(PreviewFolder, $"junction_{i + 1:00}.png"));
                Debug.Log(
                    $"IDUKKI_JUNCTION_PICTURE {i + 1:00} {(i < surfaces.Count - patches ? "surface" : "round patch")} at east "
                        + $"{b.center.x:0}, north {b.center.z:0}"
                );
            }
            Debug.Log("IDUKKI_JUNCTION_PICTURES_OK " + surfaces.Count);
        }

        /// <summary>The twelve largest that are built as one surface, then every round patch.</summary>
        static (List<Bounds> surfaces, int patches) JunctionsToSee()
        {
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
            return (surfaces, patches.Count);
        }
    }
}
