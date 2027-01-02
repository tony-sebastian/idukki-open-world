using UnityEngine;

namespace OpenWorld.People
{
    /// <summary>An arm brought to a place: two bones and a goal, with the elbow lying where both reach, to the side it is told.</summary>
    public readonly struct TwoBones
    {
        const float Nearest = 0.12f;
        const float NeverStraight = 0.995f;

        readonly Transform _upper;
        readonly Transform _lower;
        readonly Transform _hand;

        public TwoBones(Transform upper, Transform lower, Transform hand)
        {
            _upper = upper;
            _lower = lower;
            _hand = hand;
        }

        /// <summary>From the shoulder to the wrist, stretched out.</summary>
        public float Length => Vector3.Distance(_upper.position, _lower.position) + Vector3.Distance(_lower.position, _hand.position);

        public void Reach(Vector3 to, Vector3 elbow)
        {
            Vector3 shoulder = _upper.position;
            float upper = Vector3.Distance(shoulder, _lower.position);
            float lower = Vector3.Distance(_lower.position, _hand.position);
            float far = Mathf.Clamp(Vector3.Distance(shoulder, to), Nearest, (upper + lower) * NeverStraight);
            Vector3 way = (to - shoulder).normalized;
            Vector3 bend = Vector3.ProjectOnPlane(elbow, way).normalized;
            float along = (upper * upper - lower * lower + far * far) / (2f * far);
            float aside = Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
            Vector3 joint = shoulder + way * along + bend * aside;
            _upper.rotation = Quaternion.FromToRotation(_lower.position - shoulder, joint - shoulder) * _upper.rotation;
            _lower.rotation =
                Quaternion.FromToRotation(_hand.position - _lower.position, shoulder + way * far - _lower.position) * _lower.rotation;
        }
    }
}
