using UnityEngine;

namespace Idukki.People
{
    /// <summary>An arm that is led: the closed fist is brought to a place, the elbow to the side it is told.</summary>
    sealed class DrummersArm
    {
        readonly Transform _upper;
        readonly Transform _lower;
        readonly Transform _hand;
        readonly HandGrip _grip;

        public DrummersArm(Animator body, bool right)
        {
            Side = right ? 1f : -1f;
            _grip = new HandGrip(body, right);
            _upper = body.GetBoneTransform(right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
            _lower = body.GetBoneTransform(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
            _hand = body.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
        }

        /// <summary>1 for the right, -1 for the left.</summary>
        public float Side { get; }

        /// <summary>Brings the closed fist to a place: the wrist is put where the fist then comes to lie.</summary>
        public void Hold(Vector3 fist, Vector3 elbow, Vector3 fingers, Vector3 thumb)
        {
            Reach(fist - fingers * 0.07f, elbow);
            _grip.Turn(fingers, thumb, 1f, 80f);
            _grip.Close(0.95f);
            Quaternion palm = _hand.rotation;
            Reach(_hand.position + fist - _grip.Fist, elbow);
            _hand.rotation = palm;
        }

        // Two bones and a goal: the elbow lies where both reach.
        void Reach(Vector3 to, Vector3 elbow)
        {
            Vector3 shoulder = _upper.position;
            float upper = Vector3.Distance(shoulder, _lower.position);
            float lower = Vector3.Distance(_lower.position, _hand.position);
            float far = Mathf.Clamp(Vector3.Distance(shoulder, to), 0.12f, (upper + lower) * 0.995f);
            Vector3 way = (to - shoulder).normalized;
            Vector3 bend = Vector3.ProjectOnPlane(elbow, way).normalized;
            float along = (upper * upper - lower * lower + far * far) / (2f * far);
            float aside = Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
            Vector3 joint = shoulder + way * along + bend * aside;
            _upper.rotation = Quaternion.FromToRotation(_lower.position - shoulder, joint - shoulder) * _upper.rotation;
            _lower.rotation = Quaternion.FromToRotation(_hand.position - _lower.position, shoulder + way * far - _lower.position) * _lower.rotation;
        }
    }
}
