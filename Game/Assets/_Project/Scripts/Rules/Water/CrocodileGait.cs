using System;
using OpenWorld.Rules;

namespace Idukki.Rules.Water
{
    /// <summary>
    /// How a crocodile gets about, in numbers: it gathers speed and turns slowly, bends into a turn, dives and comes up, and dries when it leaves the water.
    /// </summary>
    public sealed class CrocodileGait
    {
        const float BendsPerDegree = 0.35f;
        const float BendsAtMost = 24f;
        const float ClimbsPerSecond = 2f;
        const float PutThereAbove = 3f;
        const float Afloat = 0.03f;

        public CrocodileGait(float heading, float depth)
        {
            Heading = heading;
            Depth = depth;
        }

        public float Speed { get; private set; }

        /// <summary>Which way it points, in degrees.</summary>
        public float Heading { get; private set; }

        /// <summary>How far its back is under the water, in metres.</summary>
        public float Depth { get; private set; }

        /// <summary>How far its body is bent sideways, in degrees.</summary>
        public float Bend { get; private set; }

        /// <summary>1 with all its weight on the ground, 0 afloat.</summary>
        public float Dry { get; private set; }

        /// <summary>It turns towards a direction. None: it is there already, and straightens.</summary>
        public void Turn(float? wanted, float degreesASecond, float dt)
        {
            float before = Heading;
            if (wanted is { } way)
            {
                Heading += Maths.Towards(0f, Maths.DeltaAngle(Heading, way), degreesASecond * dt);
            }

            float bend = Maths.Clamp((Heading - before) / dt * BendsPerDegree, -BendsAtMost, BendsAtMost);
            Bend = Maths.Lerp(Bend, bend, 5f * dt);
        }

        public void Quicken(float wanted, float perSecond, float dt) => Speed = Maths.Towards(Speed, wanted, perSecond * dt);

        public void Stop() => Speed = 0f;

        /// <summary>The height it is at after this step: under the water by its depth, never through the bed, and no jumps.</summary>
        /// <param name="surface">The height of the water there; none on land.</param>
        public float Rise(float now, float bed, float? surface, float wantedDepth, float divesPerSecond, float dt)
        {
            Depth = surface == null ? CrocodileMind.EyesOut : Maths.Towards(Depth, wantedDepth, divesPerSecond * dt);
            float to = MathF.Max(bed, surface - Depth ?? bed);

            Dry = Maths.Towards(Dry, surface != null && to > bed + Afloat ? 0f : 1f, dt * 1.2f);
            return MathF.Abs(now - to) > PutThereAbove ? to : Maths.Towards(now, to, ClimbsPerSecond * dt);
        }
    }
}
