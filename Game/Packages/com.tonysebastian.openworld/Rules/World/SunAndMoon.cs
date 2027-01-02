using System;
using System.Numerics;

namespace OpenWorld.Rules.World
{
    /// <summary>Where the sun and the moon stand over Idukki at an hour of the day. Up is +Y, north +Z, east +X.</summary>
    public static class SunAndMoon
    {
        /// <summary>Idukki's latitude, in degrees north.</summary>
        public const float Latitude = 9.85f;

        /// <summary>How far south of the equator the sun stands in the season of the game, in degrees (negative is south).</summary>
        public const float SunSouth = -12f;

        /// <summary>The hour at which the sun is highest.</summary>
        public const float SolarNoon = 12.35f;

        const float DegreesAnHour = 15f;
        const float ToRadians = MathF.PI / 180f;
        const float ToDegrees = 180f / MathF.PI;
        const float MoonBehindTheSun = 11.4f;

        /// <summary>The way to the sun.</summary>
        public static Vector3 SunAt(float hour)
        {
            float turn = (hour - SolarNoon) * DegreesAnHour * ToRadians;
            float latitude = Latitude * ToRadians;
            float south = SunSouth * ToRadians;
            float east = -MathF.Cos(south) * MathF.Sin(turn);
            float up = MathF.Sin(latitude) * MathF.Sin(south) + MathF.Cos(latitude) * MathF.Cos(south) * MathF.Cos(turn);
            float north = MathF.Cos(latitude) * MathF.Sin(south) - MathF.Sin(latitude) * MathF.Cos(south) * MathF.Cos(turn);
            return Vector3.Normalize(new Vector3(east, up, north));
        }

        /// <summary>The way to the moon. It is nearly full and stands where the sun is not: a night one can see in.</summary>
        public static Vector3 MoonAt(float hour)
        {
            Vector3 sun = SunAt(Maths.Repeat(hour + MoonBehindTheSun, 24f));
            return Vector3.Normalize(new Vector3(sun.X, sun.Y * 0.96f, sun.Z + 0.34f));
        }

        /// <summary>How high the sun stands, in degrees above the horizon (below it, when negative).</summary>
        public static float Elevation(float hour)
        {
            return MathF.Asin(SunAt(hour).Y) * ToDegrees;
        }
    }
}
