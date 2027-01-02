using OpenWorld.Rules.Water;

namespace OpenWorld.Rules.Body
{
    /// <summary>
    /// How a movement of the body begins and how fast it plays. Walking, jogging, running and standing are one blend by speed, called
    /// the locomotion; everything else is a clip of its own, by its name.
    /// </summary>
    public static class ShownMovement
    {
        const float Quick = 0.08f;
        const float Ordinary = 0.18f;
        const float AfterARoll = 0.25f;
        const float InWater = 0.45f; // his legs take their time in it

        /// <summary>Seconds in which one goes over into the next. <paramref name="next"/> is null for the locomotion.</summary>
        public static float Fade(string before, string next)
        {
            switch (next)
            {
                case null:
                    return before is "Roll" or "Land" ? AfterARoll
                        : before is Strokes.Tread or Strokes.Swim ? InWater
                        : Ordinary;
                case Strokes.Tread:
                case Strokes.Swim:
                    return before is "Dive" or "SwimUnder" ? Ordinary : InWater;
                case "Climb":
                case ShownJump.OnTheSpot:
                case ShownJump.AtARun:
                case ShownJump.ComesDown:
                case "Land":
                case "FlipLoop":
                case "Slide":
                case "Guard":
                case "Punch":
                case "Jab":
                case "Dive":
                    return Quick;
                default:
                    return Ordinary;
            }
        }

        /// <summary>How fast a clip plays: a climb in the time it takes, a stroke by how fast he swims.</summary>
        public static float Plays(string now, float climbSeconds, float speed)
        {
            switch (now)
            {
                case "Climb":
                    return 0.667f / System.Math.Max(0.2f, climbSeconds);
                case ShownJump.AtARun:
                    return 0.88f;
                case "Land":
                    return 1.4f;
                case "Roll":
                    return 1.45f;
                case "FlipLoop":
                    return 1.2f;
                case "Punch":
                case "Jab":
                    return 1.55f;
                case "Swim":
                case "SwimUnder":
                    return Maths.Clamp(speed / 1.1f, 0.7f, 1.5f);
                default:
                    return 1f;
            }
        }

        /// <summary>
        /// Through his own eyes the body stands a little behind the eye, further at a run, so that looking down he sees his chest, arms and
        /// feet, and never the inside of a face.
        /// </summary>
        public static float BehindTheEye(float speed) => Maths.Lerp(0.15f, 0.26f, Maths.InverseLerp(1.5f, 4.5f, speed));
    }
}
