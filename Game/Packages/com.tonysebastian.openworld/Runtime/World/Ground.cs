using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OpenWorld.World
{
    /// <summary>
    /// Ground height queries. A scene holds more than one terrain (the detailed play area and the low-detail backdrop under and
    /// around it), so never use Terrain.activeTerrain: ask here, which returns the highest terrain surface at a point.
    /// </summary>
    public static partial class Ground
    {
        [AutoStaticsCleanup]
        static readonly List<Terrain> Squares = new List<Terrain>();

        /// <summary>The ground's squares that are there now. The list is one and the same each time: Terrain.activeTerrains makes a new one whenever it is
        /// asked.</summary>
        public static List<Terrain> There()
        {
            Terrain.GetActiveTerrains(Squares);
            return Squares;
        }

        public static bool TryHeight(Vector3 position, out float height)
        {
            height = float.MinValue;
            bool found = false;
            foreach (Terrain t in There())
            {
                Vector3 local = position - t.transform.position;
                Vector3 size = t.terrainData.size;
                if (local.x < 0f || local.z < 0f || local.x > size.x || local.z > size.z)
                {
                    continue;
                }

                float h = t.SampleHeight(position) + t.transform.position.y;
                if (h > height)
                {
                    height = h;
                    found = true;
                }
            }
            return found;
        }

        static readonly RaycastHit[] Under = new RaycastHit[8];

        /// <summary>
        /// What is underfoot, for the sound of a step: Water, Tarmac, Gravel (earth roads), Soil, Leaves, Grass or Concrete (floors, bridges, steps).
        /// </summary>
        static string KindOfBuilt(Collider on)
        {
            // Every loaded square has roads of its own, so the parents are asked, not one object.
            bool road = false;
            for (Transform t = on.transform; t && !road; t = t.parent)
            {
                road = t.name == "Roads";
            }

            if (!road)
            {
                return "Concrete";
            }

            var look = on.GetComponentInChildren<Renderer>(); // a long road is seen in pieces, which hang on it
            return look && look.sharedMaterial && look.sharedMaterial.name.Contains("Asphalt") ? "Tarmac" : "Gravel";
        }

        static string KindOfEarth(Terrain terrain, Vector3 feet)
        {
            // The four layers of the terrain, in TerrainBuilder's order: leaf litter, mud with seedlings, grass, laterite.
            TerrainData data = terrain.terrainData;
            Vector3 local = feet - terrain.transform.position;
            int res = data.alphamapResolution;
            float[,,] mix = data.GetAlphamaps(
                Mathf.Clamp((int)(local.x / data.size.x * res), 0, res - 1),
                Mathf.Clamp((int)(local.z / data.size.z * res), 0, res - 1),
                1,
                1
            );
            int most = 0;
            for (int i = 1; i < mix.GetLength(2); i++)
            {
                if (mix[0, 0, i] > mix[0, 0, most])
                {
                    most = i;
                }
            }

            return most switch
            {
                0 => "Leaves",
                2 => "Grass",
                _ => "Soil",
            };
        }

        public static string Kind(Vector3 feet, float waterDepth)
        {
            if (waterDepth > 0.04f)
            {
                return "Water";
            }

            int n = Physics.RaycastNonAlloc(feet + Vector3.up * 0.5f, Vector3.down, Under, 1.2f, ~0, QueryTriggerInteraction.Ignore);
            Collider on = null;
            float best = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (Under[i].distance < best && !(Under[i].collider is CharacterController) && !Under[i].collider.attachedRigidbody)
                {
                    best = Under[i].distance;
                    on = Under[i].collider;
                }
            }

            if (!on)
            {
                return "Soil";
            }

            if (!(on is TerrainCollider))
            {
                return KindOfBuilt(on);
            }

            return KindOfEarth(on.GetComponent<Terrain>(), feet);
        }

        public static float Height(Vector3 position, float fallback = 0f) => TryHeight(position, out float h) ? h : fallback;
    }
}
