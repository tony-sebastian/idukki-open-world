namespace OpenWorld.Rules.World
{
    /// <summary>What rain looks and sounds like by how hard it falls (0 to 1) and how far the listener is under a roof (0 to 1).</summary>
    public static class RainFall
    {
        /// <summary>How loud light rain in the open is: it gives way to the heavy rain as that comes up, and is dulled under a roof.</summary>
        public static float LightSound(float rain, float underRoof)
        {
            float there = Maths.Clamp(rain * 2f, 0f, 1f);
            float givesWay = Maths.Clamp(rain * 2f - 1f, 0f, 1f) * 0.6f;
            return there * (1f - givesWay) * (1f - underRoof * 0.75f);
        }

        /// <summary>How loud heavy rain is.</summary>
        public static float HeavySound(float rain, float underRoof)
        {
            return Maths.Clamp(rain * 2f - 0.8f, 0f, 1f) * (1f - underRoof * 0.65f);
        }

        /// <summary>How loud the rain on the roof overhead is.</summary>
        public static float RoofSound(float rain, float underRoof)
        {
            return Maths.Clamp(rain * 1.4f, 0f, 1f) * underRoof * 0.8f;
        }

        /// <summary>How fast the drops fall, in metres a second.</summary>
        public static float Speed(float rain)
        {
            return Maths.Lerp(7f, 10.5f, rain);
        }

        /// <summary>The share of the drops that are drawn: fewer in light rain and on the lower graphics levels (0 lowest to 3).</summary>
        public static float Share(float rain, int graphicsLevel)
        {
            float byLevel =
                graphicsLevel <= 0 ? 0.35f
                : graphicsLevel == 1 ? 0.55f
                : graphicsLevel == 2 ? 0.8f
                : 1f;
            return Maths.Lerp(0.35f, 1f, rain) * byLevel;
        }

        /// <summary>How many splashes are looked for on the ground each frame.</summary>
        public static int Splashes(float rain)
        {
            return rain > 0.6f ? 3 : 1;
        }
    }
}
