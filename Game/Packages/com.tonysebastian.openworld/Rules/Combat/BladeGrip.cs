using System.Numerics;

namespace OpenWorld.Rules.Combat
{
    /// <summary>The hand: where the blade leaves the grip, which way it points there, and which way its edge faces.</summary>
    public struct BladeGrip
    {
        public Vector3 At;
        public Vector3 Way;
        public Vector3 Edge;

        public static BladeGrip Between(BladeGrip a, BladeGrip b, float share)
        {
            return new BladeGrip
            {
                At = Directions.Between(a.At, b.At, share),
                Way = Directions.Turning(a.Way, b.Way, share).Unit(),
                Edge = Directions.Turning(a.Edge, b.Edge, share).Unit(),
            };
        }
    }
}
