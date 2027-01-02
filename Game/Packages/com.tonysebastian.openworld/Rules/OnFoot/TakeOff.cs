using System.Numerics;

namespace OpenWorld.Rules.OnFoot
{
    /// <summary>How he leaves the ground in a jump.</summary>
    public readonly struct TakeOff
    {
        /// <summary>His speed along the ground as he goes up.</summary>
        public readonly Vector3 Along;

        /// <summary>His speed upward.</summary>
        public readonly float Up;

        public TakeOff(Vector3 along, float up)
        {
            Along = along;
            Up = up;
        }
    }
}
