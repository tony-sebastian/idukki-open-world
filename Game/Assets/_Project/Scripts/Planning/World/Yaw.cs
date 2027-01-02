using UnityEngine;

namespace Idukki.Planning
{
    /// <summary>A turn about the upright: the only one that a plan needs. <c>Quaternion.Euler</c> cannot be had without the engine running.</summary>
    public static class Yaw
    {
        /// <param name="degrees">From north towards east.</param>
        public static Quaternion Of(float degrees)
        {
            float half = degrees * Mathf.Deg2Rad * 0.5f;
            return new Quaternion(0f, Mathf.Sin(half), 0f, Mathf.Cos(half));
        }
    }
}
