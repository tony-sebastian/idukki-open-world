using UnityEngine;

namespace Idukki.World
{
    /// <summary>
    /// Ground height queries. A scene holds more than one terrain (the detailed play area and the low-detail backdrop under and
    /// around it), so never use Terrain.activeTerrain: ask here, which returns the highest terrain surface at a point.
    /// </summary>
    public static class Ground
    {
        public static bool TryHeight(Vector3 position, out float height)
        {
            height = float.MinValue; bool found = false;
            foreach (Terrain t in Terrain.activeTerrains)
            {
                Vector3 local = position - t.transform.position, size = t.terrainData.size;
                if (local.x < 0f || local.z < 0f || local.x > size.x || local.z > size.z) continue;
                float h = t.SampleHeight(position) + t.transform.position.y;
                if (h > height) { height = h; found = true; }
            }
            return found;
        }

        public static float Height(Vector3 position, float fallback = 0f) => TryHeight(position, out float h) ? h : fallback;
    }
}
