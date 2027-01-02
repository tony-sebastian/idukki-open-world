using UnityEngine;

namespace OpenWorld.World
{
    /// <summary>Whether the player can see a place: what appears or vanishes must not do it before his eyes.</summary>
    public static class InView
    {
        const float SeesAsFarAs = 0.6f; // from the middle of the picture, in pictures: a little beyond its edge
        const float ManHigh = 1.6f;
        const float NearIt = 3f;

        public static bool Sees(Vector3 at)
        {
            Camera eye = Camera.main;
            if (!eye || !InThePicture(eye.WorldToViewportPoint(at + Vector3.up)))
            {
                return false;
            }

            bool hidden = Physics.Linecast(
                eye.transform.position,
                at + Vector3.up * ManHigh,
                out RaycastHit hit,
                ~0,
                QueryTriggerInteraction.Ignore
            );
            return !hidden || (hit.point - at).sqrMagnitude < NearIt * NearIt;
        }

        /// <summary>How far a place is from the eye of the player, in metres; 0 without one.</summary>
        public static float Away(Vector3 at)
        {
            Camera eye = Camera.main;
            return eye ? Vector3.Distance(eye.transform.position, at) : 0f;
        }

        static bool InThePicture(Vector3 v) => v.z > 0f && Mathf.Abs(v.x - 0.5f) <= SeesAsFarAs && Mathf.Abs(v.y - 0.5f) <= SeesAsFarAs;
    }
}
