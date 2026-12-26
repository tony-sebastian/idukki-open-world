using UnityEngine;

namespace Idukki.UI
{
    /// <summary>
    /// Where a place in the world falls on the map picture. The map covers the playable ground from (0, 0) to (size.x, size.y) metres,
    /// drawn with north up at one map unit per metre, so east is right and north is the top.
    /// </summary>
    public static class MapProjection
    {
        /// <summary>World position to map position, in metres from the map's top-left corner (x right, y down).</summary>
        public static Vector2 ToMap(Vector3 world, Vector2 size) => new Vector2(world.x, size.y - world.z);

        /// <summary>Compass heading (0 north, 90 east) of a direction on the ground.</summary>
        public static float Heading(Vector3 forward) => Mathf.Repeat(Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg, 360f);

        /// <summary>
        /// Where a compass point sits on the rim of a map that is turned so <paramref name="viewHeading"/> is up: an offset from the
        /// centre, x right and y down. North is at the top only when the view faces north.
        /// </summary>
        public static Vector2 OnRim(float compassDegrees, float viewHeading, float radius)
        {
            float a = (compassDegrees - viewHeading) * Mathf.Deg2Rad; return new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * radius;
        }
    }
}
