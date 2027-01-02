using OpenWorld.World;
using UnityEngine;
using StringComparison = System.StringComparison;

namespace Idukki.Editor.Build
{
    public static partial class PreviewCapture
    {
        static void Rivers(System.Action<Vector3, Quaternion, float, string> draw)
        {
            int n = 0;
            foreach (MeshCollider bridge in InOrder(Object.FindObjectsByType<MeshCollider>()))
            {
                RiverUnder(bridge, ref n, draw);
            }
        }

        static void RiverUnder(MeshCollider bridge, ref int n, System.Action<Vector3, Quaternion, float, string> draw)
        {
            if (!bridge.name.StartsWith("Bridge ", StringComparison.Ordinal) || n >= 4)
            {
                return;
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
                return;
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
            var view = cam.GetComponent<OpenWorld.Rendering.UnderwaterView>();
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
    }
}
