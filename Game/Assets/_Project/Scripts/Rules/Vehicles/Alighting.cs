namespace Idukki.Rules.Vehicles
{
    /// <summary>How he leaves a vehicle: onto the ground beside it, or into the water it is in.</summary>
    public enum WayOut
    {
        /// <summary>There is no way out at that place.</summary>
        None,

        /// <summary>He steps out onto the ground.</summary>
        OnFoot,

        /// <summary>He goes into the water and swims.</summary>
        Swimming,
    }

    /// <summary>
    /// Getting out of a vehicle. On land a driver gets out of one that stands, onto ground that is not far below its floor. In water
    /// deep enough to swim in he gets out at once, whatever the vehicle is doing: one that the river carries or that is sinking
    /// never stands still, and the ground is far below it (the owner drove into the river and sat locked in until it lay on the bed).
    /// </summary>
    public static class Alighting
    {
        /// <summary>On land he gets out below this speed, in kilometres an hour.</summary>
        public const float StandsBelowKmh = 5f;

        /// <summary>Ground further than this below the vehicle, in metres, is not ground to step out onto (a drop beside the road).</summary>
        public const float StepDownAtMost = 1.6f;

        /// <summary>
        /// Whether he can get out now. <paramref name="speedKmh"/> is the vehicle's speed; <paramref name="waterAtDoor"/> is how
        /// deep the water is beside it, in metres, 0 where there is none.
        /// </summary>
        public static bool Can(float speedKmh, float waterAtDoor)
        {
            return speedKmh < StandsBelowKmh || Water.Wading.Floats(waterAtDoor);
        }

        /// <summary>
        /// What a place beside the vehicle offers. <paramref name="ground"/>: something to stand on was found under it that is not
        /// itself a moving thing; <paramref name="below"/>: how far that is under the vehicle, in metres; <paramref name="upright"/>:
        /// the vehicle stands on its wheels (out of one that lies on its side he climbs down as far as he must);
        /// <paramref name="water"/>: how deep the water is at that place, 0 where there is none.
        /// </summary>
        public static WayOut At(bool ground, float below, bool upright, float water)
        {
            if (Water.Wading.Floats(water))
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
    }
}
