using Idukki.Rules.Body;

namespace Idukki.Rules.OnFoot
{
    /// <summary>Coming down on his feet: light, heavy, or rolled out of when he was moving.</summary>
    public static class Landing
    {
        /// <summary>Coming down faster than this he is taken up with the landing for a moment, in metres a second.</summary>
        public const float HeavyAbove = 3.6f;

        /// <summary>Coming down faster than this with speed forward, he rolls.</summary>
        public const float RollAbove = 6.5f;

        /// <summary>How long a roll takes, in seconds.</summary>
        public const float RollFor = 0.95f;

        const float RollsWhenMovingAt = 1.2f;
        const float HarmLeftByARoll = 0.45f;
        const float ShortestHeavy = 0.3f;
        const float LongestHeavy = 0.9f;
        const float LongestHeavyAt = 10f;

        /// <summary>What a landing comes to, for the speed he came down at and the speed he carried along the ground.</summary>
        public static Landed After(float fallSpeed, float alongSpeed)
        {
            float weight = Maths.Clamp(0.5f + fallSpeed / 8f, 0f, 1f);
            float hurt = Health.DamageForFall(fallSpeed);
            if (fallSpeed > RollAbove && alongSpeed > RollsWhenMovingAt)
            {
                return new Landed(HowHeLands.Rolling, RollFor, hurt * HarmLeftByARoll, weight);
            }

            if (fallSpeed > HeavyAbove)
            {
                float busy = Maths.Lerp(ShortestHeavy, LongestHeavy, Maths.InverseLerp(HeavyAbove, LongestHeavyAt, fallSpeed));
                return new Landed(HowHeLands.Heavily, busy, hurt, weight);
            }

            return new Landed(HowHeLands.Lightly, 0f, hurt, weight);
        }
    }
}
