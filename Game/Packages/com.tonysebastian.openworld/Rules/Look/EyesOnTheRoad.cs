using System;

namespace OpenWorld.Rules.Look
{
    /// <summary>
    /// Where the player looks while he drives: round the vehicle from behind, or by turning the driver's head. The hand is answered at once;
    /// left alone for a moment the view settles, behind the vehicle only while it moves.
    /// </summary>
    public sealed class EyesOnTheRoad
    {
        public const float RestPitch = 13f;

        const float LowestPitch = -8f;
        const float HighestPitch = 60f;
        const float HeadTurns = 120f;
        const float HeadUp = 35f;
        const float HeadDown = 40f;
        const float SettlesAfter = 2.2f;
        const float SettlesAt = 2.5f;
        const float SettlesAboveKmh = 5f;
        const float LeastThatCounts = 1e-6f;
        const float LooksIntoTheRoadWithin = 45f;

        float _leftAloneFor = 100f;

        /// <summary>Degrees round the vehicle, 0 behind it; and down on it.</summary>
        public float OrbitYaw { get; private set; }

        public float OrbitPitch { get; private set; } = RestPitch;

        /// <summary>The driver's head: degrees to the right, and down.</summary>
        public float HeadYaw { get; private set; }

        public float HeadPitch { get; private set; }

        /// <summary>The player is moving the view just now.</summary>
        public bool Looking { get; private set; }

        bool Settles => _leftAloneFor > SettlesAfter;

        /// <summary>How much of the way to its goal something has gone in a moment, that nears it at a rate a second.</summary>
        public static float Ease(float rate, float dt) => 1f - MathF.Exp(-rate * dt);

        /// <summary>How much further ahead one looks at speed: only when facing forward.</summary>
        public float IntoTheRoad => Maths.Clamp(1f - MathF.Abs(OrbitYaw) / LooksIntoTheRoadWithin, 0f, 1f);

        /// <param name="right">Degrees the hand asks for in this moment.</param>
        /// <param name="up">The same, upwards.</param>
        public void Hand(float right, float up, float dt)
        {
            Looking = right * right + up * up > LeastThatCounts;
            _leftAloneFor = Looking ? 0f : _leftAloneFor + dt;
        }

        public void TurnTheHead(float right, float up, float dt)
        {
            HeadYaw = Maths.Clamp(HeadYaw + right, -HeadTurns, HeadTurns);
            HeadPitch = Maths.Clamp(HeadPitch - up, -HeadUp, HeadDown);
            if (!Settles)
            {
                return;
            }

            HeadYaw = Maths.Lerp(HeadYaw, 0f, Ease(SettlesAt, dt));
            HeadPitch = Maths.Lerp(HeadPitch, 0f, Ease(SettlesAt, dt));
        }

        public void GoRound(float right, float up, float kmh, float dt)
        {
            OrbitYaw = Maths.Repeat(OrbitYaw + right + 180f, 360f) - 180f;
            OrbitPitch = Maths.Clamp(OrbitPitch - up, LowestPitch, HighestPitch);
            if (!Settles || kmh <= SettlesAboveKmh)
            {
                return;
            }

            OrbitYaw = Maths.Lerp(OrbitYaw, 0f, Ease(SettlesAt, dt));
            OrbitPitch = Maths.Lerp(OrbitPitch, RestPitch, Ease(SettlesAt, dt));
        }
    }
}
