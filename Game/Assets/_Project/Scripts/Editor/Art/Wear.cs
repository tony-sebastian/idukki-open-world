using UnityEngine;

namespace Idukki.Editor.Art
{
    /// <summary>What years of rain have done to a surface, each from 0 to 1 (shader OpenWorld/Weathered).</summary>
    public readonly struct Wear
    {
        /// <summary>Red earth from the ground, green and black where it stays wet, streaks under ledges, paint gone pale in patches.</summary>
        public readonly float Mud;
        public readonly float Damp;
        public readonly float Streaks;
        public readonly float Pale;
        public readonly Color StreakColour;

        /// <summary>How bright it still is, for the plain picture of it from far off.</summary>
        public readonly float Mean;

        public Wear(float mud, float damp, float streaks, float pale, Color streakColour, float mean)
        {
            Mud = mud;
            Damp = damp;
            Streaks = streaks;
            Pale = pale;
            StreakColour = streakColour;
            Mean = mean;
        }
    }
}
