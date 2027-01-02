using System;

namespace OpenWorld.Rules.Vehicles
{
    /// <summary>
    /// How a driver here works wheel and pedals: he steers for a spot on his lane, further off the faster he goes, slows for bends and
    /// for what is ahead, and keeps left. All distances are in metres, all speeds in metres a second, all angles in degrees.
    /// </summary>
    public static class AtTheWheel
    {
        /// <summary>How hard he likes to brake.</summary>
        public const float Braking = 2.6f;

        /// <summary>How much room he leaves to what stands ahead.</summary>
        public const float Gap = 2.6f;

        const float BacksAt = 1.6f;
        const float SidewaysG = 0.17f;
        const float ToTheEdge = 0.25f;

        /// <summary>How far off the spot is he steers for.</summary>
        public static float Reach(float speed) => Maths.Clamp(3.5f + speed * 0.75f, 4f, 13f);

        /// <summary>How far he turns the wheel for a spot so far off and at such an angle to his nose: -1 to 1.</summary>
        public static float Steer(float angle, float metres, float wheelbase, float fullLock)
        {
            float wheel = MathF.Atan(2f * wheelbase * MathF.Sin(angle * MathF.PI / 180f) / MathF.Max(2f, metres)) * 180f / MathF.PI;
            return Maths.Clamp(wheel / MathF.Max(6f, fullLock), -1f, 1f);
        }

        /// <summary>The speed from which he comes to a stand within a distance.</summary>
        public static float ToStandWithin(float metres, float braking = Braking) => MathF.Sqrt(2f * braking * MathF.Max(0f, metres));

        /// <summary>
        /// How fast he may be now for a bend that is so far off. The road turns by <paramref name="turn"/> over <paramref name="length"/>.
        /// </summary>
        public static float ForABend(float turn, float length, float metresAway)
        {
            float radians = turn * MathF.PI / 180f;
            if (radians < 0.03f)
            {
                return float.MaxValue;
            }

            float slowly = SidewaysG * 9.81f * MathF.Max(3f, length / radians);
            return MathF.Sqrt(slowly + 2f * Braking * 0.6f * metresAway);
        }

        /// <summary>Slow until the nose points down the new road.</summary>
        public static float WhileTurning(float angle)
        {
            float round = Maths.Clamp((MathF.Abs(angle) - 18f) / 37f, 0f, 1f);
            return round <= 0f ? float.MaxValue : Maths.Lerp(9f, 2.1f, round);
        }

        /// <summary>He does not drive past the man he is after.</summary>
        public static float BehindHisMan(float metres) => 1.5f + ToStandWithin(metres - 9f);

        /// <summary>He is as good as there and stays.</summary>
        public static bool Stands(float wanted, float speed) => wanted < 0.4f && speed < 1.4f;

        /// <summary>The pedals: above 0 gas, below it the brake; and never the brake, which is reverse, when he hardly moves.</summary>
        public static float Pedal(float wanted, float speed)
        {
            float gas = Maths.Clamp((wanted - speed) * 0.45f, -1f, 1f);
            return Stands(wanted, speed) || (speed < 1.4f && gas < 0f) ? 0f : gas;
        }

        /// <summary>The pedals while he backs off: at a walk, whatever the engine could do.</summary>
        public static float BackingOff(float speed)
        {
            if (speed > -BacksAt)
            {
                return -0.35f;
            }

            return speed < -BacksAt * 1.4f ? 0.3f : 0f;
        }

        /// <summary>How far ahead he looks for what stands in his way.</summary>
        public static float Looks(float speed, float halfLength) =>
            halfLength * 0.5f + Gap + 2f + speed * speed / (2f * Braking) + speed * 0.4f;

        /// <summary>
        /// Where he keeps on the road, to the left of its middle. Into a sharp left turn he swings out to the far side first: no vehicle
        /// turns as short as the inner lane does. But not when somebody comes towards him: then he keeps to the edge, turning or not.
        /// </summary>
        /// <param name="halfRoad">Half the road's width.</param>
        /// <param name="halfWidth">Half his own.</param>
        /// <param name="leftTurn">How far the road turns to the left here.</param>
        /// <param name="over">0: in his lane, 1: over on the other side, round something that stands there.</param>
        /// <param name="edge">0: in the middle of his lane, 1: right at the edge.</param>
        public static float LeftOfTheMiddle(float halfRoad, float halfWidth, float leftTurn, float over, float edge)
        {
            float side = Maths.Lerp(1f - 2f * over, -1f, Maths.Clamp((leftTurn - 35f) / 45f, 0f, 1f));
            float most = halfRoad - halfWidth - ToTheEdge;
            return Maths.Lerp(Math.Min(halfRoad * 0.5f, most) * side, most, edge);
        }
    }
}
