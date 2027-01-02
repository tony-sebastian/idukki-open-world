using OpenWorld.Core;
using OpenWorld.Rules.Vehicles;
using UnityEngine;

namespace OpenWorld.Vehicles
{
    /// <summary>The player walks up to a vehicle that stands: how near he is to its side is measured here; its driver is <see cref="LetsHimCome"/>.</summary>
    sealed class HeComesToIt
    {
        readonly LetsHimCome _lets = new LetsHimCome();
        readonly Transform _it;
        readonly float _halfLength;
        readonly float _halfWidth;

        public HeComesToIt(Transform it, float halfLength, float halfWidth)
        {
            _it = it;
            _halfLength = halfLength;
            _halfWidth = halfWidth;
        }

        public bool Waits(float speed, float dt)
        {
            if (Him.Here is not { OnFoot: true } he)
            {
                return false;
            }

            Vector3 from = _it.InverseTransformPoint(he.At);
            var beside = new Vector2(Mathf.Max(0f, Mathf.Abs(from.x) - _halfWidth), Mathf.Max(0f, Mathf.Abs(from.z) - _halfLength));
            return _lets.Step(beside.magnitude, Mathf.Abs(speed), dt);
        }
    }
}
