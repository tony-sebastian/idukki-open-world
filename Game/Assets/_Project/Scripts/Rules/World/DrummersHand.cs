using System;
using OpenWorld.Rules;
using OpenWorld.Rules.World;

namespace Idukki.Rules.World
{
    /// <summary>A drummer's hand between two strokes: up as far as the time to the next allows, and down on the beat.</summary>
    public static class DrummersHand
    {
        /// <summary>Where a hand rests that has nothing to strike, in metres over the hide.</summary>
        public const float Rests = 0.05f;

        const float Highest = 0.17f;

        /// <summary>
        /// Which beats a hand plays: every so many, from which on. Of the beats he plays, a drummer's hands take turns; cymbals need both hands for each.
        /// </summary>
        public static (int Every, int From) Beats(bool drum, bool left, int every, int shift)
        {
            int apart = drum ? every * 2 : every;
            int first = drum && left ? shift + every : shift;
            return (apart, first % apart);
        }

        /// <summary>Metres over the hide.</summary>
        public static float Height(Stroke stroke)
        {
            float all = MathF.Max(0.05f, stroke.Since + stroke.Until);
            float share = Maths.Clamp(stroke.Since / all, 0f, 1f);
            float most = MathF.Min(Highest * (0.55f + 0.45f * stroke.Force), all * 0.55f);
            float arc = MathF.Max(0f, MathF.Sin(MathF.PI * MathF.Pow(share, 0.85f)));
            return most * MathF.Pow(arc, 0.9f);
        }

        /// <summary>How hard a stroke still rings in him, 0 to 1: his head goes with it.</summary>
        public static float Rings(Stroke stroke) => stroke.Force * Maths.Clamp(1f - stroke.Since * 5f, 0f, 1f);
    }
}
