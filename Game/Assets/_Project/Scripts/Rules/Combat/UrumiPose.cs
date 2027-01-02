using System.Numerics;
using OpenWorld.Rules;

namespace Idukki.Rules.Combat
{
    /// <summary>
    /// How he stands at one moment of a stroke. Places are metres from the right shoulder: x to his right, y up, z ahead; turns are in
    /// degrees.
    /// </summary>
    public struct UrumiPose
    {
        public Vector3 Hand;

        /// <summary>The way the grip points.</summary>
        public Vector3 Way;

        /// <summary>His trunk, against his hips.</summary>
        public float Twist;

        /// <summary>The whole of him, round.</summary>
        public float Turn;

        /// <summary>Off the ground, in metres.</summary>
        public float Lift;

        public static UrumiPose Blend(UrumiPose a, UrumiPose b, float share)
        {
            return new UrumiPose
            {
                Hand = Directions.Between(a.Hand, b.Hand, share),
                Way = Directions.Turning(a.Way, b.Way, share),
                Twist = Maths.Lerp(a.Twist, b.Twist, share),
                Turn = b.Turn,
                Lift = Maths.Lerp(a.Lift, b.Lift, share),
            };
        }
    }
}
