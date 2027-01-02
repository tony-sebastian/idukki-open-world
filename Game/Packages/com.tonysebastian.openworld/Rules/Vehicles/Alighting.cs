using System.Numerics;

namespace OpenWorld.Rules.Vehicles
{
    /// <summary>How he leaves a vehicle: onto the ground beside it, into the water it is in, or off it with a leap.</summary>
    public enum WayOut
    {
        /// <summary>There is no way out at that place.</summary>
        None,

        /// <summary>He steps out onto the ground.</summary>
        OnFoot,

        /// <summary>He is in the water and swims.</summary>
        Swimming,

        /// <summary>It goes or flies: he leaps off and comes down where he comes down.</summary>
        Leaping,
    }

    /// <summary>
    /// Getting out of a vehicle. He is never locked in (the owner, 2026-12-30 and 2027-01-02). Out of one that stands he steps onto ground that is not far
    /// below its floor; in water deep enough to swim in he is beside it at the depth it has sunk to, whatever it is doing; off one that goes or flies he leaps
    /// and takes its speed with him.
    /// </summary>
    public static class Alighting
    {
        /// <summary>He steps out below this speed, in kilometres an hour; above it he has to leap.</summary>
        public const float StandsBelowKmh = 5f;

        /// <summary>Ground further than this below the vehicle, in metres, is not ground to step out onto (a drop beside the road).</summary>
        public const float StepDownAtMost = 1.6f;

        /// <summary>A vehicle is in the water while its floor is no higher over it than this, in metres. Above that it still flies.</summary>
        public const float InItBelow = 0.6f;

        const float LeapsAside = 2.4f; // metres a second
        const float LeapsUp = 2.2f;
        const float HeadOverTheSeat = 0.72f;

        /// <summary>
        /// Whether a single press is enough. Off a vehicle that goes along the road he leaps only when it is meant: the key is held
        /// (<see cref="AskingOut"/>).
        /// </summary>
        /// <param name="waterAtDoor">How deep the water is that it is in, in metres; 0 where there is none.</param>
        /// <param name="rolls">It has wheels on the ground.</param>
        public static bool AtOnce(float speedKmh, float waterAtDoor, bool rolls) => Steps(speedKmh, waterAtDoor) || !rolls;

        /// <summary>He can step or swim out of it; otherwise it takes a leap.</summary>
        public static bool Steps(float speedKmh, float waterAtDoor) =>
            speedKmh < StandsBelowKmh || OpenWorld.Rules.Water.Wading.Floats(waterAtDoor);

        /// <summary>It is in the water, not over it.</summary>
        /// <param name="overIt">How far its floor is over the surface, in metres; less than nothing below it.</param>
        public static bool IsIn(float overIt) => overIt < InItBelow;

        /// <summary>
        /// What a place beside the vehicle offers. <paramref name="ground"/>: something to stand on was found under it that is not
        /// itself a moving thing; <paramref name="below"/>: how far that is under the vehicle, in metres; <paramref name="upright"/>:
        /// the vehicle stands on its wheels (out of one that lies on its side he climbs down as far as he must);
        /// <paramref name="water"/>: how deep the water is at that place, 0 where there is none.
        /// </summary>
        public static WayOut At(bool ground, float below, bool upright, float water)
        {
            if (OpenWorld.Rules.Water.Wading.Floats(water))
            {
                return WayOut.Swimming;
            }

            if (!ground)
            {
                return WayOut.None;
            }

            if (upright && below > StepDownAtMost)
            {
                return WayOut.None;
            }

            return WayOut.OnFoot;
        }

        /// <summary>
        /// How high his feet are when he comes out into the water: as deep as the vehicle lies, never in the bed, never so high that he would stand on it.
        /// </summary>
        public static float AfloatAt(float surface, float floor, float bed) =>
            Maths.Clamp(floor, bed + 0.05f, System.MathF.Max(bed + 0.05f, surface - OpenWorld.Rules.Water.Wading.SwimDepth - 0.1f));

        /// <summary>The speed he leaves it with: its own, and a push off it.</summary>
        /// <param name="outwards">Away from it, level, a length of 1.</param>
        public static Vector3 Leap(Vector3 speed, Vector3 outwards) => speed + outwards * LeapsAside + Vector3.UnitY * LeapsUp;

        /// <summary>Sitting in it he has his head under water.</summary>
        /// <param name="seatUnder">How far his seat is under the surface, in metres.</param>
        public static bool HeadIsUnder(float seatUnder) => seatUnder > HeadOverTheSeat;
    }
}
