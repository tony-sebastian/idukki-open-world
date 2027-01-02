using System.Numerics;

namespace OpenWorld.Rules.Water
{
    /// <summary>What one step of swimming comes to.</summary>
    public readonly struct SwimStep
    {
        /// <summary>The speed to move him with, over the ground.</summary>
        public readonly Vector3 Velocity;

        /// <summary>How fast he rises against the water (sinks, when below zero).</summary>
        public readonly float Up;

        /// <summary>How fast he moves along, against the water.</summary>
        public readonly float Along;

        public SwimStep(Vector3 velocity, float up, float along)
        {
            Velocity = velocity;
            Up = up;
            Along = along;
        }
    }
}
