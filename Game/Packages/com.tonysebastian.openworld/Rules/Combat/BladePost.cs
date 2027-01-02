using System.Numerics;
using OpenWorld.Rules.People;

namespace OpenWorld.Rules.Combat
{
    /// <summary>A limb, a trunk, a man: a rounded post the blade cannot pass through, from where it was at the last picture to where it is.</summary>
    public struct BladePost
    {
        public Vector3 A;
        public Vector3 B;
        public Vector3 A0;
        public Vector3 B0;
        public float Radius;

        /// <summary>The caller's number for somebody who can be cut, or -1.</summary>
        public int Man;

        /// <summary>Which part of him it is.</summary>
        public BodyPart Part;
    }

    /// <summary>Where the blade struck somebody fast enough to cut.</summary>
    public struct BladeHit
    {
        public int Man;
        public BodyPart Part;
        public int Node;
        public Vector3 At;
        public Vector3 Velocity;
    }
}
