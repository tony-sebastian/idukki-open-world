using System;

namespace OpenWorld.Rules.Vehicles
{
    /// <summary>Metal that slides along metal: sparks from a certain speed and pressure on, more of both, never a firework.</summary>
    public static class Scrape
    {
        /// <summary>Slower than this it only rubs, in metres a second.</summary>
        public const float From = 2f;

        /// <summary>However hard and fast, in sparks a second.</summary>
        public const float AtMost = 90f;

        const float PressedFully = 2.5f; // newtons for each kilogram of it
        const float ForEachMetre = 14f;

        /// <param name="slides">How fast the two go along each other, in metres a second.</param>
        /// <param name="press">How hard they lean on each other, in newtons for each kilogram.</param>
        public static float SparksASecond(float slides, float press) =>
            slides < From ? 0f : MathF.Min(AtMost, (slides - From) * ForEachMetre * Math.Clamp(press / PressedFully, 0f, 1f));
    }
}
