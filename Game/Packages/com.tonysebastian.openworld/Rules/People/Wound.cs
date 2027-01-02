using System.Numerics;

namespace OpenWorld.Rules.People
{
    /// <summary>A blade meets somebody: where, how, and from whom.</summary>
    public struct Wound
    {
        public BodyPart Part;

        /// <summary>Where on him.</summary>
        public Vector3 At;

        /// <summary>The way the steel goes.</summary>
        public Vector3 Way;

        /// <summary>How fast, in metres a second.</summary>
        public float Speed;

        /// <summary>Where he who strikes stands: that is what the others run from.</summary>
        public Vector3 From;

        /// <summary>It is the leaping stroke.</summary>
        public bool Leaps;

        public readonly bool Beheads => Strike.Beheads(Part, Speed, Leaps);
    }
}
