using System;

namespace OpenWorld.Rules.Water
{
    /// <summary>The air a person has left under water, and the harm done once it is gone.</summary>
    public sealed class Lungs
    {
        /// <summary>How long a breath lasts under water when he keeps still, in seconds.</summary>
        public const float LastsFor = 50f;

        /// <summary>How long it takes to get a whole breath back at the surface, in seconds.</summary>
        public const float ComesBackIn = 4f;

        /// <summary>Health lost each second once the air is gone.</summary>
        public const float DrownPerSecond = 14f;

        const float UsedFasterWhenSwimmingHard = 1.6f;

        /// <summary>The air he has left, 1 to 0. At 0 he begins to drown.</summary>
        public float Air { get; private set; } = 1f;

        /// <summary>One step of time. Returns the health he loses in it: nothing while there is air.</summary>
        public float Step(bool headUnder, bool swimmingHard, float dt)
        {
            if (!headUnder)
            {
                Air = MathF.Min(1f, Air + dt / ComesBackIn);
                return 0f;
            }

            float use = swimmingHard ? UsedFasterWhenSwimmingHard : 1f;
            Air = MathF.Max(0f, Air - dt / LastsFor * use);
            if (Air > 0f)
            {
                return 0f;
            }

            return DrownPerSecond * dt;
        }
    }
}
