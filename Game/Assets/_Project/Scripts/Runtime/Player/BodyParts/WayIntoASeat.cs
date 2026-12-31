using Idukki.Audio;
using Idukki.Core;
using Idukki.Rules.Body;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>He is seen to get in and out: from where he stood to the seat, or back, about the vehicle as it moves. How, is the rule's
    /// (IntoTheSeat).</summary>
    sealed class WayIntoASeat
    {
        readonly Transform _body;
        readonly IntoTheSeat _rule = new IntoTheSeat();
        Transform _about;
        Quaternion _turn;

        public WayIntoASeat(Transform body) => _body = body;

        public bool UnderWay => _rule.UnderWay;

        public bool HandsAreThere => _rule.HandsAreThere;

        public void Begin(Transform about)
        {
            _rule.Stop();
            if (!about || Time.deltaTime <= 0f)
            {
                return;
            }

            if (!IntoTheSeat.IsSeen(Vector3.Distance(_body.position, about.position), about.up.y, Time.timeSinceLevelLoad))
            {
                return;
            }

            _about = about;
            _turn = Quaternion.Inverse(about.rotation) * _body.rotation;
            _rule.Begin(about.InverseTransformPoint(_body.position).ToRule());
            EffectSounds.Play("Step_Tarmac", _body.position, 0.5f, 2f);
        }

        /// <summary>Between where he was and where he has just been put.</summary>
        public void Step(bool goesIn, float dt)
        {
            if (!_rule.UnderWay)
            {
                return;
            }

            if (!_about)
            {
                _rule.Stop();
                return;
            }

            Quaternion to = Quaternion.Inverse(_about.rotation) * _body.rotation;
            Vector3 at = _rule.Step(_about.InverseTransformPoint(_body.position).ToRule(), goesIn, dt).ToEngine();
            _body.SetPositionAndRotation(_about.TransformPoint(at), _about.rotation * Quaternion.Slerp(_turn, to, _rule.Share));
        }

        /// <summary>Hands and feet come to the wheel and the pedals only as he settles.</summary>
        public void LoosenHandsAndFeet(Animator animator)
        {
            if (!_rule.UnderWay)
            {
                return;
            }

            for (int g = 0; g < 4; g++)
            {
                var goal = (AvatarIKGoal)g;
                animator.SetIKPositionWeight(goal, animator.GetIKPositionWeight(goal) * _rule.Settled);
                animator.SetIKRotationWeight(goal, animator.GetIKRotationWeight(goal) * _rule.Settled);
            }
        }
    }
}
