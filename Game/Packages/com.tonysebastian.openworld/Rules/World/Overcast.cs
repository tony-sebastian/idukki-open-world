using System;
using System.Numerics;

namespace OpenWorld.Rules.World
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

        /// <summary>
        /// How far his eyes open under dark cloud, in stops: a wet morning is dim, not dusk. At night they have got used to the
        /// dark, and open farther still when clouds hide the moon (P-0117).
        /// </summary>
        /// <param name="day">How much daylight the hour gives, 0 to 1.</param>
        public static float EyesOpen(float cloud, float dark, float day)
        {
            float thick = MathF.Max(dark, cloud * 0.35f);
            return 1.15f * thick * Maths.Clamp(day * 2f - 0.6f, 0f, 1f) + (0.5f + 0.5f * thick) * Maths.Clamp(2.9f - day * 7f, 0f, 1f);
        }

        /// <summary>The light of a flash on the sky's own light and in the haze, and on the sun's strength.</summary>
        public const float FlashOnTheSun = 1.4f;
        const float FlashOnTheSky = 0.35f;
        const float FlashInTheHaze = 0.15f;

        static readonly Vector3 CloudySun = new Vector3(0.86f, 0.91f, 1f);
        static readonly Vector3 CloudySky = new Vector3(0.95f, 1f, 1.05f);
        static readonly Vector3 CloudyHaze = new Vector3(0.70f, 0.74f, 0.76f);
        static readonly Vector3 FlashColour = new Vector3(0.75f, 0.8f, 1f);
        static readonly Vector3 Brightness = new Vector3(0.2126f, 0.7152f, 0.0722f);

        /// <summary>The sun's colour behind cloud.</summary>
        public static Vector3 SunColour(Vector3 fair, float cloud)
        {
            return Vector3.Lerp(fair, CloudySun, cloud * 0.85f);
        }

        /// <summary>Under cloud the light comes from the whole sky, evenly and without its blue.</summary>
        /// <param name="keep">How much of its brightness this part of the sky keeps under full cloud.</param>
        public static Vector3 SkyColour(Vector3 fair, float keep, float cloud, float dark, float flash)
        {
            Vector3 dull = CloudySky * (Vector3.Dot(fair, Brightness) * keep);
            return Vector3.Lerp(fair, dull, cloud) * SkyLight(dark) + Vector3.One * (flash * FlashOnTheSky);
        }

        /// <param name="day">How light the hour is, 0 at night to 1.</param>
        public static Vector3 HazeColour(Vector3 fair, float cloud, float dark, float day, float flash)
        {
            Vector3 dull = CloudyHaze * (HazeLight(dark) * MathF.Max(0.018f, day));
            return Vector3.Lerp(fair, dull, cloud) + FlashColour * (flash * FlashInTheHaze);
        }
    }
}
