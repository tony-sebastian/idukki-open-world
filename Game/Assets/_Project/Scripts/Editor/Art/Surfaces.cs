using UnityEngine;

namespace Idukki.Editor.Art
{
    /// <summary>
    /// What things look like in daylight, as numbers of a picture (sRGB): how much light they give back, after the usual tables for physically based rendering
    /// (aged concrete 20 to 30%, worn asphalt 8 to 12%, bare soil 17%, rock 20 to 30%, deciduous trees 15 to 18%). A photograph of a surface says how
    /// it varies, not how bright it is: taken as it was, our concrete gave back 5% of the light and was black as coal (P-0083).
    /// </summary>
    public static class Surfaces
    {
        public static readonly Color Concrete = Light(0.28f, 0.275f, 0.25f);
        public static readonly Color Cement = Light(0.33f, 0.32f, 0.29f);
        public static readonly Color Rubble = Light(0.19f, 0.145f, 0.115f);
        public static readonly Color LateriteBlocks = Light(0.22f, 0.11f, 0.07f);
        public static readonly Color RedEarth = Light(0.15f, 0.068f, 0.038f);
        public static readonly Color DirtRoad = Light(0.17f, 0.11f, 0.07f);
        public static readonly Color ClayTiles = Light(0.27f, 0.115f, 0.065f);
        public static readonly Color Wood = Light(0.15f, 0.08f, 0.042f);
        public static readonly Color Asphalt = Light(0.085f, 0.085f, 0.088f);
        public static readonly Color Rock = Light(0.22f, 0.19f, 0.16f);
        public static readonly Color Iron = Light(0.32f, 0.33f, 0.33f);

        /// <summary>Lime and cheap paint after a few years of sun: no colour stays as strong as it was in the pot.</summary>
        public static Color OldPaint(Color fresh)
        {
            Color.RGBToHSV(fresh, out float hue, out float strong, out float bright);
            return Color.HSVToRGB(hue, Mathf.Min(strong * 0.72f, 0.6f), bright * 0.88f);
        }

        /// <summary>The share of red, green and blue light that is given back.</summary>
        static Color Light(float r, float g, float b) => new Color(r, g, b).gamma;
    }
}
