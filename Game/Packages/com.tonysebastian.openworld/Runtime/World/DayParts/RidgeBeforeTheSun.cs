using UnityEngine;

namespace OpenWorld.World
{
    /// <summary>The hills before the sun: how high the ridge stands there, in degrees, from where the player looks. The sun goes behind it before it
    /// sets.</summary>
    sealed class RidgeBeforeTheSun
    {
        const float None = -90f;
        const float AskedBelow = 40f; // no hill stands higher
        const float ChangesPerSecond = 3f;
        const float Trees = 9f;
        const float Furthest = 4200f;

        float _is = None;
        float _wait;

        /// <summary>As it is seen: it does not jump when he walks from behind a hill.</summary>
        public float Seen { get; private set; } = None;

        public void Step(Vector3 sun, float height, bool byMoon, float dt)
        {
            Seen = Mathf.MoveTowards(Seen, _is, dt * ChangesPerSecond);
            _wait -= dt;
            if (_wait > 0f || byMoon)
            {
                return;
            }

            _wait = 1f;
            bool first = _is <= None;
            Camera eye = Camera.main;
            _is = eye && height <= AskedBelow ? Look(eye.transform.position, new Vector3(sun.x, 0f, sun.z).normalized) : None;
            if (first)
            {
                Seen = _is;
            }
        }

        static float Look(Vector3 from, Vector3 way)
        {
            float best = -5f;
            for (float d = 90f; d < Furthest; d *= 1.13f)
            {
                if (!Ground.TryHeight(from + way * d, out float h))
                {
                    continue;
                }

                float top = h + (d > 300f ? Trees : 0f) - from.y;
                best = Mathf.Max(best, Mathf.Atan2(top, d) * Mathf.Rad2Deg);
            }

            return best;
        }
    }
}
