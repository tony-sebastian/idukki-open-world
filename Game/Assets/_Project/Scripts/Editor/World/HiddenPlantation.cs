using System;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// A marijuana plantation somewhere in the forest (the owner's wish): a clearing far from every road, rows of plants, a camp under a tarpaulin. It is
    /// scenery to be come upon. No sign
    /// points to it, and the map does not show it to the player. There is one, always at the same place, found from the map itself: deep in trees, away from
    /// roads and water, on ground that is not too steep.
    /// </summary>
    public static partial class HiddenPlantation
    {
        public const float Clearing = 24f;
        const float Step = 96f;
        const float FromRoads = 240f;
        const float Furthest = 9000f;

        /// <summary>Its middle, in metres of the world.</summary>
        public static Vector2? Find(WorldPlan plan) => new Search(plan).Run();

        /// <summary>Rows of plants, with gaps, and room for the camp at one side.</summary>
        public static void Plant(WorldBuild build, Vector2 middle, Action<string, Vector2> add, Func<float> chance)
        {
            Vector2 camp = CampAt(build, middle);
            for (float z = -16f; z <= 16f; z += 1.9f)
            {
                for (float x = -20f; x <= 20f; x += 1.35f)
                {
                    var o = new Vector2(x + (chance() - 0.5f) * 0.5f, z + (chance() - 0.5f) * 0.35f);
                    if (new Vector2(o.x / 20f, o.y / 16f).magnitude > 0.96f || (middle + o - camp).magnitude < 5f || chance() < 0.07f)
                    {
                        continue;
                    }

                    add("Plant_Cannabis_A", middle + o);
                }
            }
        }

        // The levellest spot along the edge.
        static Vector2 CampAt(WorldBuild build, Vector2 middle)
        {
            Vector2 best = middle;
            float least = float.MaxValue;
            for (int k = 0; k < 24; k++)
            {
                float a = k * Mathf.PI / 12f;
                Vector2 p = middle + new Vector2(Mathf.Cos(a) * 15f, Mathf.Sin(a) * 12f);
                float s =
                    build.Ground.SlopeDegrees(p)
                    + build.Ground.SlopeDegrees(p + Vector2.right * 1.5f)
                    + build.Ground.SlopeDegrees(p + Vector2.up * 1.5f);
                if (s < least)
                {
                    least = s;
                    best = p;
                }
            }
            return best;
        }

        /// <summary>The camp, and the place marked for the checking teleport.</summary>
        public static void Build(WorldBuild build)
        {
            if (build.Hidden is not { } middle)
            {
                return;
            }

            Vector2 p = CampAt(build, middle);
            var root = new GameObject("Hidden Plantation").transform;
            root.position = new Vector3(p.x, build.Ground.Sample(p), p.y);
            root.rotation = Quaternion.Euler(0f, 220f, 0f);
            Renderer draw = Bazaar.Model(root, "Camp");
            var group = root.gameObject.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(0.03f, new[] { draw }) });
            group.RecalculateBounds();
        }
    }
}
