using System;

namespace OpenWorld.Rules.Vehicles
{
    /// <summary>How hard the road is throwing the body about, 0 (smooth) to 1 (a heavy bump), fading over a moment: drives the rattling.</summary>
    public sealed class Shaking
    {
        const float FadesPerSecond = 3f;

        float _rise;

        public float Now { get; private set; }

        /// <param name="rise">Metres a second the body goes up, as it sees up itself.</param>
        public void Step(float rise, float dt)
        {
            float jolt = MathF.Abs(rise - _rise) / dt;
            _rise = rise;
            Now = MathF.Max(Now - dt * FadesPerSecond, Maths.InverseLerp(1.5f, 9f, jolt));
        }

        /// <summary>It was picked up and put down: that was no bump.</summary>
        public void Still()
        {
            _rise = 0f;
            Now = 0f;
        }
    }
}
