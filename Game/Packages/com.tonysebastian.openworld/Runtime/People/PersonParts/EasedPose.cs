using System.Linq;
using UnityEngine;

namespace OpenWorld.People
{
    /// <summary>
    /// Goes over from the pose he is in to another movement without a jump, though he has been turned under it: every bone begins as it is seen now and is
    /// let go to its new place.
    /// </summary>
    sealed class EasedPose
    {
        readonly Animator _body;
        Transform[] _bones;
        Quaternion[] _was;
        Vector3 _hips;
        float _for;
        float _left;

        public EasedPose(Animator body) => _body = body;

        public void Keep(float seconds)
        {
            if (!_body.isHuman)
            {
                return;
            }

            _bones ??= Enumerable
                .Range(0, (int)HumanBodyBones.LastBone)
                .Select(b => _body.GetBoneTransform((HumanBodyBones)b))
                .Where(b => b)
                .ToArray();
            _was = _bones.Select(b => b.rotation).ToArray();
            _hips = _bones[0].position;
            _for = _left = seconds;
        }

        public void Step(float dt)
        {
            if (_left <= 0f)
            {
                return;
            }

            float old = Mathf.SmoothStep(0f, 1f, _left / _for);
            _left -= dt;
            Quaternion[] now = _bones.Select(b => b.rotation).ToArray(); // read before any is turned: turning one carries those below it
            _bones[0].position = Vector3.Lerp(_bones[0].position, _hips, old);
            for (int i = 0; i < _bones.Length; i++)
            {
                _bones[i].rotation = Quaternion.Slerp(now[i], _was[i], old);
            }
        }
    }
}
