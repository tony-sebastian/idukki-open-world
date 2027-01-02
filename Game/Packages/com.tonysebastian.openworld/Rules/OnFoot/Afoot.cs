using System;

namespace OpenWorld.Rules.OnFoot
{
    /// <summary>
    /// The course of things on foot: what he is doing, how one thing follows from another, and what he may do next. It is told what the player asks
    /// for and what the ground, a wall and the water did to him; where he is and what stands about him it does not know.
    /// </summary>
    public sealed class Afoot
    {
        /// <summary>Under something low he goes on sliding for so long before it is looked at again.</summary>
        const float StillUnderIt = 0.12f;
        const float SlidOffAnEdge = 0.15f;
        const float LeftTheGround = 0.1f;
        const float SlidingQuickens = 30f;
        const float Backwards = -0.3f;

        float _busy;
        float _spinWay = 1f;
        float _wallLeft;
        bool _flipped;
        bool _hadHisWall;

        public Doing Now { get; private set; } = Doing.Walking;

        /// <summary>He stood on the ground when it was last looked at.</summary>
        public bool Stood { get; private set; } = true;

        /// <summary>How long he has been off the ground, in seconds.</summary>
        public float InTheAirFor { get; private set; }

        /// <summary>How far round he is in a flip, in degrees: forwards positive, 0 when upright.</summary>
        public float Spin { get; private set; }

        /// <summary>The side the wall he runs along is on: 1 right, -1 left, 0 none.</summary>
        public float WallSide { get; private set; }

        /// <summary>He makes himself low.</summary>
        public bool Low => Now == Doing.Sliding;

        /// <summary>Taken up with a landing, a roll or a slide.</summary>
        public bool Busy => _busy > 0f;

        /// <summary>Whether his hands are free while he does this: for a weapon, for his clothes.</summary>
        public static bool HandsAreFree(Doing now) => now != Doing.Swimming && now != Doing.Climbing && now != Doing.Pushing;

        /// <summary>Set down somewhere, standing still.</summary>
        public void SetDown()
        {
            Now = Doing.Walking;
            Stood = true;
            _busy = 0f;
            WallSide = 0f;
            Stands();
        }

        /// <summary>He pushes at something for as long as he is told, and does nothing else.</summary>
        public void Push(bool pushing)
        {
            Now = pushing ? Doing.Pushing : Doing.Walking;
            _busy = 0f;
        }

        /// <summary>Time passes: a landing and a roll come to their end, and a flip comes round.</summary>
        public void Pass(float dt)
        {
            _busy = MathF.Max(0f, _busy - dt);
            if (!Busy && (Now == Doing.Landing || Now == Doing.Rolling))
            {
                Now = Doing.Walking;
            }

            if (Now != Doing.Flipping)
            {
                return;
            }

            Spin = Acrobatics.Spun(Spin, _spinWay, dt);
            if (!Acrobatics.FlipIsDone(Spin))
            {
                return;
            }

            Spin = 0f;
            Now = Doing.Falling;
        }

        /// <summary>The slide is at its end: he gets up, if there is room over him.</summary>
        public bool WouldGetUp(bool grounded)
        {
            return Now == Doing.Sliding && (!Busy || (!grounded && InTheAirFor > SlidOffAnEdge));
        }

        public void GetsUp(bool roomOverHim)
        {
            if (roomOverHim)
            {
                Now = Doing.Walking;
            }
            else
            {
                _busy = StillUnderIt;
            }
        }

        /// <summary>What comes of the keys, as he now stands to it.</summary>
        public Trick Which(TrickSight sight)
        {
            sight.Walking = Now == Doing.Walking;
            sight.Jumping = Now == Doing.Jumping;
            sight.Falling = Now == Doing.Falling;
            sight.Busy = Busy;
            sight.Flipped = _flipped;
            sight.HadHisWall = _hadHisWall;
            sight.InTheAirFor = InTheAirFor;
            return sight.Which();
        }

        public void Rolls()
        {
            Now = Doing.Rolling;
            _busy = Landing.RollFor;
        }

        public void Slides()
        {
            Now = Doing.Sliding;
            _busy = Acrobatics.SlideFor;
        }

        /// <param name="ahead">How much of the way he is pushed is the way he faces: 1 all of it, -1 straight back.</param>
        public void Flips(float ahead)
        {
            _flipped = true;
            _spinWay = ahead < Backwards ? -1f : 1f;
            Spin = 0.01f * _spinWay;
            Now = Doing.Flipping;
        }

        public void RunsAlongAWall(float side)
        {
            _wallLeft = Acrobatics.WallFor;
            _hadHisWall = true;
            WallSide = side;
            Now = Doing.WallRunning;
        }

        /// <summary>He kicks off the wall, and a flip is his again.</summary>
        public void KicksOff()
        {
            _flipped = false;
            InTheAirFor = LeftTheGround;
            WallSide = 0f;
            Now = Doing.Jumping;
        }

        /// <summary>A moment along the wall. False when it is over: no wall any more, too long, or ground under him.</summary>
        public bool GoesOnAlongIt(bool wallThere, bool grounded, float dt)
        {
            _wallLeft -= dt;
            if (!wallThere || _wallLeft <= 0f || grounded)
            {
                Now = Doing.Falling;
                WallSide = 0f;
                return false;
            }

            InTheAirFor += dt;
            Stood = false;
            return true;
        }

        public void Jumps()
        {
            Now = Doing.Jumping;
            InTheAirFor = 0f;
        }

        /// <summary>He has moved with the ground under him.</summary>
        /// <returns>What a landing came to, if this was one.</returns>
        public Landed? OnTheGround(float fallSpeed, float alongSpeed)
        {
            Landed? landed = null;
            if (!Stood)
            {
                landed = Lands(fallSpeed, alongSpeed);
            }
            else if (Now == Doing.Falling || Now == Doing.Flipping || (Now == Doing.Jumping && InTheAirFor > LeftTheGround))
            {
                Now = Doing.Walking;
            }

            Stood = true;
            Stands();
            return landed;
        }

        /// <summary>He has moved with nothing under him. Walking down a step is not a fall.</summary>
        public void InTheAir(float rising, float dt)
        {
            Stood = false;
            InTheAirFor += dt;
            bool tricks = Now == Doing.Rolling || Now == Doing.Flipping || Now == Doing.Sliding;
            if (!tricks && Stride.IsFalling(InTheAirFor, rising))
            {
                Now = Doing.Falling;
            }
        }

        public void Climbs()
        {
            Now = Doing.Climbing;
        }

        public void IsUp()
        {
            Now = Doing.Walking;
            Stood = false;
            InTheAirFor = 0f;
        }

        public void Swims()
        {
            if (Now == Doing.Swimming)
            {
                return;
            }

            Now = Doing.Swimming;
            Spin = 0f;
            WallSide = 0f;
        }

        public void LeavesTheWater(bool stands)
        {
            Now = Doing.Walking;
            if (stands)
            {
                Stood = true;
            }
        }

        /// <summary>The speed of a roll or a slide, which goes its own way; none when his feet do as he likes.</summary>
        public float? OwnSpeed()
        {
            if (Now == Doing.Rolling)
            {
                return Acrobatics.RollSpeed;
            }

            if (Now == Doing.Sliding)
            {
                return Acrobatics.SlideSpeedWith(_busy);
            }

            return null;
        }

        /// <summary>How quickly his speed can change, in metres a second squared.</summary>
        public float Quickens(bool grounded, float onTheGround, float inTheAir)
        {
            if (Now == Doing.Sliding)
            {
                return SlidingQuickens;
            }

            if (Now == Doing.Rolling && grounded)
            {
                return Landing.TumbleSlows;
            }

            return grounded ? onTheGround : inTheAir;
        }

        Landed Lands(float fallSpeed, float alongSpeed)
        {
            Landed landed = Landing.After(fallSpeed, alongSpeed);
            Now = Doing.Walking;
            if (landed.How == HowHeLands.Lightly)
            {
                return landed;
            }

            Now = landed.How == HowHeLands.Rolling ? Doing.Rolling : Doing.Landing;
            _busy = landed.BusyFor;
            return landed;
        }

        void Stands()
        {
            InTheAirFor = 0f;
            _flipped = false;
            _hadHisWall = false;
            Spin = 0f;
        }
    }
}
