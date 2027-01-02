using System;

namespace OpenWorld.Rules.Water
{
    /// <summary>When a vehicle that goes into the water is seen and heard to splash.</summary>
    public sealed class IntoTheWater
    {
        const float NotAgainFor = 0.7f;
        const float LeastSpeed = 1.2f;

        float _before;
        float _wait;

        public static bool IsBig(float speed) => speed > 4f;

        /// <summary>It touches the water, or goes in deeper at once.</summary>
        /// <param name="splashes">And fast enough, and not a moment after the last, for a splash.</param>
        public bool GoesIn(float submerged, float speed, float dt, out bool splashes)
        {
            _wait -= dt;
            bool goesIn = (_before < 0.03f && submerged >= 0.03f) || submerged > _before + 0.10f;
            _before = submerged;
            splashes = goesIn && _wait <= 0f && speed > LeastSpeed;
            if (splashes)
            {
                _wait = NotAgainFor;
            }

            return goesIn;
        }

        /// <summary>It is out of the water, driven or lifted: the next time it goes in is a new one.</summary>
        public void IsOut(float dt)
        {
            _before = 0f;
            _wait -= dt;
        }

        public static float Loudness(float speed) => MathF.Min(1f, 0.3f + speed / 10f);
    }
}
