using System.Collections.Generic;
using OpenWorld.Core;
using OpenWorld.Rules.Combat;
using OpenWorld.Rules.People;
using UnityEngine;

namespace OpenWorld.People
{
    /// <summary>
    /// Somebody's body as a blade or a fist meets it: a capsule for the head, the neck, the chest, the belly and each piece of arm and leg, between the bones
    /// as
    /// they are in this picture. Other games hang a collider on every bone for this; here the capsules are worked out only for whoever stands within reach, and
    /// cost nothing for everybody else.
    /// </summary>
    public sealed class BodyShape
    {
        const HumanBodyBones None = HumanBodyBones.LastBone;
        const int Neck = 1; // their places in the list
        const int Chest = 2;
        const int Belly = 3;
        const int Thigh = 8;
        const int Calf = 9;
        const float OfAMan = 1.41f;
        const float CrownOverTheNeck = 0.11f;

        static readonly (BodyPart Part, HumanBodyBones From, HumanBodyBones To, float Radius)[] Pieces =
        {
            (BodyPart.Head, HumanBodyBones.Head, None, 0.10f),
            (BodyPart.Neck, HumanBodyBones.Neck, HumanBodyBones.Head, 0.065f),
            (BodyPart.Chest, HumanBodyBones.Spine, HumanBodyBones.Neck, 0.155f),
            (BodyPart.Belly, HumanBodyBones.Hips, HumanBodyBones.Spine, 0.155f),
            (BodyPart.Arm, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, 0.055f),
            (BodyPart.Arm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, 0.045f),
            (BodyPart.Arm, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, 0.055f),
            (BodyPart.Arm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, 0.045f),
            (BodyPart.Leg, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, 0.085f),
            (BodyPart.Leg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, 0.060f),
            (BodyPart.Leg, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, 0.085f),
            (BodyPart.Leg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, 0.060f),
        };

        readonly float _size; // beside a man of 1.71 m
        readonly Transform[] _from = new Transform[Pieces.Length];
        readonly Transform[] _to = new Transform[Pieces.Length];
        readonly float[] _radius = new float[Pieces.Length];
        readonly BladePost[] _posts = new BladePost[Pieces.Length];
        int _picture = -10;

        public BodyShape(Animator animator)
        {
            float[] thick = animator.TryGetComponent(out BodyBuild his) ? OfEachPiece(his.Build) : null;
            for (int i = 0; i < Pieces.Length; i++)
            {
                _from[i] = animator.GetBoneTransform(Pieces[i].From);
                _to[i] = Pieces[i].To == None ? null : animator.GetBoneTransform(Pieces[i].To);
                _radius[i] = Pieces[i].Radius * (thick != null && thick[i] > 0f ? thick[i] : 1f);
            }

            // Bones keep their length however he stands or lies: the trunk with the neck, and one leg.
            _size = (Long(Neck) + Long(Chest) + Long(Belly) + Long(Thigh) + Long(Calf)) / OfAMan;
        }

        /// <summary>His shapes, from where they were at the last picture to where they are.</summary>
        /// <param name="man">The caller's number for him, or -1 when he cannot be cut.</param>
        /// <param name="above">Only his head and neck: the rest of him it has gone through.</param>
        public void AddTo(List<BladePost> posts, int man, bool above)
        {
            bool followed = Time.frameCount - _picture <= 1;
            _picture = Time.frameCount;
            for (int i = 0; i < Pieces.Length; i++)
            {
                Vector3 a = _from[i].position;
                Vector3 b = End(i);
                BladePost was = _posts[i];
                _posts[i] = new BladePost
                {
                    A = a.ToRule(),
                    B = b.ToRule(),
                    Radius = _radius[i] * _size,
                    Man = man,
                    Part = Pieces[i].Part,
                };
                _posts[i].A0 = followed ? was.A : _posts[i].A;
                _posts[i].B0 = followed ? was.B : _posts[i].B;
                if (!above || Strike.IsAbove(Pieces[i].Part))
                {
                    posts.Add(_posts[i]);
                }
            }
        }

        /// <summary>The part of him that lies nearest to a place.</summary>
        public BodyPart Nearest(Vector3 at)
        {
            var part = BodyPart.Chest;
            float least = float.MaxValue;
            for (int i = 0; i < Pieces.Length; i++)
            {
                Vector3 a = _from[i].position;
                Vector3 along = End(i) - a;
                float share = Mathf.Clamp01(Vector3.Dot(at - a, along) / Mathf.Max(1e-6f, along.sqrMagnitude));
                float away = Vector3.Distance(at, a + along * share) - _radius[i] * _size;
                if (away >= least)
                {
                    continue;
                }

                least = away;
                part = Pieces[i].Part;
            }

            return part;
        }

        // In the order of the pieces.
        static float[] OfEachPiece(BodyBuild.Thickness b) =>
            new[] { b.head, b.neck, b.chest, b.belly, b.upperArm, b.lowerArm, b.upperArm, b.lowerArm, b.thigh, b.calf, b.thigh, b.calf };

        float Long(int i) => Vector3.Distance(_from[i].position, _to[i].position);

        // The next joint; the head goes on where the neck points.
        Vector3 End(int i)
        {
            if (_to[i])
            {
                return _to[i].position;
            }

            Vector3 up = (_from[i].position - _from[Neck].position).normalized;
            return _from[i].position + up * (CrownOverTheNeck * _size);
        }
    }
}
