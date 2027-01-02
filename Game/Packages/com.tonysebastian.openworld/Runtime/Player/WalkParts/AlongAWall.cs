using OpenWorld.Core;
using OpenWorld.Rules.OnFoot;
using UnityEngine;

namespace OpenWorld.Player
{
    /// <summary>A few steps along a wall in the air, and off it with a kick (Rules/OnFoot/Acrobatics).</summary>
    sealed class AlongAWall
    {
        const float Reach = 0.62f;
        const float Further = 0.15f; // once on it he does not lose it at the first unevenness

        static readonly float[] Sides = { 1f, -1f };

        readonly ManAfoot _he;
        readonly float _gravity;
        Vector3 _normal;

        public AlongAWall(ManAfoot he, float gravity)
        {
            _he = he;
            _gravity = gravity;
        }

        /// <summary>Takes to the wall beside him, if there is one that suits.</summary>
        public void Find()
        {
            Vector3 on = _he.Flat.normalized;
            Vector3 right = Vector3.Cross(Vector3.up, on);
            foreach (float side in Sides)
            {
                bool there = Beside(right * side, 0f, out RaycastHit wall);
                if (!there || !Acrobatics.CanRunAlong(wall.normal.y, wall.rigidbody, Vector3.Dot(on, wall.normal)))
                {
                    continue;
                }

                _normal = wall.normal;
                _he.Course.RunsAlongAWall(side);
                _he.Rises(Mathf.Max(_he.Velocity.y, Acrobatics.WallRunLift));
                return;
            }
        }

        /// <summary>One step along it, or the kick off it. Returns the weight of a footfall, 0 for none.</summary>
        public float Step(bool jump, Footfalls feet, float dt)
        {
            float pace = _he.Flat.magnitude;
            Vector3 along = Vector3.ProjectOnPlane(_he.Flat, _normal).normalized;
            if (jump)
            {
                _he.Velocity = Acrobatics.KickOff(along.ToRule(), _normal.ToRule()).ToEngine();
                _he.Course.KicksOff(); // and a flip is his again
                return 1f;
            }

            bool there = Beside(-_normal, Further, out RaycastHit wall);
            if (!_he.Course.GoesOnAlongIt(there, _he.Body.isGrounded, dt))
            {
                return 0f;
            }

            _normal = wall.normal;
            _he.Velocity = Acrobatics.AlongWall(along.ToRule(), _normal.ToRule(), pace, _he.Velocity.y, _gravity, dt).ToEngine();
            _he.Body.Move(_he.Velocity * dt);
            return feet.MoveAlongAWall(pace * dt);
        }

        bool Beside(Vector3 way, float further, out RaycastHit wall)
        {
            float reach = _he.Body.radius + Reach + further;
            return Physics.Raycast(_he.It.position + Vector3.up * 1.1f, way, out wall, reach, ~0, QueryTriggerInteraction.Ignore);
        }
    }
}
