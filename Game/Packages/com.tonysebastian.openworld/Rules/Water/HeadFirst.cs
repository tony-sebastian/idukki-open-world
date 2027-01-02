using System;

namespace OpenWorld.Rules.Water
{
    /// <summary>
    /// A dive: near the water, standing or running, he jumps and goes in head first with his arms before him, as far out as it takes to
    /// come to where it is deep. His body follows his flight: leaning forward as he leaves the bank, level at the top, head down as he drops.
    /// Where it is nowhere deep enough, a jump stays a jump and he goes in feet first.
    /// </summary>
    public sealed class HeadFirst
    {
        /// <summary>The name of the movement (his clip): the leap, arms forward.</summary>
        public const string Movement = "Dive";

        /// <summary>Slower than this over the ground, in metres a second, he does not dive.</summary>
        public const float RunsAbove = 2.5f;

        /// <summary>Shallower than this, in metres, nobody goes in head first.</summary>
        public const float DeepEnough = 1.4f;

        /// <summary>He throws himself up at this, in metres a second.</summary>
        public const float LeapUp = 3.1f;

        /// <summary>The first place that is wet is no further before him than this, in metres (the owner: "1 meter from the water or 1.5").</summary>
        public const float FromTheEdge = 2.05f;

        /// <summary>The water before him is asked at so many places, so far apart, how deep it is.</summary>
        public const int Places = 12;

        public const float Apart = 0.5f;

        const float SlowestLeap = 4f;
        const float FarthestLeap = 8f;
        const float NotBefore = 1.5f; // his own length lies between his feet on the bank and his hands
        const float InsideIt = 0.3f;
        const float Wet = 0.1f;
        const float StandsInIt = 0.6f;

        /// <summary>
        /// He takes off for a dive: he jumps, or presses the key for diving, with the water close before him; not already deep in it, and with nothing in
        /// his way: a wall or a railing is climbed, not dived at. Gives how fast he throws himself forward to come down where it is deep; none if he
        /// does not dive.
        /// </summary>
        /// <param name="depths">How deep the water is before him, every <see cref="Apart"/> metres.</param>
        /// <param name="drop">How far below his feet it lies.</param>
        public static float? Leap(bool asks, bool wayIsFree, float depthHere, ReadOnlySpan<float> depths, float drop)
        {
            if (!asks || !wayIsFree || depthHere >= StandsInIt)
            {
                return null;
            }

            bool close = depthHere > Wet;
            for (int i = 0; i < depths.Length; i++)
            {
                float off = (i + 1) * Apart;
                close |= off <= FromTheEdge && depths[i] > Wet;
                if (close && off >= NotBefore && depths[i] >= DeepEnough)
                {
                    float flies = (LeapUp + MathF.Sqrt(LeapUp * LeapUp + 2f * Falls * MathF.Max(0f, drop))) / Falls;
                    float speed = (off + InsideIt) / flies;
                    return speed <= FarthestLeap ? MathF.Max(SlowestLeap, speed) : (float?)null;
                }
            }

            return null;
        }

        /// <summary>How fast his body can turn to follow his flight, in degrees a second.</summary>
        public const float TurnsPerSecond = 260f;

        /// <summary>The steepest he goes in: degrees from standing upright (90 is level, 180 would be straight down).</summary>
        public const float Steepest = 165f;

        /// <summary>
        /// How the leap movement itself shows him, in degrees from upright: stretched out level, arms before him. The game turns
        /// him only by the difference, or he would be turned twice.
        /// </summary>
        public const float MovementLies = 90f;

        /// <summary>How fast the turn he went in with dies away under the water, in degrees a second.</summary>
        public const float SettlesPerSecond = 120f;

        const float Falls = 9.81f;
        const float SlowestAlong = 0.5f;
        const float Level = 90f;

        float _pitch;
        float _carried;

        /// <summary>How far his body is turned forward in all, in degrees from upright: how the leap shows him and what is added to it.</summary>
        public float Pitch => _pitch;

        /// <summary>True from the moment a jump has become a dive until he is in the water or on the ground.</summary>
        public bool Diving { get; private set; }

        /// <summary>
        /// One step of time. <paramref name="airborne"/> is true while he jumps or falls; <paramref name="along"/> and
        /// <paramref name="up"/> are his speed over the ground and upward; <paramref name="depthAhead"/> is the depth of the water
        /// he is over or about to be over, 0 where there is none; <paramref name="turned"/> is how far he is already turned by
        /// something else (a flip); <paramref name="shown"/> is how much of the leap movement he is showing at this moment, 0 to
        /// 1, as it comes in over the run. Gives how far to turn his body forward, in degrees, on top of his movement: while he
        /// dives, his whole turn less how the leap already shows him, as far as it is shown (turned for a pose he has not reached,
        /// he would be thrown onto his back for a moment); <paramref name="turned"/> at any other time.
        /// </summary>
        public float Step(float dt, bool airborne, float along, float up, float depthAhead, float turned, float shown)
        {
            if (!airborne)
            {
                Diving = false;
                _pitch = 0f;
                return turned;
            }

            bool flipping = turned != 0f;
            if (!Diving)
            {
                Diving = !flipping && along >= RunsAbove && depthAhead >= DeepEnough;
            }

            if (!Diving)
            {
                return turned;
            }

            float climb = MathF.Atan2(up, MathF.Max(SlowestAlong, along)) * (180f / MathF.PI);
            float wanted = Maths.Clamp(Level - climb, 0f, Steepest);
            _pitch = Maths.Towards(_pitch, wanted, TurnsPerSecond * dt);
            return _pitch - MovementLies * Maths.Clamp(shown, 0f, 1f);
        }

        /// <summary>
        /// How far his body is turned: out of the water as his flight has it (<paramref name="flight"/>, what <see cref="Step"/>
        /// gave this frame); in it as he swims (<paramref name="swimPitch"/>), with what was left of his flight's turn as he
        /// went in dying away, so that a dive carries on under the water and does not snap level at the splash.
        /// </summary>
        public float Turn(float dt, bool swimming, float swimPitch, float flight)
        {
            if (!swimming)
            {
                _carried = flight;
                return flight;
            }

            _carried = Maths.Towards(_carried, 0f, SettlesPerSecond * dt);
            return swimPitch + _carried;
        }

        /// <summary>The movement to make: the dive while he dives, <paramref name="otherwise"/> at any other time.</summary>
        public string Now(string otherwise)
        {
            return Diving ? Movement : otherwise;
        }
    }
}
