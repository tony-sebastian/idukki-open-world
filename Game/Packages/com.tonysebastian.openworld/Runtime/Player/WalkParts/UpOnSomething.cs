using OpenWorld.Core;
using OpenWorld.Rules.OnFoot;
using UnityEngine;

namespace OpenWorld.Player
{
    /// <summary>He climbs up onto something, or over it if it is thin (Rules/OnFoot/UpAndOver; found by ClimbSearch).</summary>
    sealed class UpOnSomething
    {
        const float GoesOnAt = 1.2f;

        readonly ManAfoot _he;
        UpAndOver _climb;

        public UpOnSomething(ManAfoot he) => _he = he;

        /// <summary>The way he faces.</summary>
        public Vector3 Way { get; private set; }

        public float Height => _climb?.Height ?? 0f;

        public float Seconds => _climb?.Seconds ?? 0f;

        /// <summary>Whether something can be climbed that way, from where he stands or swims.</summary>
        public bool Find(Vector3 way, out Vector3 top, out Vector3 to, out float height)
        {
            top = to = default;
            height = 0f;
            bool may = _he.Body.isGrounded || _he.Course.Now == Doing.Swimming;
            return may && ClimbSearch.Find(_he.Body, way, out top, out to, out height);
        }

        public bool Begin(Vector3 way)
        {
            if (!Find(way, out Vector3 top, out Vector3 to, out float height))
            {
                return false;
            }

            _climb = new UpAndOver(_he.It.position.ToRule(), top.ToRule(), to.ToRule(), height);
            Way = way;
            _he.Course.Climbs();
            _he.Velocity = Vector3.zero;
            return true;
        }

        /// <summary>Returns whether he is up.</summary>
        public bool Step(float dt)
        {
            _he.Place(_climb.Step(dt).ToEngine());
            if (!_climb.Done)
            {
                return false;
            }

            _he.Course.IsUp();
            _he.Velocity = Way * GoesOnAt;
            return true;
        }
    }
}
