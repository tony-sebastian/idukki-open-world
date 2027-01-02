using System;

namespace OpenWorld.Rules.Water
{
    /// <summary>
    /// The rings that run over the water from whatever stirs it: a net of heights round him, each square pulled towards the middle of its four neighbours. The
    /// sum is the wave equation as every textbook has it; the graphics card does it (Art/Shaders/IdukkiRings.shader) with the numbers from here.
    /// </summary>
    public static class RingField
    {
        /// <summary>Squares a side, and how wide one is in metres.</summary>
        public const int Side = 192;
        public const float Square = 0.09f;
        public const float Wide = Side * Square;

        /// <summary>At most so many things stir it in one step; the rest wait for the next.</summary>
        public const int StirsAStep = 8;

        /// <summary>How hard a square is pulled towards its neighbours. Over a half the sum would blow up.</summary>
        public const float Pull = Speed * Speed / (StepsASecond * StepsASecond * Square * Square);

        /// <summary>The share of its speed, and of its height, that a square keeps from step to step.</summary>
        public const float KeepsSpeed = 0.988f;
        public const float KeepsHeight = 0.996f;

        const float Speed = 1.3f; // metres a second: rings of a hand's breadth
        const float StepsASecond = 40f;
        const int MostSteps = 3; // in one picture
        const float LiesStillAfter = 7f;
        const float GoneFarEnough = Wide / 8f;

        /// <summary>The height of a square in the next step.</summary>
        /// <param name="around">The heights of its four neighbours together.</param>
        public static float Next(float here, float before, float around) =>
            (here + (here - before) * KeepsSpeed + Pull * (around - 4f * here)) * KeepsHeight;

        /// <summary>How many steps are due in this picture. What a slow picture cannot make good is let go.</summary>
        public static int StepsDue(ref float owed, float seconds)
        {
            owed += seconds * StepsASecond;
            int due = Math.Min((int)owed, MostSteps);
            owed = Math.Min(owed - due, 1f);
            return due;
        }

        /// <summary>Whether anything still moves, so many seconds after it was last stirred.</summary>
        public static bool IsAlive(float sinceStirred) => sinceStirred < LiesStillAfter;

        /// <summary>By how many whole squares the net moves along with him, when he is so many metres from its middle.</summary>
        public static int MovesBy(float fromTheMiddle) =>
            MathF.Abs(fromTheMiddle) < GoneFarEnough ? 0 : (int)MathF.Round(fromTheMiddle / Square);

        /// <summary>Whether somebody stirs the surface: in it, not under it, and moving against the water.</summary>
        /// <param name="depth">From his soles, in metres.</param>
        public static bool IsStirredBy(float depth, float speed) => depth is > 0.03f and < 2.1f && speed > 0.25f;

        /// <summary>How much of the way to its depth the water is pressed in one step.</summary>
        public const float Presses = 0.45f;

        /// <summary>The height of a square after something has pressed on it.</summary>
        /// <param name="away">How far from the middle of it, as a share of its breadth.</param>
        public static float Pressed(float height, float away, float depth)
        {
            float r = 3f * away * away;
            float there = MathF.Exp(-r);
            return Maths.Lerp(height, -depth * (1f - r) * there, there * Presses);
        }

        /// <summary>
        /// How deep something presses the water down, in metres: a step some centimetres, a jeep at speed a forearm. The ring that leaves is a tenth of it.
        /// </summary>
        public static float Depth(float strength) => Maths.Lerp(0.06f, 0.26f, strength);

        /// <summary>How wide it presses, in metres.</summary>
        public static float Breadth(float strength) => Maths.Lerp(0.22f, 1.1f, strength);
    }
}
