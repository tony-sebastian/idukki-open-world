using System;

namespace OpenWorld.Rules.People
{
    /// <summary>
    /// A face that is alive: it blinks, now and then twice running, its mouth moves while he speaks, and it shows when he is glad or afraid.
    /// </summary>
    public sealed class LivingFace
    {
        const float ShutsIn = 0.07f;
        const float OpensIn = 0.14f;
        const float OnceMore = 0.17f;
        const float OnceMoreAfter = 0.28f;

        uint _dice;
        float _next;
        bool _closing;

        /// <param name="who">Any number: no two blink together.</param>
        public LivingFace(int who)
        {
            _dice = (uint)who * 2654435761u | 1u;
            _next = 1f + Roll() * 4f;
        }

        /// <summary>How far the eyes are shut, 0 to 1.</summary>
        public float Lids { get; private set; }

        /// <summary>How far the mouth is open, 0 to 1.</summary>
        public float Mouth { get; private set; }

        public float Glad { get; private set; }

        public float Afraid { get; private set; }

        /// <summary>Syllables: four or five a second, uneven, with short stops.</summary>
        /// <param name="uneven">Any change between 0 and 1, a few times a second.</param>
        /// <param name="stops">Any slower one.</param>
        public static float Syllables(float seconds, float uneven, float stops)
        {
            return Maths.Clamp(MathF.Abs(MathF.Sin(seconds * 13.5f + uneven * 5f)) * Maths.Clamp(stops * 3f - 0.6f, 0f, 1f), 0f, 1f);
        }

        /// <param name="mouth">How far it would be open now for what he says.</param>
        /// <param name="mood">-1 afraid or angry, 0 at rest, 1 friendly.</param>
        public void Step(float mouth, float mood, float dt)
        {
            Blink(dt);
            Mouth = Maths.Lerp(Mouth, mouth, 1f - MathF.Exp(-22f * dt));
            Glad = Maths.Towards(Glad, Maths.Clamp(mood, 0f, 1f), dt * 2.5f);
            Afraid = Maths.Towards(Afraid, Maths.Clamp(-mood, 0f, 1f), dt * 4f);
        }

        /// <summary>Nobody sees him any more.</summary>
        public void Rest()
        {
            Lids = 0f;
            Mouth = 0f;
            Glad = 0f;
            Afraid = 0f;
        }

        // Shut in 70 thousandths of a second, open again in twice that; every two to six seconds, one time in six twice.
        void Blink(float dt)
        {
            _next -= dt;
            if (_next <= 0f && !_closing)
            {
                _closing = true;
                _next = Roll() < OnceMore ? OnceMoreAfter : 2f + 4f * Roll();
            }

            Lids = Maths.Clamp(Lids + (_closing ? dt / ShutsIn : -dt / OpensIn), 0f, 1f);
            if (Lids >= 1f)
            {
                _closing = false;
            }
        }

        float Roll()
        {
            _dice ^= _dice << 13;
            _dice ^= _dice >> 17;
            _dice ^= _dice << 5;
            return (_dice & 0xFFFFFF) / 16777216f;
        }
    }
}
