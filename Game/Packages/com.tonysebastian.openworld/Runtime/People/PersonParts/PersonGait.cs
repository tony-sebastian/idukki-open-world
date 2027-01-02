using OpenWorld.Rules.People;
using UnityEngine;

namespace OpenWorld.People
{
    /// <summary>
    /// Makes the one captured walk his own (Rules/People/WayOfWalking): how far each arm swings, how he bends and holds his head. Put on his bones each time
    /// Unity has moved them, before his feet are set on the ground. Nothing of it while he does something else than stand, walk or run.
    /// </summary>
    sealed class PersonGait
    {
        const float ComesAndGoes = 3f; // a second
        const float LearnsIn = 1.2f; // seconds: a step and a half
        const float LongAgo = 0.5f;
        const float RunClip = 5.7f;

        readonly Animator _body;
        readonly WayOfWalking _way;
        readonly Arm _left = new Arm(HumanBodyBones.LeftUpperArm);
        readonly Arm _right = new Arm(HumanBodyBones.RightUpperArm);
        readonly float _size;
        float _share;
        float _last;

        public PersonGait(Animator body, WayOfWalking way)
        {
            _body = body;
            _way = way;
            _size = LegLength.Of(body);
            if (body.TryGetComponent(out FootPlacement feet))
            {
                feet.ToesOut = way.ToesOut;
            }
        }

        /// <summary>He stands, walks or runs, and does nothing else.</summary>
        public bool Goes { get; set; }

        /// <summary>The speed of the walk he is shown in, and how fast it is played.</summary>
        public (float Clip, float Rate) Legs(float speed, float walk) => _way.Legs(speed, walk, RunClip, _size);

        /// <summary>When Unity has moved his bones (its IK pass).</summary>
        public void Pose()
        {
            if (!_body.isHuman)
            {
                return;
            }

            float dt = Time.time - _last;
            _last = Time.time;
            _share = Mathf.MoveTowards(_share, Goes ? 1f : 0f, dt * ComesAndGoes);
            bool anew = dt > LongAgo;
            float lean = _way.Lean * _share;
            _left.Swing(_body, Mathf.Lerp(1f, _way.LeftArm, _share), lean, anew ? 1f : dt / LearnsIn);
            _right.Swing(_body, Mathf.Lerp(1f, _way.RightArm, _share), lean, anew ? 1f : dt / LearnsIn);
            Bend(HumanBodyBones.Spine, lean);
            Bend(HumanBodyBones.Head, _way.Head * _share);
        }

        void Bend(HumanBodyBones which, float degrees)
        {
            Transform bone = _body.GetBoneTransform(which);
            if (bone && degrees != 0f)
            {
                _body.SetBoneLocalRotation(which, Forward(_body, bone, degrees) * bone.localRotation);
            }
        }

        // Bent forward by so much as seen from his side, in the space the bone turns in.
        static Quaternion Forward(Animator body, Transform bone, float degrees)
        {
            return Quaternion.AngleAxis(degrees, bone.parent.InverseTransformDirection(body.transform.right));
        }

        // An arm, and how it has hung on the whole for the last steps: about that it swings.
        sealed class Arm
        {
            readonly HumanBodyBones _which;
            Quaternion _hangs = Quaternion.identity;

            public Arm(HumanBodyBones which) => _which = which;

            /// <param name="far">How far it swings, beside the captured walk.</param>
            /// <param name="lean">How far his back is bent: the arm hangs down all the same.</param>
            /// <param name="learns">How much of what is seen now goes into how it hangs.</param>
            public void Swing(Animator body, float far, float lean, float learns)
            {
                Transform bone = body.GetBoneTransform(_which);
                Quaternion now = bone.localRotation;
                _hangs = Quaternion.Slerp(_hangs, now, learns);
                Quaternion swung = _hangs * Quaternion.SlerpUnclamped(Quaternion.identity, Quaternion.Inverse(_hangs) * now, far);
                body.SetBoneLocalRotation(_which, Forward(body, bone, -lean) * swung);
            }
        }
    }
}
