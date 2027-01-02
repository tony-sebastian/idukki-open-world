using OpenWorld.Core;
using OpenWorld.Rules.OnFoot;
using OpenWorld.Rules.Water;
using UnityEngine;

namespace OpenWorld.Player
{
    /// <summary>
    /// The man on his feet: walks, runs, jumps, falls and lands, and what is a little beyond a person: a roll, a slide, a flip, steps along a wall. How fast,
    /// how high and what comes of it are rules (Rules/OnFoot); here he is moved, and what the world did to the move is handed back.
    /// </summary>
    sealed class OnDryLand
    {
        readonly ManAfoot _he;
        readonly Gait _gait;
        readonly InTheWater _water;
        readonly UpOnSomething _climb;
        readonly AlongAWall _wall;
        readonly Stature _stature;
        readonly Footfalls _feet;
        readonly float[] _before = new float[HeadFirst.Places];
        Vector3 _own;

        public OnDryLand(ManAfoot he, Gait gait, InTheWater water, UpOnSomething climb, Stature stature, Footfalls feet)
        {
            _he = he;
            _gait = gait;
            _water = water;
            _climb = climb;
            _wall = new AlongAWall(he, gait.Gravity);
            _stature = stature;
            _feet = feet;
        }

        /// <summary>The weight of his foot coming down in this step, 0 for none.</summary>
        public float Footfall { get; private set; }

        /// <summary>What a landing in this step did to him, in points.</summary>
        public float Hurt { get; private set; }

        /// <param name="freely">Of his pace, 0 to 1: his hands may have something to do first.</param>
        public void Step(Vector3 way, bool runs, bool jump, bool dive, float freely, float dt)
        {
            Footfall = 0f;
            Hurt = 0f;
            _he.Course.Pass(dt);
            if (_he.Course.WouldGetUp(_he.Body.isGrounded))
            {
                _he.Course.GetsUp(_stature.HasRoom());
            }

            float? leap = IntoWater(way, jump || dive);
            Try(way, jump, dive && leap == null);
            if (_he.Course.Now == Doing.WallRunning)
            {
                Footfall = _wall.Step(jump, _feet, dt);
                return;
            }

            if (leap != null && !_he.Course.Busy)
            {
                Dive(_he.Ahead(way), leap.Value, dt);
                return;
            }

            bool free = jump && !_he.Course.Busy;
            if (free && _climb.Begin(_he.Ahead(way)))
            {
                return;
            }

            Go(Wanted(way * freely, runs), free, dt);
            Vector3 moved = _he.Body.velocity;
            float weight = _feet.Move(
                new Vector2(moved.x, moved.z).magnitude * dt,
                _he.Course.Stood,
                _he.Course.Now == Doing.Walking,
                runs
            );
            Footfall = Mathf.Max(Footfall, weight);
        }

        // How fast he leaps for a dive, if this is one.
        float? IntoWater(Vector3 way, bool asks)
        {
            if (!_he.Body.isGrounded || !asks)
            {
                return null;
            }

            Vector3 feet = _he.It.position;
            Vector3 ahead = _he.Ahead(way);
            float drop = 0f;
            for (int i = 0; i < _before.Length; i++)
            {
                Vector3 at = feet + ahead * ((i + 1) * HeadFirst.Apart);
                _before[i] = WaterAround.Depth(at);
                drop = _before[i] > 0f ? -WaterAround.Under(at) : drop;
            }

            bool free = !_climb.Find(ahead, out _, out _, out _);
            return HeadFirst.Leap(true, free, _water.Depth, _before, drop);
        }

        // Off the bank, a rock or a bridge, head first (Rules/Water/HeadFirst turns him in the air).
        void Dive(Vector3 ahead, float leap, float dt)
        {
            Vector3 along = ahead * Mathf.Max(leap, _he.Flat.magnitude);
            _he.Velocity = new Vector3(along.x, HeadFirst.LeapUp, along.z);
            _he.Course.Jumps();
            _he.Body.Move(_he.Velocity * dt);
            _he.Course.InTheAir(_he.Velocity.y, dt);
        }

        void Go(Vector3 wanted, bool jump, float dt)
        {
            bool grounded = _he.Body.isGrounded;
            Vector3 flat = Vector3.MoveTowards(
                _he.Flat,
                wanted,
                _he.Course.Quickens(grounded, _gait.Quickens, _gait.QuickensInTheAir) * dt
            );
            float up = Stride.Falls(grounded, _he.Velocity.y, _gait.Gravity, dt);
            if (jump && grounded)
            {
                // at a run the last step throws him forward
                TakeOff off = Stride.TakeOff(flat.ToRule(), _water.Depth, _gait.Gravity, _gait.Jump, _gait.RunningJump);
                up = off.Up;
                flat = off.Along.ToEngine();
                _he.Course.Jumps();
            }

            float fell = -_he.Velocity.y;
            _he.Velocity = new Vector3(flat.x, up, flat.z);
            _he.Body.Move(_he.Velocity * dt);
            Against(flat);
            if (_he.Body.isGrounded)
            {
                Land(_he.Course.OnTheGround(fell, flat.magnitude), flat);
            }
            else
            {
                _he.Course.InTheAir(_he.Velocity.y, dt);
            }
        }

        // Thrown against a wall, a tree or a rock he loses his speed there, and it hurts (Landing.HurtByStopping); at the speed of his legs it does not.
        void Against(Vector3 flat)
        {
            Vector3 kept = _he.Body.velocity;
            float hurt = Landing.HurtByStopping(flat.magnitude - new Vector2(kept.x, kept.z).magnitude);
            if (hurt > 0f && (_he.Body.collisionFlags & CollisionFlags.Sides) != 0)
            {
                Hurt = hurt;
                _he.Velocity = new Vector3(kept.x, _he.Velocity.y, kept.z);
            }
        }

        // What a landing comes to is a rule (Landing.After).
        void Land(Landed? landed, Vector3 flat)
        {
            if (landed == null)
            {
                return;
            }

            _feet.Landed();
            Footfall = landed.Value.Weight;
            Hurt += landed.Value.Hurt;
            if (_he.Course.Now == Doing.Rolling)
            {
                _own = flat.normalized;
            }
        }

        Vector3 Wanted(Vector3 way, bool runs)
        {
            float? own = _he.Course.OwnSpeed(); // in a roll or a slide he is carried on, and does not choose
            if (own != null)
            {
                return _own * own.Value;
            }

            bool lands = _he.Course.Now == Doing.Landing;
            return way * Stride.Pace(runs ? _gait.Run : _gait.Walk, _water.Depth, lands, _water.Scrambles);
        }

        void Try(Vector3 way, bool jump, bool dive)
        {
            var sight = new TrickSight
            {
                Grounded = _he.Body.isGrounded,
                DiveAsked = dive,
                JumpAsked = jump,
                Steered = way.sqrMagnitude > 0.01f,
                AlongSpeed = _he.Flat.magnitude,
                Rising = _he.Velocity.y,
                WaterDepth = _water.Depth,
            };
            switch (_he.Course.Which(sight))
            {
                case Trick.Roll:
                    _own = _he.Ahead(way);
                    _he.Course.Rolls();
                    break;
                case Trick.Slide:
                    _own = _he.Ahead(way);
                    _he.Course.Slides();
                    _stature.Is(true);
                    break;
                case Trick.Flip:
                    _he.Course.Flips(Vector3.Dot(way, _he.It.forward));
                    _he.Rises(Acrobatics.FlipRise(_he.Velocity.y));
                    break;
                case Trick.WallRun:
                    _wall.Find();
                    break;
            }
        }
    }
}
