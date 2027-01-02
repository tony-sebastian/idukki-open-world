using System;
using System.Numerics;

namespace OpenWorld.Rules.Water
{
    /// <summary>
    /// How a person moves in water too deep to stand in. Water is eight hundred times as dense as air: what moves in it is slowed by the
    /// square of its speed against the water, not against the bank, so he is carried by the current and loses the speed of a dive within a
    /// body's length or two. Full lungs lift him near the surface; some seven metres down they are pressed small and he no longer rises
    /// by himself.
    /// </summary>
    public static class Swimming
    {
        /// <summary>
        /// His speed at the surface with an easy stroke, in metres a second. A strong swimmer's, not an ordinary one's: at an ordinary
        /// swimmer's 0.9 a river of the hills, which runs at 1 to 1.5, held him where he was (the owner, 2026-12-29: "when I enter the
        /// water I'm stuck, very hard to move").
        /// </summary>
        public const float EasySpeed = 1.3f;

        /// <summary>His speed at the surface swimming hard: about the fastest a man swims, and faster than the rivers here run.</summary>
        public const float HardSpeed = 2.0f;

        /// <summary>How fast his body turns to lie along the way he swims under water, in degrees a second.</summary>
        public const float LeanPerSecond = 120f;

        /// <summary>The depth at which he rides the surface when he keeps still and upright, soles to surface.</summary>
        public const float FloatUpright = 1.42f;

        /// <summary>The depth at which he rides the surface stretched out and moving.</summary>
        public const float FloatFlat = 1.02f;

        /// <summary>
        /// Swimming forward at the surface he goes under when he looks down more steeply than this: the downward part of where he
        /// looks, 0.42 being about 25 degrees below level. Less than that is how anyone looks at the water ahead, and how the
        /// camera behind him looks at him. (The owner, 2026-12-30: "if I point my mouse downwards and try to swim, it should dive".)
        /// </summary>
        public const float LooksDownPast = 0.42f;

        const float Drag = 1.15f;
        const float PlungeDrag = 0.75f;
        const float UnderSpeed = 1.15f;
        const float UnderFaster = 1.35f;
        const float NeutralAt = 7f;
        const float LungsLiftBelow = 2.1f;
        const float SteepestLean = 75f;

        /// <summary>
        /// The speed he is trying to reach: along the water at the surface; where he looks, once he is under, or looks steeply
        /// down as he swims forward.
        /// </summary>
        public static Vector3 Pull(in SwimStroke stroke)
        {
            Vector3 pull = stroke.Way * (SurfaceSpeed(stroke) * Maths.Lerp(1f, Footing.SlowsTo, stroke.Upright));
            bool under = Wading.HeadIsUnder(stroke.Depth);
            bool asks = stroke.Way.LengthSquared() > 0.01f;
            bool forward = asks && Vector3.Dot(stroke.Way, stroke.Facing) > 0.3f;
            bool looksUnder = forward && stroke.LookUp < -LooksDownPast;
            bool below = under || stroke.Dive || looksUnder;
            if (!below)
            {
                return pull;
            }

            float speed = stroke.Fast ? UnderSpeed * UnderFaster : UnderSpeed;
            if (forward && (under || looksUnder))
            {
                float level = MathF.Sqrt(MathF.Max(0f, 1f - stroke.LookUp * stroke.LookUp));
                Vector3 whereHeLooks = stroke.Way * level + Vector3.UnitY * (stroke.LookUp * stroke.Way.Length());
                pull = whereHeLooks * speed;
            }

            if (stroke.Dive)
            {
                pull.Y = -speed;
            }
            else if (stroke.Rise)
            {
                pull.Y = speed;
            }

            return pull;
        }

        /// <summary>
        /// How fast he swims at the surface. Against a current nobody keeps to an easy stroke: he swims as much harder as the water runs
        /// against him, up to all he has, so a stream does not hold him where he is.
        /// </summary>
        public static float SurfaceSpeed(in SwimStroke stroke)
        {
            if (stroke.Fast)
            {
                return HardSpeed;
            }

            float asks = stroke.Way.Length();
            if (asks < 0.1f)
            {
                return EasySpeed;
            }

            float runsAgainstHim = -Vector3.Dot(stroke.Current, stroke.Way) / asks;
            float harder = MathF.Max(0f, runsAgainstHim);
            return MathF.Min(HardSpeed, EasySpeed + harder);
        }

        /// <summary>One step of time: from the speed he has to the speed he has after it.</summary>
        public static SwimStep Step(Vector3 velocity, in SwimStroke stroke, float dt)
        {
            Vector3 pull = Pull(stroke);
            Vector3 againstWater = velocity - stroke.Current;
            var along = new Vector3(againstWater.X, 0f, againstWater.Z);
            var pullAlong = new Vector3(pull.X, 0f, pull.Z);
            Vector3 strokeLessDrag = pullAlong * pullAlong.Length() - along * along.Length();
            Vector3 easing = pullAlong - along;
            along += strokeLessDrag * (Drag * dt) + easing * MathF.Min(1f, 0.9f * dt);

            float up = againstWater.Y;
            up -= up * MathF.Abs(up) * PlungeDrag * dt;
            up = Rising(up, pull.Y, along.Length(), stroke, dt);

            Vector3 overGround = stroke.Current + along + Vector3.UnitY * up;
            return new SwimStep(overGround, up, along.Length());
        }

        /// <summary>His speed once the world has had its say: the bed stops him sinking, and what he swims against takes his speed along it.</summary>
        public static Vector3 AfterMove(Vector3 velocity, Vector3 moved, bool onTheBed, bool againstSomething)
        {
            if (onTheBed && velocity.Y < 0f)
            {
                velocity.Y = 0f;
            }

            if (againstSomething)
            {
                velocity = new Vector3(moved.X, velocity.Y, moved.Z);
            }

            return velocity;
        }

        /// <summary>How his body should lie under water: degrees below the level (positive) or above it.
        /// Level at the surface and when he hangs still.</summary>
        public static float Lean(float depth, Vector3 velocity, float up, float along)
        {
            if (!Wading.HeadIsUnder(depth))
            {
                return 0f;
            }

            if (velocity.Length() <= 0.35f)
            {
                return 0f;
            }

            float degrees = -MathF.Atan2(up, MathF.Max(0.15f, along)) * (180f / MathF.PI);
            return Maths.Clamp(degrees, -SteepestLean, SteepestLean);
        }

        static float Rising(float up, float pullUp, float along, in SwimStroke stroke, float dt)
        {
            // A leap or a wave has him in the air.
            if (stroke.Depth <= 0f)
            {
                return up - stroke.Gravity * dt;
            }

            bool below = Wading.HeadIsUnder(stroke.Depth) || stroke.Dive;
            bool steers = stroke.Dive || MathF.Abs(pullUp) > 0.05f;
            if (below && steers)
            {
                return Maths.Towards(up, pullUp, 2.6f * dt);
            }

            // The lift of his lungs, less the deeper he is.
            if (stroke.Depth > LungsLiftBelow)
            {
                float lift = Maths.Lerp(0.8f, -0.15f, stroke.Depth / (NeutralAt * 1.5f));
                return Maths.Towards(up, lift, 1.6f * dt);
            }

            // At the surface: upright when still or where he could nearly stand, stretched out when moving;
            // held there by hands and feet, with the slow bob of a body afloat.
            float moving = Maths.InverseLerp(0.15f, 0.6f, along) * (1f - stroke.Upright);
            float rides = Maths.Lerp(FloatUpright, FloatFlat, moving);
            float held = Maths.Clamp((stroke.Depth - rides) * 11f - up * 5.2f, -6f, 6f);
            return up + held * dt;
        }
    }
}
