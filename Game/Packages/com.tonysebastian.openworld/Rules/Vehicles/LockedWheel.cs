using System;

namespace OpenWorld.Rules.Vehicles
{
    /// <summary>
    /// A wheel that has come to a stand while the vehicle still goes (after the hand brake, or in the air). The physics engine holds such a wheel with the
    /// smallest drag, and the vehicle slides to a stop as if braked: let go, it has to roll again (P-0145).
    /// </summary>
    public static class LockedWheel
    {
        const float Stands = 2f; // turns a minute
        const float Goes = 0.8f; // metres a second

        /// <summary>The brake at a wheel for this moment, in newton metres.</summary>
        /// <param name="brake">What the engine or the foot holds it back with.</param>
        /// <param name="braked">A foot or a hand is on the brake: then it may lock.</param>
        public static float Brake(float brake, bool braked, float turnsAMinute, float metresPerSecond)
        {
            bool stuck = !braked && MathF.Abs(turnsAMinute) < Stands && MathF.Abs(metresPerSecond) > Goes;
            return stuck ? 0f : brake;
        }
    }
}
