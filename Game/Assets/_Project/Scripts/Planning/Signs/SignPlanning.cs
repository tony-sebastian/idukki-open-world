using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Planning
{
    /// <summary>Direction signs before junctions: which place lies left, right and ahead, and how far, by the shortest good road. Worked out once for the whole
    /// world.</summary>
    public static partial class SignPlanning
    {
        const float Before = 28f;
        const float NextTooClose = 50f;
        const float SignedRoad = 4.4f; // metres before the junction; a stretch shorter than this has its sign at the junction before; narrower roads get none

        // One way out of a junction: along a road, up or down its samples, to the next junction (or -1: the road ends).
        sealed class Arm
        {
            public int From { get; set; }
            public int To { get; set; } = -1;
            public int Run { get; set; }
            public int Sample { get; set; }
            public int Step { get; set; }
            public float Length { get; set; }
        }

        sealed class Goal
        {
            public string Name { get; set; }
            public int Rank { get; set; }
            public float Reach { get; set; }
            public int[] Out { get; set; }
            public float[] Far { get; set; }
        }

        /// <summary>Every sign of the world, in metres from its south-west corner.</summary>
        public static List<Sign> Plan(WorldPlan plan) => new SignPlan(plan).Run();

        // The way a road leaves a junction, judged some eighteen metres out, where its own course shows.
        static Vector2 Direction(Run r, int sample, int step)
        {
            int to = Mathf.Clamp(sample + step * 9, 0, r.Count - 1);
            return (r.P[to] - r.P[sample]).normalized;
        }

        static Turn TurnOf(Vector2 enter, Vector2 leave)
        {
            float right = -Vector2.SignedAngle(enter, leave);
            return Mathf.Abs(right) < 38f ? Turn.Ahead
                : right < 0f ? Turn.Left
                : Turn.Right;
        }
    }
}
