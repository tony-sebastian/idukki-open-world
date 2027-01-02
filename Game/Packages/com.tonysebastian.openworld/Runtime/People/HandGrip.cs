using UnityEngine;

namespace OpenWorld.People
{
    /// <summary>Closes the fingers of one hand round something held. The clips carry no finger movement, so every joint is turned towards the palm after the
    /// animation has run.</summary>
    public sealed class HandGrip
    {
        static readonly Vector3 Curl = new Vector3(58f, 72f, 38f); // degrees for the knuckle, the middle joint and the tip
        const float FingerHalfThick = 0.0085f; // metres, from the bone to the skin of the palm's side
        const float FirstTurn = 12f; // degrees: where the palm ends and the finger begins to go round
        const float Furthest = 250f;
        readonly Transform _wrist;
        readonly Transform[] _joints = new Transform[12];
        readonly bool _right;
        readonly TwoBones _arm;
        readonly Transform _upper;
        readonly Transform _lower;
        readonly bool _whole = true;

        public HandGrip(Animator animator, bool right)
        {
            _right = right;
            if (!animator.isHuman)
            {
                _whole = false;
                return;
            }
            _wrist = animator.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
            HumanBodyBones first = right ? HumanBodyBones.RightIndexProximal : HumanBodyBones.LeftIndexProximal;
            for (int i = 0; i < 12; i++)
            {
                if (!(_joints[i] = animator.GetBoneTransform(first + i)))
                {
                    _whole = false;
                }
            }

            _upper = animator.GetBoneTransform(right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
            _lower = animator.GetBoneTransform(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
            _arm = new TwoBones(_upper, _lower, _wrist);
            if (!_wrist)
            {
                _whole = false;
            }
        }

        public Transform Wrist => _wrist;

        /// <summary>The middle of the closed fist, and which way a stick held in it points: out on the thumb's side.</summary>
        public Vector3 Fist =>
            _whole ? (_joints[0].position + _joints[9].position) * 0.5f
            : _wrist ? _wrist.position
            : Vector3.zero;

        /// <summary>The middle of what the closed fingers go round: where a handle is that he holds. Ask for it after <see cref="HoldOnTo"/>.</summary>
        public Vector3 InTheFist => _whole ? (RoundWhat(3) + RoundWhat(6)) * 0.5f : Fist;

        public Vector3 ThumbSide => _whole ? (_joints[0].position - _joints[9].position).normalized : Vector3.up;

        // The three joints of a bent finger lie on a circle; this is its middle.
        Vector3 RoundWhat(int knuckle)
        {
            Vector3 a = _joints[knuckle + 1].position - _joints[knuckle].position;
            Vector3 b = _joints[knuckle + 2].position - _joints[knuckle].position;
            Vector3 n = Vector3.Cross(a, b);
            float much = 2f * n.sqrMagnitude;
            return much < 1e-12f
                ? _joints[knuckle + 1].position
                : _joints[knuckle].position + (Vector3.Cross(n, a) * b.sqrMagnitude + Vector3.Cross(b, n) * a.sqrMagnitude) / much;
        }

        /// <summary>Turns the hand about its wrist so that its fingers point one way and its thumb's side another, as far as a wrist goes.</summary>
        public void Turn(Vector3 fingers, Vector3 thumb, float amount, float limit = 75f)
        {
            if (!_whole || amount <= 0f)
            {
                return;
            }

            Vector3 f0 = _joints[3].position - _wrist.position;
            Vector3 t0 = ThumbSide;
            if (f0.sqrMagnitude < 1e-6f)
            {
                return;
            }

            Quaternion turn = Quaternion.LookRotation(fingers, thumb) * Quaternion.Inverse(Quaternion.LookRotation(f0, t0));
            turn.ToAngleAxis(out float angle, out Vector3 axis);
            if (angle > 180f)
            {
                angle = 360f - angle;
                axis = -axis;
            }
            _wrist.rotation = Quaternion.AngleAxis(Mathf.Min(angle, limit) * amount, axis) * _wrist.rotation;
        }

        /// <summary>Leads the arm so that what the closed fingers go round lies at a place: the rim of a wheel, a bar. After <see cref="HoldOnTo"/>.</summary>
        public void BringTo(Vector3 held, float amount)
        {
            if (!_whole || amount <= 0f)
            {
                return;
            }

            Quaternion palm = _wrist.rotation;
            _arm.Reach(_wrist.position + (held - InTheFist) * amount, _lower.position - _upper.position);
            _wrist.rotation = palm;
        }

        /// <summary>
        /// Closes the fingers round a handle so thick (its radius in metres), each joint to an angle of its own, whatever the clip left it at. For what is
        /// held; <see cref="Close"/> adds to what the clip left, and past a right angle its next joint bends back out (P-0105).
        /// </summary>
        public void HoldOnTo(float radius, float amount)
        {
            if (!_whole || amount <= 0f)
            {
                return;
            }

            Vector3 thumb = ThumbSide;
            Vector3 straight = Vector3.ProjectOnPlane(_joints[3].position - _wrist.position, thumb).normalized;
            Vector3 palm = Vector3.Cross(straight, thumb) * (_right ? 1f : -1f);
            Vector3 axis = Vector3.Cross(straight, palm);
            for (int finger = 0; finger < 4; finger++)
            {
                float turned = FirstTurn;
                for (int joint = 0; joint < 3; joint++)
                {
                    Transform bone = _joints[finger * 3 + joint];
                    Transform next =
                        joint < 2 ? _joints[finger * 3 + joint + 1]
                        : bone.childCount > 0 ? bone.GetChild(0)
                        : null;
                    Vector3 along = next ? next.position - bone.position : bone.position - bone.parent.position;
                    float size = along.magnitude;
                    float now = Vector3.SignedAngle(straight, Vector3.ProjectOnPlane(along, axis), axis);
                    // a bone that lies on a round thing turns by what it spans of it
                    float spans = 2f * Mathf.Atan2(size * 0.5f, radius + FingerHalfThick) * Mathf.Rad2Deg;
                    float wanted = Mathf.Min(turned + spans * 0.5f, Furthest);
                    turned = wanted + spans * 0.5f;
                    bone.rotation = Quaternion.AngleAxis(Mathf.DeltaAngle(now, wanted) * amount, axis) * bone.rotation;
                }
            }
        }

        public void Close(float amount)
        {
            if (!_whole || amount <= 0f)
            {
                return;
            }

            Vector3 back =
                Vector3.Cross(_joints[0].position - _joints[9].position, _joints[3].position - _wrist.position).normalized
                * (_right ? 1f : -1f);
            for (int finger = 0; finger < 4; finger++)
            {
                for (int joint = 0; joint < 3; joint++)
                {
                    Transform bone = _joints[finger * 3 + joint];
                    Transform next =
                        joint < 2 ? _joints[finger * 3 + joint + 1]
                        : bone.childCount > 0 ? bone.GetChild(0)
                        : null;
                    Vector3 along = next ? (next.position - bone.position).normalized : (bone.position - bone.parent.position).normalized;
                    Vector3 axis = Vector3.Cross(along, -back);
                    if (axis.sqrMagnitude > 1e-6f)
                    {
                        bone.rotation = Quaternion.AngleAxis(Curl[joint] * amount, axis.normalized) * bone.rotation;
                    }
                }
            }
        }
    }
}
