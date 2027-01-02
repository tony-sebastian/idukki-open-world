using Idukki.Planning;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// A marijuana plantation somewhere in the forest (the owner's wish): a clearing far from every road, rows of plants, a camp under a tarpaulin. It is
    /// scenery to be come upon. No sign
    /// points to it, and the map does not show it to the player. There is one, always at the same place, found from the map itself: deep in trees, away from
    /// roads and water, on ground that is not too steep.
    /// </summary>
    public static class HiddenPlantation
    {
        /// <summary>The camp, and the place marked for the checking teleport.</summary>
        public static void Build(WorldBuild build)
        {
            if (build.Hidden is not { } middle)
            {
                return;
            }

            Vector2 p = PlantationPlace.CampAt(build, middle);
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
