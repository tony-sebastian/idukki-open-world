using OpenWorld.Rules.OnFoot;
using UnityEngine;

namespace OpenWorld.Player
{
    /// <summary>
    /// Finds something he could climb: up onto it, or over it if it is thin (a parapet, a railing, a boundary wall). What can be climbed at all is a rule
    /// (Rules/OnFoot/ClimbOver); here the world is felt for it.
    /// </summary>
    public static class ClimbSearch
    {
        const float ThinWall = 0.6f;
        const QueryTriggerInteraction NoTriggers = QueryTriggerInteraction.Ignore;

        static readonly float[] FeelsAt = { 0.35f, 0.75f, 1.2f, 1.7f };

        /// <summary>Where the top is, where he ends up, and how high it is. False if there is nothing, or no room.</summary>
        public static bool Find(CharacterController body, Vector3 way, out Vector3 top, out Vector3 to, out float height)
        {
            top = to = default;
            height = 0f;
            way.y = 0f;
            way.Normalize();
            Vector3 feet = body.transform.position;
            if (!Wall(feet, way, body.radius + 0.75f, out RaycastHit wall))
            {
                return false;
            }

            Vector3 lip = new Vector3(wall.point.x, feet.y + ClimbOver.Highest + 0.25f, wall.point.z) + way * 0.10f;
            if (!Physics.Raycast(lip, Vector3.down, out RaycastHit edge, ClimbOver.Highest + 0.25f, ~0, NoTriggers) || edge.normal.y < 0.7f)
            {
                return false;
            }

            height = edge.point.y - feet.y;
            if (!ClimbOver.CanBeClimbed(height))
            {
                return false;
            }

            bool overhead = Physics.Raycast(feet + Vector3.up, Vector3.up, height + 0.75f, ~0, NoTriggers);
            if (overhead)
            {
                return false;
            }

            // Does the top go on, or is there nothing behind it? Over a thin wall he goes on down the other side.
            var rim = new Vector3(wall.point.x, edge.point.y, wall.point.z);
            Vector3 beyond = rim + way * (ThinWall + body.radius);
            bool thin = !Physics.Raycast(beyond + Vector3.up * 0.4f, Vector3.down, 0.7f, ~0, NoTriggers);
            top = rim - way * 0.12f;
            to = thin ? beyond + Vector3.up * 0.06f : rim + Vector3.up * 0.03f + way * (body.radius + 0.12f);
            Vector3 low = to + Vector3.up * (body.radius + 0.1f);
            Vector3 high = to + Vector3.up * (body.height - body.radius);
            return !Physics.CheckCapsule(low, high, body.radius * 0.85f, ~0, NoTriggers);
        }

        // The nearest upright thing before him, felt for from the shin to the head; not a moving vehicle.
        static bool Wall(Vector3 feet, Vector3 way, float reach, out RaycastHit wall)
        {
            wall = default;
            bool found = false;
            foreach (float at in FeelsAt)
            {
                if (!Physics.Raycast(feet + Vector3.up * at, way, out RaycastHit hit, reach, ~0, NoTriggers))
                {
                    continue;
                }

                bool upright = hit.normal.y < 0.55f && hit.collider is not CharacterController;
                if (!upright || (found && hit.distance >= wall.distance))
                {
                    continue;
                }

                wall = hit;
                found = true;
            }

            bool moves = found && wall.rigidbody && wall.rigidbody.linearVelocity.sqrMagnitude > 1f;
            return found && !moves;
        }
    }
}
