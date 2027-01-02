using System;
using System.Numerics;

namespace OpenWorld.Rules.World
{
    /// <summary>
    /// Whether the shadow of something falls where shadows are drawn. What stands outside can still throw one in, the further the lower the sun stands.
    /// </summary>
    public readonly struct ThrownShadow
    {
        /// <summary>No shadow is followed further than this, in metres: at sunset they have no end.</summary>
        public const float Longest = 150f;

        readonly Vector3 _light;

        /// <param name="light">The way the light goes, a length of 1; down by day.</param>
        public ThrownShadow(Vector3 light) => _light = light;

        /// <summary>How long the shadow of something so high is, along the light, in metres.</summary>
        public float Length(float high) => -_light.Y * Longest <= high ? Longest : high / -_light.Y;

        /// <summary>How far from the eye the picture's corners are where its shadows end: those are told straight ahead.</summary>
        /// <param name="ahead">As far as this, straight ahead, there are shadows.</param>
        /// <param name="opening">The angle the eye sees from top to bottom, in degrees.</param>
        /// <param name="wide">How much wider than high the picture is.</param>
        public static float Corner(float ahead, float opening, float wide)
        {
            float half = MathF.Tan(opening * MathF.PI / 360f);
            return ahead * MathF.Sqrt(1f + half * half * (1f + wide * wide));
        }

        /// <param name="middle">From the eye to the middle of the thing, in metres.</param>
        /// <param name="high">From its top to the ground below it.</param>
        /// <param name="shadows">So far from the eye there are shadows.</param>
        public bool FallsWithin(Vector3 middle, float high, float shadows)
        {
            // The place on its way down that comes nearest to the eye.
            float along = Maths.Clamp(-Vector3.Dot(middle, _light), 0f, Length(high));
            return (middle + _light * along).Length() < shadows + high * 0.5f;
        }
    }
}
