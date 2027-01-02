using System;

namespace OpenWorld.Rules.World
{
    /// <summary>
    /// Lightning under dark cloud, and the thunder that follows it: a flash every quarter to three quarters of a minute, the thunder one
    /// to six seconds after (340 metres for every second between). Chance comes in from outside, as numbers from 0 to 1.
    /// </summary>
    public sealed class Lightning
    {
        /// <summary>The cloud must be at least this dark.</summary>
        public const float DarkEnough = 0.6f;

        const float FadesASecond = 4.5f;

        float _next;
        float _thunderIn;
        bool _thunderToCome;

        /// <summary>How bright the flash still is, 0 to 1.</summary>
        public float Flash { get; private set; }

        /// <summary>The flash as it flickers at a moment of the clock, in seconds.</summary>
        public float Flicker(float seconds)
        {
            if (Flash <= 0f)
            {
                return 0f;
            }

            return Flash * (0.6f + 0.4f * MathF.Sin(seconds * 71f));
        }

        /// <summary>One step of time: the flash fades. True at the moment the thunder is heard.</summary>
        public bool Step(float dt)
        {
            Flash = Maths.Towards(Flash, 0f, dt * FadesASecond);
            if (!_thunderToCome)
            {
                return false;
            }

            _thunderIn -= dt;
            if (_thunderIn > 0f)
            {
                return false;
            }

            _thunderToCome = false;
            return true;
        }

        /// <summary>Counts down to the next flash while the cloud is dark enough. True when it strikes now.</summary>
        public bool Due(float dt, float dark)
        {
            if (dark < DarkEnough)
            {
                return false;
            }

            _next -= dt;
            return _next <= 0f;
        }

        /// <summary>It strikes. The three numbers, 0 to 1: how long until the next, how bright, how long until the thunder.</summary>
        public void Strike(float untilNext, float bright, float thunderAfter)
        {
            _next = Maths.Lerp(14f, 50f, untilNext);
            Flash = Maths.Lerp(0.4f, 1f, bright);
            _thunderIn = Maths.Lerp(1.2f, 6f, thunderAfter);
            _thunderToCome = true;
        }
    }
}
