using System;

namespace OpenWorld.Rules.Display
{
    /// <summary>How much ground the small map shows from its middle to its rim: more the faster he goes.</summary>
    public static class MapSight
    {
        public const float NearMetres = 120f;
        public const float FarMetres = 300f;
        public const float FarAtKmh = 90f;

        /// <summary>How quickly the map follows a change of speed, in shares a second.</summary>
        const float Follows = 1.5f;

        public static float Metres(float kmh)
        {
            return Maths.Lerp(NearMetres, FarMetres, Maths.Clamp(kmh / FarAtKmh, 0f, 1f));
        }

        public static float Ease(float metres, float kmh, float dt)
        {
            return Maths.Lerp(metres, Metres(kmh), 1f - (float)Math.Exp(-Follows * dt));
        }
    }
}
