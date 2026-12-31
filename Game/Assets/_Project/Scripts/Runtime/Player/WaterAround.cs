using Idukki.World;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>What the body needs to know of the water round a person, asked of the engine and handed to the rules as numbers.</summary>
    public static class WaterAround
    {
        const float Deepest = 40f;

        /// <summary>How deep the water is at a place: from its surface to the ground under it. 0 where there is no water.</summary>
        public static float Depth(Vector3 at)
        {
            if (!WaterMap.Find(at, out float surface))
            {
                return 0f;
            }
            // Something solid between there and the water (a jetty, a bridge, a rock): there is no water to go into at that place.
            float over = at.y - surface;
            if (over > 0.05f && Physics.Raycast(at + Vector3.up * 0.3f, Vector3.down, over + 0.3f, ~0, QueryTriggerInteraction.Ignore))
            {
                return 0f;
            }

            var top = new Vector3(at.x, surface, at.z);
            bool bed = Physics.Raycast(top, Vector3.down, out RaycastHit ground, Deepest, ~0, QueryTriggerInteraction.Ignore);
            return bed ? ground.distance : Deepest;
        }

        /// <summary>
        /// Where a person's feet are when he floats at a place: so far under the surface that he swims at once. The place itself
        /// where there is no water.
        /// </summary>
        public static Vector3 Afloat(Vector3 at)
        {
            return WaterMap.Find(at, out float surface) ? new Vector3(at.x, surface - Rules.Water.Wading.SwimDepth - 0.1f, at.z) : at;
        }

        /// <summary>The water where a person will be in a moment, going as he goes: about where a jump begun now comes down.</summary>
        public static float DepthAhead(Vector3 at, Vector3 velocity, float seconds = 0.7f)
        {
            Vector3 along = new Vector3(velocity.x, 0f, velocity.z) * seconds;
            return Depth(at + along);
        }
    }
}
