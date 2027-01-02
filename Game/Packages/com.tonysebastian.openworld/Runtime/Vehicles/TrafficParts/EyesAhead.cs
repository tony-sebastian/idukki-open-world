using OpenWorld.Rules.Vehicles;
using UnityEngine;

namespace OpenWorld.Vehicles
{
    /// <summary>
    /// What stands or goes before a driver, within the distance he needs to stop, along his road and round its bend. The road itself and what grows beside it
    /// do not count.
    /// </summary>
    sealed class EyesAhead
    {
        const float NothingThere = 99f;
        const float GroundRatherThanAThing = 0.5f;
        const float GoesWithHim = 0.8f;
        const float FacesHim = -0.3f;
        const float High = 0.35f; // over his vehicle's origin
        const float OverTheRoad = 0.9f;
        const float BesideIt = 6f;
        const float Behind = 3.5f;
        const float OtherLane = 3.1f;
        const float OtherLaneFor = 30f;

        static readonly RaycastHit[] s_seen = new RaycastHit[48];
        readonly Rigidbody _body;
        readonly Transform _it;
        readonly float _halfLength;
        readonly float _halfWidth;
        Collider _before;
        float _nearestSomebody;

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

        /// <summary>What is there is somebody on foot.</summary>
        public bool Somebody => _before && OnFoot(_before);

        /// <summary>While he hoots, whoever stands there makes room.</summary>
        public void AskForRoom(bool hoots)
        {
            if (hoots && _before && _before.GetComponentInParent<ISomebody>() is { } somebody)
            {
                somebody.MakeRoom(_it.position, _it.forward);
            }
        }

        /// <summary>What is there is a vehicle, and nobody on foot is near it.</summary>
        public bool Shovable =>
            _before
            && !OnFoot(_before)
            && _nearestSomebody > Clear + BesideIt
            && _before.attachedRigidbody
            && !_before.GetComponentInParent<BusDoor>();

        /// <summary>What it is, for a log.</summary>
        public string Before => _before ? _before.name : "nothing";

        public void Forget()
        {
            Clear = _nearestSomebody = NothingThere;
            _before = null;
            Meets = false;
        }

        /// <param name="spot">Where he steers for.</param>
        /// <param name="beyond">Where his lane is at the end of what he looks over.</param>
        public void Look(Vector3 spot, Vector3 beyond, float speed)
        {
            Forget();
            float far = AtTheWheel.Looks(speed, _halfLength);
            Vector3 from = _it.TransformPoint(new Vector3(0f, High, _halfLength * 0.5f));
            Vector3 way = spot - _it.position;
            way.y = _it.forward.y * way.magnitude;
            float toSpot = Mathf.Min(far, way.magnitude);
            Along(from, way, toSpot, 0f);
            Vector3 on = beyond - spot;
            if (far > toSpot + 1f && Clear > toSpot && on.sqrMagnitude > 1f)
            {
                Along(spot + Vector3.up * OverTheRoad, on, Mathf.Min(far - toSpot, on.magnitude), toSpot);
            }
        }

        /// <summary>Whether there is room to back off a little.</summary>
        public bool RoomBehind()
        {
            Vector3 from = _it.TransformPoint(new Vector3(0f, High, -_halfLength * 0.5f));
            return !AnythingOn(from, -_it.forward, _halfLength * 0.5f + Behind, true);
        }

        /// <summary>Whether the other side of the road is free as far as he needs to come past something.</summary>
        public bool OtherSideFree()
        {
            Vector3 from = _it.TransformPoint(new Vector3(OtherLane, High, _halfLength));
            return !AnythingOn(from, _it.forward, OtherLaneFor, false);
        }

        void Along(Vector3 from, Vector3 way, float far, float gone)
        {
            int n = Physics.SphereCastNonAlloc(from, _halfWidth * 0.95f, way.normalized, s_seen, far, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (Moves(s_seen[i].collider) && s_seen[i].distance > 0f && s_seen[i].normal.y <= GroundRatherThanAThing)
                {
                    Note(gone + s_seen[i].distance, s_seen[i].collider);
                }
            }
        }

        bool AnythingOn(Vector3 from, Vector3 way, float far, bool wallsToo)
        {
            int n = Physics.SphereCastNonAlloc(from, _halfWidth * 0.8f, way, s_seen, far, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                bool thing =
                    Moves(s_seen[i].collider) || (wallsToo && s_seen[i].rigidbody != _body && s_seen[i].normal.y <= GroundRatherThanAThing);
                if (thing)
                {
                    return true;
                }
            }

            return false;
        }

        // Walls and trees are beside the road, and his line keeps him off them.
        bool Moves(Collider what)
        {
            Rigidbody other = what.attachedRigidbody;
            return other ? other != _body : what is CharacterController;
        }

        static bool OnFoot(Collider what) => what is CharacterController || what.GetComponentInParent<ISomebody>() != null;

        void Note(float distance, Collider what)
        {
            Rigidbody other = what.attachedRigidbody;
            float along = other && !other.isKinematic ? Vector3.Dot(other.linearVelocity, _it.forward) : 0f;
            float gap = distance - _halfLength * 0.5f + Mathf.Max(0f, along) * GoesWithHim;
            if (OnFoot(what))
            {
                _nearestSomebody = Mathf.Min(_nearestSomebody, gap);
            }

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
