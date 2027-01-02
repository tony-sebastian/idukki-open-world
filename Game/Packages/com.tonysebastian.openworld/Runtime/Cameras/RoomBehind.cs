using UnityEngine;

namespace OpenWorld.Cameras
{
    /// <summary>
    /// How far a camera can go from somebody before something is in the way. Everything on the way is asked for, not only the first thing: the first was often
    /// his own body, and then a wall behind it was not seen (P-0108).
    /// </summary>
    sealed class RoomBehind
    {
        readonly RaycastHit[] _hits = new RaycastHit[16];

        public float Clear(Vector3 from, Vector3 way, float arm, float radius, Transform but)
        {
            int count = Physics.SphereCastNonAlloc(from, radius, way, _hits, arm, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                RaycastHit h = _hits[i];
                if (h.distance > 0f && !h.collider.transform.IsChildOf(but))
                {
                    arm = Mathf.Min(arm, h.distance);
                }
            }

            return arm;
        }
    }
}
