using System;

namespace OpenWorld.Rules.Display
{
    /// <summary>The red edge of the picture: it flashes at a knock and stays while he is badly off.</summary>
    public sealed class HurtEdge
    {
        /// <summary>The share of his health under which the bar is red, and the one under which it is yellow.</summary>
        public const float Low = 0.3f;
        public const float Hurt = 0.6f;

        const float FlashOfAnyKnock = 0.35f;
        const float HarmForAFullFlash = 60f;
        const float FadesInASecond = 1.6f;
        const float StaysAtMost = 0.42f;

        float _flash;

        public void Hit(float harm)
        {
            _flash = Maths.Clamp(_flash + FlashOfAnyKnock + harm / HarmForAFullFlash, 0f, 1f);
        }

        /// <summary>How strongly the edge is seen now.</summary>
        public float Step(float dt, float health)
        {
            _flash = Math.Max(0f, _flash - dt * FadesInASecond);
            float stays = Maths.Clamp((Low - health) / Low, 0f, 1f) * StaysAtMost;
            return Math.Max(_flash, stays);
        }
    }
}
