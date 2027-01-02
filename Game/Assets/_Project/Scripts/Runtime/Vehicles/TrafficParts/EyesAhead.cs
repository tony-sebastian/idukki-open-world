using Idukki.Rules.Vehicles;
using UnityEngine;

namespace Idukki.Vehicles
{
    /// <summary>What stands or goes before a driver, within the distance he needs to stop. The road itself and what grows beside it do not count.</summary>
    sealed class EyesAhead
    {
        const float NothingThere = 99f;
        const float GroundRatherThanAThing = 0.5f;
        const float GoesWithHim = 0.8f;
        const float FacesHim = -0.3f;

        readonly RaycastHit[] _seen = new RaycastHit[40];
        readonly Rigidbody _body;
        readonly Transform _it;
        readonly float _halfLength;
        readonly float _halfWidth;
        Collider _before;

        public EyesAhead(Rigidbody body, float halfLength, float halfWidth)
        {
            _body = body;
            _it = body.transform;
            _halfLength = halfLength;
            _halfWidth = halfWidth;
        }

        /// <summary>Metres free before the nose.</summary>
        public float Clear { get; private set; } = NothingThere;

        /// <summary>What is there is driven, and comes towards him.</summary>
        public bool Meets { get; private set; }

        /// <summary>What it is, for a log.</summary>
        public string Before => _before ? _before.name : "nothing";

        public void Forget()
        {
            Clear = NothingThere;
            _before = null;
        }

        /// <param name="spot">Where he steers for.</param>
        public void Look(Vector3 spot, float speed)
        {
            Forget();
            Meets = false;
            Vector3 from = _it.TransformPoint(new Vector3(0f, 0.35f, _halfLength * 0.5f));
            Vector3 way = spot - _it.position;
            way.y = _it.forward.y * way.magnitude;
            float far = AtTheWheel.Looks(speed, _halfLength);
            int n = Physics.SphereCastNonAlloc(from, _halfWidth * 0.8f, way.normalized, _seen, far, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (Counts(_seen[i]))
                {
                    Note(_seen[i].distance, _seen[i].collider);
                }
            }
        }

        // Walls and trees are beside the road, and his line keeps him off them.
        bool Counts(RaycastHit hit)
        {
            Rigidbody other = hit.collider.attachedRigidbody;
            bool moves = other ? other != _body : hit.collider is CharacterController;
            return moves && hit.distance > 0f && hit.normal.y <= GroundRatherThanAThing;
        }

        void Note(float distance, Collider what)
        {
            Rigidbody other = what.attachedRigidbody;
            float along = other && !other.isKinematic ? Vector3.Dot(other.linearVelocity, _it.forward) : 0f;
            float gap = distance - _halfLength * 0.5f + Mathf.Max(0f, along) * GoesWithHim;
            if (gap >= Clear)
            {
                return;
            }

            Clear = gap;
            _before = what;
            Meets = other && ComesTowards(other);
        }

        // Somebody drives it, the other way. One that is parked facing him is only a thing.
        bool ComesTowards(Rigidbody other)
        {
            bool driven = other.TryGetComponent(out VehicleInput input) && input.enabled;
            return driven && Vector3.Dot(other.transform.forward, _it.forward) < FacesHim;
        }
    }
}
