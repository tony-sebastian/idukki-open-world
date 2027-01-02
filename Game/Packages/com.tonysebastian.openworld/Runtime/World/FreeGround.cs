using System.Linq;
using UnityEngine;

namespace OpenWorld.World
{
    /// <summary>
    /// Where somebody can be set down near a place: on the ground, not on a roof, in a house, on a tree or a vehicle, but at the nearest free spot; on the
    /// water where there is water.
    /// </summary>
    public static class FreeGround
    {
        const float High = 3000f;
        const float LooksWithin = 40f;
        const float LessChoosyFrom = 30f; // rather a tight place than none
        const float Steepest = 0.6f;

        /// <param name="room">Half the width that has to be free, in metres.</param>
        public static Vector3 Near(Vector3 at, float room)
        {
            for (float r = 0f; r < LooksWithin; r += 2f)
            {
                int spots = r < 1f ? 1 : 10;
                for (int k = 0; k < spots; k++)
                {
                    float a = k * Mathf.PI * 2f / spots;
                    var over = new Vector3(at.x + Mathf.Cos(a) * r, High, at.z + Mathf.Sin(a) * r);
                    if (!Below(over, out RaycastHit hit) || !IsGround(hit))
                    {
                        continue;
                    }

                    Vector3 feet = hit.point + Vector3.up * 0.03f;
                    if (WaterMap.Find(feet, out float level) && level > feet.y)
                    {
                        return new Vector3(feet.x, level, feet.z);
                    }

                    if (r > LessChoosyFrom || IsFree(feet, room))
                    {
                        return feet;
                    }
                }
            }

            return Bare(at);
        }

        // What he would come down on, himself left out.
        static bool Below(Vector3 over, out RaycastHit hit)
        {
            hit = Physics
                .RaycastAll(over, Vector3.down, High * 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                .Where(h => h.collider is not CharacterController)
                .OrderBy(h => h.distance)
                .FirstOrDefault();
            return hit.collider;
        }

        static bool IsGround(RaycastHit hit)
        {
            bool aTree =
                hit.collider is TerrainCollider
                && hit.collider.TryGetComponent(out Terrain t)
                && hit.point.y > t.SampleHeight(hit.point) + t.transform.position.y + 0.5f;
            return !aTree
                && hit.normal.y >= Steepest
                && !hit.collider.GetComponentInParent<Rigidbody>()
                && !Under(hit.collider.transform, "Buildings")
                && !Under(hit.collider.transform, "Homes");
        }

        static bool IsFree(Vector3 feet, float room) =>
            !Physics.CheckCapsule(
                feet + Vector3.up * (room + 0.35f),
                feet + Vector3.up * (room + 1.4f),
                room,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore
            );

        // The height of the land alone, when nothing better is found.
        static Vector3 Bare(Vector3 at)
        {
            float height = Terrain
                .activeTerrains.Where(t => Holds(t, at))
                .Select(t => t.SampleHeight(at) + t.transform.position.y)
                .DefaultIfEmpty(1f)
                .Max();
            return new Vector3(at.x, height + 0.1f, at.z);
        }

        static bool Holds(Terrain t, Vector3 at)
        {
            Vector3 d = at - t.transform.position;
            return d.x >= 0f && d.z >= 0f && d.x <= t.terrainData.size.x && d.z <= t.terrainData.size.z;
        }

        static bool Under(Transform t, string name)
        {
            for (; t; t = t.parent)
            {
                if (t.name == name)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
