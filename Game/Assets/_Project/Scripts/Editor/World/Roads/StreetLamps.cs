using Idukki.Editor.Art;
using Idukki.Planning;
using OpenWorld.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    /// <summary>Street lamps: an arm over the road and a flat lamp at its end, on the posts of the electricity board in every village and town
    /// (ElectricLines). World/NightLights makes them burn.</summary>
    public static partial class StreetLamps
    {
        const float High = 6.4f;
        const float Arm = 1.5f;

        /// <summary>The glass of the lamps, one material for all.</summary>
        public static Material Glass() => MaterialLibrary.Plain("M_Street_Lamp", new Color(0.80f, 0.80f, 0.76f), 0.6f, 0f, Color.black);

        /// <summary>The arm and the lamp, for a post that is there already; one for all.</summary>
        public static Mesh ArmShape() => new LampShape().Run();

        /// <summary>Hangs a lamp on a post of the electricity board (ElectricLines).</summary>
        /// <param name="road">The way from the post to the road.</param>
        public static void Hang(Mesh arm, Vector3 foot, Vector3 road, Transform root)
        {
            var go = new GameObject("Street Lamp");
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(foot, Quaternion.LookRotation(road));
            go.AddComponent<MeshFilter>().sharedMesh = arm;
            var draw = go.AddComponent<MeshRenderer>();
            draw.sharedMaterials = new[]
            {
                MaterialLibrary.Plain("M_Street_Lamp_Arm", new Color(0.36f, 0.37f, 0.38f), 0.4f, 0.6f),
                Glass(),
            };
            draw.shadowCastingMode = ShadowCastingMode.Off;
            go.AddComponent<StreetLamp>().Configure(new Vector3(0f, High - 0.02f, Arm + 0.1f));
            var lod = go.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(0.012f, new Renderer[] { draw }) });
            lod.RecalculateBounds();
        }

        /// <summary>Whether a place is before the gateway of a house with a yard, where a vehicle comes out. (One stood in the middle of his own: PROBLEMS
        /// P-0050.)</summary>
        internal static bool InAGateway(WorldBuild build, Vector2 q)
        {
            foreach (Site site in build.Sites)
            {
                if (!site.Home.HasValue)
                {
                    continue;
                }

                Vector3 at = Quaternion.Euler(0f, -site.Yaw, 0f) * new Vector3(q.x - site.P.x, 0f, q.y - site.P.y);
                if (Mathf.Abs(at.x) < HomePlots.HalfWidth - 0.5f && at.z > HomePlots.Gate - 1f && at.z < HomePlots.Gate + 8f)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
