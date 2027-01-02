using UnityEngine;

namespace OpenWorld.Player
{
    /// <summary>How high he stands: upright, or low while he slides under something.</summary>
    sealed class Stature
    {
        const float LowHeight = 0.92f;

        readonly CharacterController _body;
        readonly float _height;
        readonly Vector3 _centre;
        bool _low;

        public Stature(CharacterController body)
        {
            _body = body;
            _height = body.height;
            _centre = body.center;
        }

        public void Is(bool low)
        {
            if (_low == low)
            {
                return;
            }

            _low = low;
            _body.height = low ? LowHeight : _height;
            _body.center = low ? _centre + Vector3.down * ((_height - LowHeight) * 0.5f) : _centre;
        }

        /// <summary>He can stand up where he is.</summary>
        public bool HasRoom()
        {
            return !Physics.CheckSphere(_body.transform.position + Vector3.up * (_height - 0.3f), 0.2f, ~0, QueryTriggerInteraction.Ignore);
        }
    }
}
