using System;

namespace Idukki.Rules.World
{
    /// <summary>What cloud and wet take away from a fair day's light, as shares of what the day gives.</summary>
    public static class Overcast
    {
        /// <summary>The share of the sun's strength that comes through.</summary>
        public static float Sun(float cloud, float dark)
        {
            return Maths.Lerp(1f, Maths.Lerp(0.40f, 0.16f, dark), cloud);
        }

        /// <summary>The share of the shadows' depth that is left.</summary>
        public static float Shadow(float cloud)
        {
            return Maths.Lerp(1f, 0.35f, cloud);
        }

        /// <summary>The share of the sky's own light that is left under dark cloud.</summary>
        public static float SkyLight(float dark)
        {
            return Maths.Lerp(1f, 0.55f, dark);
        }

        /// <summary>The share of the reflections that is left.</summary>
        public static float Reflections(float cloud, float dark)
        {
            return Maths.Lerp(1f, 0.55f, MathF.Max(cloud * 0.6f, dark));
        }

        /// <summary>How light the haze is under dark cloud.</summary>
        public static float HazeLight(float dark)
        {
            return Maths.Lerp(1f, 0.42f, dark);
        }

        /// <summary>How many times smoother a wet road is than a dry one.</summary>
        public static float WetSmoother(float wet)
        {
            return Maths.Lerp(1f, 1.55f, wet);
        }

        /// <summary>The share of its colour a wet road keeps: it is darker.</summary>
        public static float WetDarker(float wet)
        {
            return Maths.Lerp(1f, 0.42f, wet);
        }
    }
}
