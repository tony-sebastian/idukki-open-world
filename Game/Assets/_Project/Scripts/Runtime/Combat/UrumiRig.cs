using System.Collections.Generic;
using System.Linq;
using Idukki.Rules.Combat;
using OpenWorld.Core;
using OpenWorld.People;
using OpenWorld.Rules.Combat;
using UnityEngine;

namespace Idukki.Combat
{
    /// <summary>
    /// The swordsman's body from the hips up: turns the trunk, takes the hand where <see cref="UrumiForm"/> wants it with a bent elbow, and turns the wrist
    /// so that the grip points the way the blade is to go, as far as a wrist can. Works on top of whatever the animation has done this frame. Also says
    /// where his own limbs are, for the blade to slide off.
    /// </summary>
    public sealed class UrumiRig
    {
        const float WristLeast = 28f; // between forearm and grip, in degrees: a wrist does no more
        const float WristMost = 128f;

        readonly Transform _body;
        readonly Transform _hips;
        readonly Transform _neck;
        readonly Transform _head;
        readonly Transform _upper;
        readonly Transform _lower;
        readonly Transform _hand;
        readonly Transform _index;
        readonly Transform _middle;
        readonly Transform _little;
        readonly Transform[] _spine;
        readonly List<Limb> _limbs = new List<Limb>();
        readonly TwoBones _arm;
        Vector3 _edge;
        Vector3 _lastWay;

        public UrumiRig(Animator a, Transform body)
        {
            _body = body;
            _hips = a.GetBoneTransform(HumanBodyBones.Hips);
            _neck = a.GetBoneTransform(HumanBodyBones.Neck);
            _head = a.GetBoneTransform(HumanBodyBones.Head);
            _upper = a.GetBoneTransform(HumanBodyBones.RightUpperArm);
            _lower = a.GetBoneTransform(HumanBodyBones.RightLowerArm);
            _hand = a.GetBoneTransform(HumanBodyBones.RightHand);
            _index = a.GetBoneTransform(HumanBodyBones.RightIndexProximal);
            _middle = a.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            _little = a.GetBoneTransform(HumanBodyBones.RightLittleProximal);
            _arm = new TwoBones(_upper, _lower, _hand);
            _spine = new[] { HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest }
                .Select(a.GetBoneTransform)
                .Where(b => b)
                .ToArray();
            _limbs.Add(new Limb(_hips, _neck, 0.155f, -0.12f));
            _limbs.Add(new Limb(_neck, _head, 0.115f, 0.12f));
            _limbs.Add(new Limb(a.GetBoneTransform(HumanBodyBones.LeftUpperLeg), a.GetBoneTransform(HumanBodyBones.LeftFoot), 0.08f, 0f));
            _limbs.Add(new Limb(a.GetBoneTransform(HumanBodyBones.RightUpperLeg), a.GetBoneTransform(HumanBodyBones.RightFoot), 0.08f, 0f));
            _limbs.Add(new Limb(a.GetBoneTransform(HumanBodyBones.LeftUpperArm), a.GetBoneTransform(HumanBodyBones.LeftHand), 0.05f, 0f));
        }

        public Transform Hand => _hand;

        public Transform Hips => _hips;

        public Transform Neck => _neck;

        Vector3 Forearm => (_hand.position - _lower.position).normalized;

        Vector3 Thumbwards => _index && _little ? (_index.position - _little.position).normalized : _body.forward;

        Vector3 Fingers => _middle ? (_middle.position - _hand.position).normalized : Forearm;

        // Which way the blade points out of the hand as the animation has it: across the palm, forwards and clear of his legs.
        Vector3 Carried => (Vector3.Slerp(Thumbwards, Forearm, 0.35f) + _body.right * 0.55f).normalized;

        /// <summary>Poses him; <paramref name="much"/> 0 leaves the animation alone, 1 is all the form's. Returns the grip for the blade.</summary>
        public BladeGrip Pose(UrumiPose pose, float much, float seconds)
        {
            foreach (Transform s in _spine)
            {
                s.rotation = Quaternion.AngleAxis(pose.Twist * much / _spine.Length, _body.up) * s.rotation;
            }

            Vector3 way = Carried;
            if (much > 0.001f)
            {
                Quaternion facing = Quaternion.Euler(0f, _body.eulerAngles.y, 0f);
                TakeTheHandThere(facing, pose.Hand.ToEngine(), much);
                way = AsFarAsAWristGoes(Vector3.Slerp(way, facing * pose.Way.ToEngine(), much).normalized);
                TurnTheWrist(way, much);
            }

            Vector3 fist = _hand.position + Fingers * 0.075f;
            _edge = Edge(way, seconds);
            _lastWay = way;
            return new BladeGrip
            {
                At = (fist + way * 0.065f).ToRule(),
                Way = way.ToRule(),
                Edge = _edge.ToRule(),
            };
        }

        /// <summary>His own trunk, head, legs and left arm, moving from where they were last frame.</summary>
        public void Own(List<BladePost> into)
        {
            foreach (Limb limb in _limbs)
            {
                if (limb.IsThere)
                {
                    into.Add(limb.Post(_body.up));
                }
            }
        }

        void TakeTheHandThere(Quaternion facing, Vector3 hand, float much)
        {
            Vector3 want = _upper.position + facing * Vector3.ClampMagnitude(hand, _arm.Length * 0.985f);
            Vector3 elbow = hand.x < 0f ? new Vector3(0.75f, -0.75f, 0.35f) : new Vector3(0.55f, -0.8f, -0.45f);
            _arm.Reach(Vector3.Lerp(_hand.position, want, much), facing * elbow);
        }

        Vector3 AsFarAsAWristGoes(Vector3 way)
        {
            Vector3 fore = Forearm;
            float open = Vector3.Angle(fore, way);
            if (open >= WristLeast && open <= WristMost)
            {
                return way;
            }

            Vector3 axis = Vector3.Cross(fore, way);
            if (axis.sqrMagnitude < 1e-5f)
            {
                axis = Vector3.Cross(fore, _body.up);
            }

            return Quaternion.AngleAxis(Mathf.Clamp(open, WristLeast, WristMost), axis.normalized) * fore;
        }

        // The thumb comes to lie along the grip, the palm along the forearm.
        void TurnTheWrist(Vector3 way, float much)
        {
            Vector3 fingers = Fingers;
            Vector3 thumb = Vector3.ProjectOnPlane(Thumbwards, fingers).normalized;
            Vector3 toThumb = Vector3.Slerp(thumb, way, much);
            Vector3 toFingers = Vector3.ProjectOnPlane(Forearm, toThumb);
            if (toFingers.sqrMagnitude <= 1e-4f || thumb.sqrMagnitude <= 0.1f)
            {
                return;
            }

            Quaternion lies = Quaternion.LookRotation(Vector3.ProjectOnPlane(fingers, thumb).normalized, thumb);
            _hand.rotation = Quaternion.LookRotation(toFingers.normalized, toThumb) * Quaternion.Inverse(lies) * _hand.rotation;
        }

        // The edge leads: it faces the way the grip is turning, and at rest the way the knuckles do.
        Vector3 Edge(Vector3 way, float seconds)
        {
            bool known = seconds > 0f && _lastWay != Vector3.zero;
            Vector3 turning = known ? Vector3.ProjectOnPlane(way - _lastWay, way) / seconds : Vector3.zero;
            float fast = Mathf.InverseLerp(1.5f, 6f, turning.magnitude);
            Vector3 edge = Vector3.Lerp(Vector3.ProjectOnPlane(Forearm, way).normalized, turning.normalized, fast);
            Vector3 was = _edge == Vector3.zero ? edge : _edge;
            if (Vector3.Dot(edge, was) < 0f)
            {
                edge = -edge;
            }

            return Vector3.ProjectOnPlane(Vector3.Slerp(was, edge, 1f - Mathf.Exp(-14f * seconds)), way).normalized;
        }

        // One of his limbs as a post, from joint to joint.
        sealed class Limb
        {
            readonly Transform _from;
            readonly Transform _to;
            readonly float _radius;
            readonly float _further;
            (Vector3 a, Vector3 b)? _was;

            public Limb(Transform from, Transform to, float radius, float further)
            {
                _from = from;
                _to = to;
                _radius = radius;
                _further = further;
            }

            public bool IsThere => _from && _to;

            public BladePost Post(Vector3 up)
            {
                Vector3 a = _from.position;
                Vector3 b = _to.position + up * _further;
                (Vector3 a, Vector3 b) was = _was ?? (a, b);
                _was = (a, b);
                return new BladePost
                {
                    A = a.ToRule(),
                    B = b.ToRule(),
                    A0 = was.a.ToRule(),
                    B0 = was.b.ToRule(),
                    Radius = _radius,
                    Man = -1,
                };
            }
        }
    }
}
