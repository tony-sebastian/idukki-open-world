using OpenWorld.People;
using UnityEngine;

namespace Idukki.People
{
    /// <summary>An arm that is led: the closed fist is brought to a place, the elbow to the side it is told.</summary>
    sealed class DrummersArm
    {
        const float StickThick = 0.010f;

        readonly Transform _hand;
        readonly TwoBones _arm;
        readonly HandGrip _grip;

        public DrummersArm(Animator body, bool right)
        {
            Side = right ? 1f : -1f;
            _grip = new HandGrip(body, right);
            Transform upper = body.GetBoneTransform(right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
            Transform lower = body.GetBoneTransform(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
            _hand = body.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
            _arm = new TwoBones(upper, lower, _hand);
        }

        /// <summary>1 for the right, -1 for the left.</summary>
        public float Side { get; }

        /// <summary>Brings the closed fist to a place: the wrist is put where the fist then comes to lie.</summary>
        public void Hold(Vector3 fist, Vector3 elbow, Vector3 fingers, Vector3 thumb)
        {
            _arm.Reach(fist - fingers * 0.07f, elbow);
            _grip.Turn(fingers, thumb, 1f, 80f);
            _grip.HoldOnTo(StickThick, 1f);
            Quaternion palm = _hand.rotation;
            _arm.Reach(_hand.position + fist - _grip.InTheFist, elbow);
            _hand.rotation = palm;
        }
    }
}
