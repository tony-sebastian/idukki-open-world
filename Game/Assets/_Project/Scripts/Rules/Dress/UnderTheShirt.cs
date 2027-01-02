using OpenWorld.Rules;

namespace Idukki.Rules.Dress
{
    /// <summary>
    /// The mundu in his hands, where the shirt hangs over it. Its movement is a recording and the shirt's tail is cloth that may sink in a little: they came
    /// through one another for a moment (P-0134). What lies under the shirt is not seen, so there the mundu lies a little closer to him.
    /// </summary>
    public static class UnderTheShirt
    {
        /// <summary>How much closer, in metres.</summary>
        public const float Closer = 0.010f;

        /// <summary>Further out than this from his middle it is not under the shirt but in his hands.</summary>
        public const float InHisHands = 0.24f;

        const float Hem = 0.84f; // where the shirt ends, over his soles
        const float Full = 0.90f;

        /// <summary>How much closer to him a point of the mundu lies.</summary>
        /// <param name="height">Over his soles.</param><param name="from">From his middle.</param>
        public static float In(float height, float from) =>
            from >= InHisHands ? 0f : Closer * Maths.Clamp((height - Hem) / (Full - Hem), 0f, 1f);
    }
}
