using System;

namespace OpenWorld.Rules.Nature
{
    /// <summary>Birds that stand about on the ground: they peck, look up, take a few steps, and are gone when somebody comes near.</summary>
    public static class OnTheGround
    {
        /// <summary>No more than so many flocks at a time.</summary>
        public const int FlocksAtMost = 3;

        /// <summary>A flock keeps within so many metres of its middle.</summary>
        public const float KeepsWithin = 5f;

        const float ForgottenFrom = 150f;
        const float Startled = 9f;
        const float StartledByVehicle = 16f;
        const float Goes = 2f;

        /// <summary>Nobody would miss it.</summary>
        public static bool IsForgotten(float metresAway) => metresAway > ForgottenFrom;

        /// <summary>Whether somebody on foot puts it to flight; not one far above or below it.</summary>
        public static bool StartledBySomebody(float metresAway, float higher) => metresAway < Startled && Math.Abs(higher) < 15f;

        /// <summary>Whether a vehicle does; one that stands is only a thing.</summary>
        public static bool StartledByAVehicle(float metresAway, float speed) => speed > Goes && metresAway < StartledByVehicle;

        /// <summary>How far its head is down, 0 to 1. <paramref name="noise"/> wanders between 0 and 1.</summary>
        public static float Pecks(float noise, float now, float seed)
        {
            return Maths.Clamp(noise * 3f - 1.5f, 0f, 1f) * (0.6f + 0.4f * MathF.Abs(MathF.Sin(now * 7f + seed)));
        }

        /// <summary>How briskly it steps, 0 to 1: mostly it stands.</summary>
        public static float Steps(float noise) => Maths.Clamp(noise * 4f - 2.4f, 0f, 1f);

        /// <summary>How far it turns in a second, in degrees.</summary>
        public static float Turns(float noise, float steps, bool strays) => (noise - 0.5f) * 90f * (0.2f + steps) + (strays ? 140f : 0f);

        /// <summary>
        /// Whether a place is one to settle on: open ground that is not steep, not far above or below the watcher, not under water.
        /// </summary>
        public static bool Suits(float higherThanTheWatcher, bool openGround, float upright, bool underWater)
        {
            return Math.Abs(higherThanTheWatcher) <= 45f && openGround && upright >= 0.93f && !underWater;
        }

        /// <summary>
        /// Those that like wet grass settle by water; without any near they still do now and then, and at the last place tried.
        /// </summary>
        public static bool SettlesHere(bool likesWater, bool waterNear, bool lastTry, float dice) =>
            !likesWater || waterNear || lastTry || dice >= 0.7f;
    }
}
