using System;

namespace OpenWorld.Rules.Body
{
    /// <summary>What the way he faces depends on in this step. Directions are degrees round, seen from above.</summary>
    public struct FacingSight
    {
        /// <summary>The way the player looks.</summary>
        public float View;

        /// <summary>The way he goes, and whether he goes at all.</summary>
        public float Going;
        public bool Goes;

        /// <summary>He was set down here, or has just got out: he faces as the player looks, at once.</summary>
        public bool SetDown;

        /// <summary>He pushes at something, straight ahead.</summary>
        public bool Pushes;

        /// <summary>He strikes at what he looks at.</summary>
        public bool Strikes;

        /// <summary>He is seen from outside.</summary>
        public bool SeenFromOutside;
    }

    /// <summary>
    /// The way his body faces. A person turns to walk where he is going and does not slide sideways facing the camera. Standing, he stays
    /// as he stands while the view goes all the way round him, so that his face can be seen; through his own eyes the body comes along.
    /// </summary>
    public sealed class Facing
    {
        const float ComesAlongFrom = 75f;
        const float ComesAlongTo = 6f;

        float _turning;
        bool _comesAlong;

        /// <summary>The way he faces now, in degrees.</summary>
        public float Heading { get; private set; }

        public float Step(FacingSight sight, float seconds)
        {
            if (sight.SetDown || sight.Pushes)
            {
                if (sight.SetDown)
                {
                    _turning = 0f;
                }

                Heading = sight.View;
                return Heading;
            }

            if (sight.Strikes)
            {
                return Turn(sight.View, 0.07f, 1400f, seconds);
            }

            if (sight.Goes)
            {
                return Turn(sight.Going, 0.13f, 720f, seconds);
            }

            if (sight.SeenFromOutside)
            {
                _comesAlong = false;
                _turning = 0f;
                return Heading;
            }

            if (Math.Abs(Maths.DeltaAngle(Heading, sight.View)) > ComesAlongFrom)
            {
                _comesAlong = true;
            }

            if (!_comesAlong)
            {
                return Heading;
            }

            Turn(sight.View, 0.22f, 260f, seconds);
            _comesAlong = Math.Abs(Maths.DeltaAngle(Heading, sight.View)) >= ComesAlongTo;
            return Heading;
        }

        float Turn(float to, float takes, float atMost, float seconds)
        {
            Heading = Maths.SmoothDampAngle(Heading, to, ref _turning, takes, atMost, seconds);
            return Heading;
        }
    }
}
