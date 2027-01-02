using System;

namespace OpenWorld.Rules.OnFoot
{
    /// <summary>The steps he takes: how far he has walked, and when a foot comes down and how heavily.</summary>
    public sealed class Footfalls
    {
        const float WalkingStride = 0.72f;
        const float RunningStride = 1.15f;
        const float Stands = 0.0005f;

        float _since;

        /// <summary>Metres walked since he was last put somewhere.</summary>
        public float Distance { get; private set; }

        /// <summary>He is put somewhere else.</summary>
        public void Restart() => Distance = 0f;

        /// <summary>Both feet came down at once: he landed.</summary>
        public void Landed() => _since = 0f;

        /// <summary>
        /// He has moved so many metres over the ground. Returns the weight of the foot that comes down now, 0 to 1, and 0 when none does.
        /// <paramref name="steps"/>: he walks or runs, and does not roll, slide or stagger.
        /// </summary>
        public float Move(float metres, bool grounded, bool steps, bool running)
        {
            if (metres <= Stands)
            {
                _since = Math.Max(_since, WalkingStride * 0.5f); // the first step after standing comes quickly
                return 0f;
            }

            if (!grounded)
            {
                return 0f;
            }

            Distance += metres;
            _since += metres;
            if (!steps || _since < (running ? RunningStride : WalkingStride))
            {
                return 0f;
            }

            _since = 0f;
            return running ? 0.8f : 0.45f;
        }

        /// <summary>The same along a wall, at a run.</summary>
        public float MoveAlongAWall(float metres)
        {
            _since += metres;
            if (_since <= RunningStride)
            {
                return 0f;
            }

            _since = 0f;
            return 0.7f;
        }
    }
}
