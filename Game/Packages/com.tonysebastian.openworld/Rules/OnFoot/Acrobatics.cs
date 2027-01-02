using System;
using System.Numerics;

namespace OpenWorld.Rules.OnFoot
{
    /// <summary>
    /// A little beyond a person, never a superman: a second jump in the air is a flip, the dive key rolls or slides, and with a wall
    /// beside him at a run he takes a few steps along it and can kick off.
    /// </summary>
    public static class Acrobatics
    {
        /// <summary>How long a flip takes, in seconds.</summary>
        public const float FlipFor = 0.62f;

        /// <summary>How long a slide lasts.</summary>
        public const float SlideFor = 0.85f;

        /// <summary>How fast a slide begins, in metres a second.</summary>
        public const float SlideSpeed = 6.2f;

        /// <summary>How fast he rolls along the ground.</summary>
        public const float RollSpeed = 3.6f;

        /// <summary>How long he can run along a wall.</summary>
        public const float WallFor = 0.95f;

        /// <summary>Slower than this along the ground there is no running along a wall.</summary>
        public const float WallRunFrom = 3.2f;

        /// <summary>Starting along a wall he rises at no less than this.</summary>
        public const float WallRunLift = 1.3f;

        const float FlipLift = 3.7f;
        const float RisingKeptInAFlip = 0.4f;
        const float TooFastDownToFlip = -7f;
        const float SlideEndsAt = 1.4f;
        const float SlidesFrom = 3f;
        const float KickAlong = 3.6f;
        const float KickAway = 3.2f;
        const float KickUp = 3.9f;
        const float LeastAlongAWall = 3.4f;
        const float LostAlongAWall = 0.8f;
        const float PressedToTheWall = 0.5f;
        const float WeightOnAWall = 0.32f;

        /// <summary>How far round he is a moment later, in degrees: forwards when the way is 1, backwards when it is -1.</summary>
        public static float Spun(float spin, float way, float dt)
        {
            return Maths.Towards(spin, 360f * way, 360f / FlipFor * dt);
        }

        /// <summary>He has come all the way round.</summary>
        public static bool FlipIsDone(float spin)
        {
            return MathF.Abs(spin) >= 360f;
        }

        /// <summary>Dropping faster than this, it is too late to flip.</summary>
        public static bool CanFlip(float rising)
        {
            return rising > TooFastDownToFlip;
        }

        /// <summary>How fast he rises as he tucks into a flip.</summary>
        public static float FlipRise(float rising)
        {
            return MathF.Max(rising, 0f) * RisingKeptInAFlip + FlipLift;
        }

        /// <summary>At a run the dive key is a slide; slower, a roll.</summary>
        public static bool Slides(float alongSpeed)
        {
            return alongSpeed > SlidesFrom;
        }

        /// <summary>How fast he slides with so much of the slide still to go.</summary>
        public static float SlideSpeedWith(float secondsLeft)
        {
            return Maths.Lerp(SlideEndsAt, SlideSpeed, secondsLeft / SlideFor);
        }

        /// <summary>His speed as he kicks off a wall he was running along: on along it, away from it, and up.</summary>
        public static Vector3 KickOff(Vector3 alongTheWall, Vector3 outOfTheWall)
        {
            return alongTheWall * KickAlong + outOfTheWall * KickAway + Vector3.UnitY * KickUp;
        }

        /// <summary>
        /// His speed a moment later while he runs along a wall: held to it, losing a little pace, and only a third of his weight
        /// pulling him down.
        /// </summary>
        public static Vector3 AlongWall(Vector3 alongTheWall, Vector3 outOfTheWall, float alongSpeed, float rising, float gravity, float dt)
        {
            float pace = MathF.Max(LeastAlongAWall, alongSpeed - LostAlongAWall * dt);
            Vector3 velocity = alongTheWall * pace - outOfTheWall * PressedToTheWall;
            velocity.Y = rising - gravity * WeightOnAWall * dt;
            return velocity;
        }

        /// <summary>A wall he can run along: upright, fixed, and not met head on.</summary>
        /// <param name="up">How far it leans: the upward part of its normal.</param>
        /// <param name="headOn">His way against its normal: -1 straight into it, 0 along it.</param>
        public static bool CanRunAlong(float up, bool loose, float headOn) => System.Math.Abs(up) < 0.2f && !loose && headOn > -0.6f;
    }
}
