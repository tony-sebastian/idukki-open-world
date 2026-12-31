using System;
using Idukki.Controls;
using Idukki.Core;
using Idukki.Rules.OnFoot;
using Idukki.Rules.Water;
using Idukki.World;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>What a person on foot is doing. The body picks its movement from this; the numbers behind it are all here.</summary>
    public enum Doing
    {
        Walking,
        Jumping,
        Falling,
        Landing,
        Rolling,
        Climbing,
        Swimming,
        Pushing,
        Flipping,
        Sliding,
        WallRunning,
    }

    /// <summary>
    /// The player on foot: walks, runs, jumps, climbs over what a person could, falls, lands, rolls out of a hard landing at a run, wades and swims. Turning is
    /// done by whoever owns the view (OnFootCamera sets the heading). How fast, how high, how far and what comes of it are rules (Rules/OnFoot, Rules/Water);
    /// here the keys and the world are read, he is moved, and what the world did to the move is handed back.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerWalker : MonoBehaviour
    {
        public const float EyeHeight = 1.62f;

        /// <summary>What a person gets up on or over without a run-up: from a step too high to walk up, to a wall they can just reach the top of.</summary>
        public const float LowestClimb = ClimbOver.Lowest, HighestClimb = ClimbOver.Highest;

        /// <summary>Deeper than this he floats and swims.</summary>
        public const float SwimDepth = Wading.SwimDepth;

        const float ScrambleLimit = 66f;          // the steepest wet bank he can get up, on hands and feet, in degrees
        const float WallReach = 0.62f;
        const float CrouchHeight = 0.92f;
        const float ByHimself = 0.75f;

        static readonly float[] Sides = { 1f, -1f };

        [SerializeField] float _walkSpeed = 1.45f, _runSpeed = 4.0f, _acceleration = 7f, _airControl = 2f;
        [SerializeField] float _jumpHeight = 0.42f, _runningJumpHeight = 0.62f, _gravity = 9.81f;

        readonly Lungs _lungs = new Lungs();
        readonly Footfalls _feet = new Footfalls();
        CharacterController _body;
        GameControls _controls;
        PlayerHealth _health;
        Vector3 _velocity, _current, _rollWay, _wallNormal, _fullCentre;
        Vector3 _climbFrom, _climbTop, _climbTo;
        Vector3? _goal;
        float _goalFor, _busy, _inAir, _wallLeft, _climbTime, _fullHeight, _dryLimit;
        float _spinWay = 1f;
        bool _wasGrounded = true, _flipped, _wallDone, _scrambling;

        /// <summary>Raised at each footfall with its weight, 0 to 1 (a run or a landing is heavier).</summary>
        public event Action<float> Footstep;

        /// <summary>Raised on entering deep water, with the downward speed.</summary>
        public event Action<float> Splash;

        public Doing Now { get; private set; } = Doing.Walking;

        public Vector3 Velocity => _velocity;

        public bool Grounded => _body && _body.isGrounded;

        public bool Running { get; private set; }

        /// <summary>The player tells him to go somewhere.</summary>
        public bool Steered { get; private set; }

        /// <summary>How freely his feet go: 0 while his hands have something to do first, and he stands.</summary>
        public float Freely { get; set; } = 1f;

        /// <summary>Metres walked since standing still; the camera's sway follows it.</summary>
        public float Distance => _feet.Distance;

        /// <summary>How often he has been set down somewhere: his body then faces that way at once.</summary>
        public int Placed { get; private set; }

        public bool WalkingByHimself => _goal.HasValue;

        /// <summary>How far round he is in a flip, in degrees: forwards positive, 0 when upright.</summary>
        public float Spin { get; private set; }

        /// <summary>Leaning away from the wall he runs along: -1 to 1, positive when the wall is on his right.</summary>
        public float WallSide { get; private set; }

        /// <summary>How high the thing being climbed is, in metres; the way he faces while climbing; and how long it takes.</summary>
        public float ClimbHeight { get; private set; }

        public Vector3 Climbing { get; private set; }

        public float ClimbSeconds { get; private set; }

        /// <summary>How deep he is in water, in metres from the soles; 0 on dry land.</summary>
        public float WaterDepth { get; private set; }

        /// <summary>His head is under water.</summary>
        public bool Under => Wading.HeadIsUnder(WaterDepth);

        /// <summary>The air he has left, 1 to 0. At 0 he begins to drown.</summary>
        public float Breath => _lungs.Air;

        /// <summary>How his body lies while he swims under water: degrees below (positive) or above the level.</summary>
        public float SwimPitch { get; private set; }

        Vector3 Flat => new Vector3(_velocity.x, 0f, _velocity.z);

        /// <summary>Puts the player somewhere, standing still.</summary>
        public void Teleport(Vector3 position, float heading)
        {
            Placed++;
            Place(position);
            transform.rotation = Quaternion.Euler(0f, heading, 0f);
            _velocity = Vector3.zero;
            _feet.Restart();
            _goal = null;
            _busy = 0f;
            _wasGrounded = true;
            _scrambling = false;
            WaterDepth = 0f;
            Now = Doing.Walking;
            StandsAgain();
            WallSide = 0f;
            Crouch(false);
        }

        /// <summary>Has him walk to a place by himself. Any movement key gives him back to the player.</summary>
        public void WalkTo(Vector3 place)
        {
            _goal = place;
            _goalFor = 8f;
        }

        /// <summary>Has him push at something for as long as the caller says; he does nothing else meanwhile.</summary>
        public void Push(bool pushing)
        {
            Now = pushing ? Doing.Pushing : Doing.Walking;
            _velocity = Vector3.zero;
            _busy = 0f;
        }

        /// <summary>Finds something to climb in a direction: where the top is and where he ends up. False if there is nothing, or no room.</summary>
        public bool FindClimb(Vector3 way, out Vector3 top, out Vector3 to, out float height)
        {
            top = to = default;
            height = 0f;
            bool may = _body.isGrounded || Now == Doing.Swimming;
            return may && ClimbSearch.Find(_body, way, out top, out to, out height);
        }

        void Awake()
        {
            _body = GetComponent<CharacterController>();
            _controls = GameControls.Instance;
            _health = GetComponent<PlayerHealth>();
            _dryLimit = _body.slopeLimit;
            _fullHeight = _body.height;
            _fullCentre = _body.center;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || !_body.enabled || Now == Doing.Pushing) return;
            if (Now == Doing.Climbing)
            {
                Climb(dt);
                return;
            }

            bool jump = _controls.Jump.WasPressedThisFrame();
            Vector3 way = Way(jump, dt);
            Wade();
            Scramble();
            Breathe(dt);
            if (Now == Doing.Swimming || Wading.Floats(WaterDepth)) Swim(way, jump, dt);
            else OnLand(way, jump, dt);
        }

        // Where he is to go: as the player pushes him, or by himself to a place.
        Vector3 Way(bool jump, float dt)
        {
            Vector2 stick = Vector2.ClampMagnitude(_controls.Walk.ReadValue<Vector2>(), 1f);
            bool steered = stick.sqrMagnitude > 0.01f;
            Steered = steered;
            Running = _controls.Run.IsPressed() && steered;
            Vector3 way = transform.forward * stick.y + transform.right * stick.x;
            if (_goal == null) return way;
            Vector3 to = _goal.Value - transform.position;
            to.y = 0f;
            _goalFor -= dt;
            if (!steered && !jump && to.magnitude >= 0.2f && _goalFor > 0f) return to.normalized * ByHimself;
            _goal = null;
            return way;
        }

        void OnLand(Vector3 way, bool jump, float dt)
        {
            _busy = Mathf.Max(0f, _busy - dt);
            if (_busy <= 0f && Now is Doing.Landing or Doing.Rolling) Now = Doing.Walking;
            GetUpFromASlide();
            ComeRound(dt);
            Try(way, jump);
            if (Now == Doing.WallRunning)
            {
                AlongWall(jump, dt);
                return;
            }

            bool free = jump && _busy <= 0f;
            if (free && StartClimb(way.sqrMagnitude > 0.01f ? way.normalized : transform.forward)) return;
            bool grounded = _body.isGrounded;
            Vector3 flat = Vector3.MoveTowards(Flat, Wanted(way), Quickens(grounded) * dt);
            float vertical = grounded ? -2f : _velocity.y - _gravity * dt;          // a little push keeps the feet on slopes and steps
            if (free && grounded)
            {
                TakeOff off = Stride.TakeOff(flat.ToRule(), WaterDepth, _gravity, _jumpHeight, _runningJumpHeight);          // at a run the last step throws him forward
                vertical = off.Up;
                flat = off.Along.ToEngine();
                Now = Doing.Jumping;
                _inAir = 0f;
            }

            float fallSpeed = -_velocity.y;
            _velocity = new Vector3(flat.x, vertical, flat.z);
            _body.Move(_velocity * dt);
            ComeDown(fallSpeed, flat, dt);
            float moved = new Vector3(_body.velocity.x, 0f, _body.velocity.z).magnitude * dt;
            Step(_feet.Move(moved, _wasGrounded, Now == Doing.Walking, Running));
        }

        Vector3 Wanted(Vector3 way)
        {
            if (Now == Doing.Rolling) return _rollWay * Acrobatics.RollSpeed;
            if (Now == Doing.Sliding) return _rollWay * Acrobatics.SlideSpeedWith(_busy);
            return way * (Freely * Stride.Pace(Running ? _runSpeed : _walkSpeed, WaterDepth, Now == Doing.Landing, _scrambling));
        }

        float Quickens(bool grounded)
        {
            if (Now == Doing.Sliding) return 30f;
            return grounded ? _acceleration : _airControl;
        }

        // What the move came to: he stands, he has landed, or he is in the air.
        void ComeDown(float fallSpeed, Vector3 flat, float dt)
        {
            bool before = _wasGrounded;
            _wasGrounded = _body.isGrounded;
            if (_wasGrounded)
            {
                if (!before) Land(fallSpeed, flat);
                else if (Now is Doing.Falling or Doing.Flipping || (Now == Doing.Jumping && _inAir > 0.1f)) Now = Doing.Walking;
                StandsAgain();
                return;
            }

            _inAir += dt;
            bool tricks = Now is Doing.Rolling or Doing.Flipping or Doing.Sliding;
            if (!tricks && Stride.IsFalling(_inAir, _velocity.y)) Now = Doing.Falling;          // walking down a step is not a fall
        }

        void StandsAgain()
        {
            _inAir = 0f;
            _flipped = false;
            _wallDone = false;
            Spin = 0f;
        }

        // What a landing comes to is a rule (Landing.After): here it is sounded, shown and felt.
        void Land(float fallSpeed, Vector3 flat)
        {
            Landed landed = Landing.After(fallSpeed, flat.magnitude);
            _feet.Landed();
            Step(landed.Weight);
            if (Now == Doing.Sliding) Crouch(false);
            Now = landed.How switch
            {
                HowHeLands.Rolling => Doing.Rolling,
                HowHeLands.Heavily => Doing.Landing,
                _ => Doing.Walking,
            };
            if (landed.How != HowHeLands.Lightly) _busy = landed.BusyFor;
            if (landed.How == HowHeLands.Rolling) _rollWay = flat.normalized;
            Hurt(landed.Hurt);
        }

        void Step(float weight)
        {
            if (weight > 0f) Footstep?.Invoke(weight);
        }

        void Hurt(float points)
        {
            if (points > 0f && _health) _health.Damage(points);
        }

        // A CharacterController that is on puts its owner back where it last was.
        void Place(Vector3 position)
        {
            bool was = _body.enabled;
            _body.enabled = false;
            transform.position = position;
            _body.enabled = was;
        }

        void Crouch(bool low)
        {
            _body.height = low ? CrouchHeight : _fullHeight;
            _body.center = low ? _fullCentre + Vector3.down * ((_fullHeight - CrouchHeight) * 0.5f) : _fullCentre;
        }

        // ---- A little beyond a person.

        // Under something low he goes on until he is through.
        void GetUpFromASlide()
        {
            bool over = _busy <= 0f || (!_body.isGrounded && _inAir > 0.15f);
            if (Now != Doing.Sliding || !over) return;
            if (Physics.CheckSphere(transform.position + Vector3.up * (_fullHeight - 0.3f), 0.2f, ~0, QueryTriggerInteraction.Ignore))
            {
                _busy = 0.12f;
                return;
            }

            Crouch(false);
            Now = Doing.Walking;
        }

        void ComeRound(float dt)
        {
            if (Now != Doing.Flipping) return;
            Spin = Acrobatics.Spun(Spin, _spinWay, dt);
            if (!Acrobatics.FlipIsDone(Spin)) return;
            Spin = 0f;
            Now = Doing.Falling;
        }

        void Try(Vector3 way, bool jump)
        {
            var sight = new TrickSight
            {
                Grounded = _body.isGrounded,
                Walking = Now == Doing.Walking,
                Jumping = Now == Doing.Jumping,
                Falling = Now == Doing.Falling,
                Busy = _busy > 0f,
                DiveAsked = _controls.Dive.WasPressedThisFrame(),
                JumpAsked = jump,
                Steered = way.sqrMagnitude > 0.01f,
                Flipped = _flipped,
                HadHisWall = _wallDone,
                InTheAirFor = _inAir,
                AlongSpeed = Flat.magnitude,
                Rising = _velocity.y,
                WaterDepth = WaterDepth,
            };
            switch (sight.Which())
            {
                case Trick.Roll:
                    Roll(way, Doing.Rolling, Landing.RollFor);
                    break;
                case Trick.Slide:
                    Roll(way, Doing.Sliding, Acrobatics.SlideFor);
                    Crouch(true);
                    break;
                case Trick.Flip:
                    Flip(way);
                    break;
                case Trick.WallRun:
                    FindWall();
                    break;
            }
        }

        void Roll(Vector3 way, Doing what, float seconds)
        {
            _rollWay = way.sqrMagnitude > 0.01f ? way.normalized : transform.forward;
            Now = what;
            _busy = seconds;
        }

        void Flip(Vector3 way)
        {
            _flipped = true;
            _spinWay = Vector3.Dot(way, transform.forward) < -0.3f ? -1f : 1f;
            Spin = 0.01f * _spinWay;
            Now = Doing.Flipping;
            _velocity.y = Acrobatics.FlipRise(_velocity.y);
        }

        void FindWall()
        {
            Vector3 on = Flat.normalized, right = Vector3.Cross(Vector3.up, on);
            foreach (float side in Sides)
            {
                if (!WallBeside(right * side, 0f, out RaycastHit wall)) continue;
                bool runsAlong = Mathf.Abs(wall.normal.y) < 0.2f && !wall.rigidbody && Vector3.Dot(on, wall.normal) > -0.6f;
                if (!runsAlong) continue;
                _wallNormal = wall.normal;
                _wallLeft = Acrobatics.WallFor;
                _wallDone = true;
                WallSide = side;
                Now = Doing.WallRunning;
                _velocity.y = Mathf.Max(_velocity.y, Acrobatics.WallRunLift);
                return;
            }
        }

        bool WallBeside(Vector3 way, float further, out RaycastHit wall)
        {
            return Physics.Raycast(transform.position + Vector3.up * 1.1f, way, out wall, _body.radius + WallReach + further, ~0, QueryTriggerInteraction.Ignore);
        }

        void AlongWall(bool jump, float dt)
        {
            _wallLeft -= dt;
            float pace = Flat.magnitude;
            Vector3 along = Vector3.ProjectOnPlane(Flat, _wallNormal).normalized;
            if (jump)          // kicked off, and a flip is his again
            {
                _velocity = Acrobatics.KickOff(along.ToRule(), _wallNormal.ToRule()).ToEngine();
                _flipped = false;
                _inAir = 0.1f;
                LeaveWall(Doing.Jumping);
                Step(1f);
                return;
            }

            if (!WallBeside(-_wallNormal, 0.15f, out RaycastHit wall) || _wallLeft <= 0f || _body.isGrounded)
            {
                LeaveWall(Doing.Falling);
                return;
            }

            _wallNormal = wall.normal;
            _velocity = Acrobatics.AlongWall(along.ToRule(), _wallNormal.ToRule(), pace, _velocity.y, _gravity, dt).ToEngine();
            _body.Move(_velocity * dt);
            _inAir += dt;
            _wasGrounded = false;
            Step(_feet.MoveAlongAWall(pace * dt));
        }

        void LeaveWall(Doing next)
        {
            Now = next;
            WallSide = 0f;
        }

        // ---- Climbing: up onto something, or over it if it is thin.

        bool StartClimb(Vector3 way)
        {
            if (!FindClimb(way, out Vector3 top, out Vector3 to, out float height)) return false;
            _climbFrom = transform.position;
            _climbTop = top;
            _climbTo = to;
            _climbTime = 0f;
            ClimbHeight = height;
            ClimbSeconds = ClimbOver.Seconds(height);
            Climbing = way;
            Now = Doing.Climbing;
            _velocity = Vector3.zero;
            return true;
        }

        void Climb(float dt)
        {
            _climbTime += dt;
            float t = Mathf.Clamp01(_climbTime / ClimbSeconds);
            Place(ClimbOver.Where(_climbFrom.ToRule(), _climbTop.ToRule(), _climbTo.ToRule(), t).ToEngine());
            if (t < 1f) return;
            Now = Doing.Walking;
            _velocity = Climbing * 1.2f;
            _wasGrounded = false;
            _inAir = 0f;
            WaterDepth = 0f;
        }

        // ---- Water.

        void Wade()
        {
            bool floated = Wading.Floats(WaterDepth);
            bool wet = WaterMap.Find(transform.position, out Water water);
            WaterDepth = wet ? Mathf.Max(0f, water.Surface - transform.position.y) : 0f;
            _current = WaterDepth > 0f ? water.Flow : Vector3.zero;

            // Wading in a current he is pushed along with it.
            float push = Now == Doing.Swimming ? 0f : Wading.PushOfCurrent(WaterDepth);
            if (push > 0f) _body.Move(_current * (push * Time.deltaTime));

            bool plunges = !floated && Wading.Floats(WaterDepth) && Now != Doing.Swimming;
            if (!plunges) return;
            Splash?.Invoke(Mathf.Max(0f, -_velocity.y));
            if (Now == Doing.Sliding) Crouch(false);
            Spin = WallSide = 0f;
            Now = Doing.Swimming;
            _velocity = Wading.BrokenFall(_velocity.ToRule()).ToEngine();        // the water breaks the fall: no damage
        }

        bool Bed(float within, out RaycastHit bed)
        {
            bool found = Physics.Raycast(transform.position + Vector3.up * 0.5f, Vector3.down, out bed, 0.5f + within, ~0, QueryTriggerInteraction.Ignore);
            return found && bed.collider is not CharacterController;
        }

        // River banks are steeper than anything he can walk up. From the water he may scramble up one, until he stands on easier ground.
        void Scramble()
        {
            if (WaterDepth > 0.05f) _scrambling = true;
            else if (_scrambling && Bed(0.6f, out RaycastHit under)) _scrambling = Vector3.Angle(under.normal, Vector3.up) >= _dryLimit - 8f;
            _body.slopeLimit = _scrambling ? ScrambleLimit : _dryLimit;
        }

        void Breathe(float dt) => Hurt(_lungs.Step(Under, Running, dt));

        void Swim(Vector3 way, bool jump, float dt)
        {
            Now = Doing.Swimming;
            bool dive = _controls.Dive.IsPressed();
            Vector3 ahead = way.sqrMagnitude > 0.01f ? way.normalized : transform.forward;
            if (jump && !Under && StartClimb(ahead)) return;        // out onto a bank or a rock

            if (!dive && Wading.CanStand(WaterDepth) && (_body.isGrounded || Bed(0.3f, out _)))
            {
                _wasGrounded = true;
                StopSwimming();
                return;
            }

            Camera eye = Camera.main;
            var stroke = new SwimStroke
            {
                Way = way.ToRule(),
                Facing = transform.forward.ToRule(),
                LookUp = eye ? eye.transform.forward.y : 0f,
                Fast = Running,
                Dive = dive,
                Rise = _controls.Jump.IsPressed(),
                Depth = WaterDepth,
                Current = _current.ToRule(),
                Gravity = _gravity,
            };
            SwimStep step = Swimming.Step(_velocity.ToRule(), stroke, dt);
            _body.Move(step.Velocity.ToEngine() * dt);

            bool against = (_body.collisionFlags & CollisionFlags.Sides) != 0;
            System.Numerics.Vector3 after = Swimming.AfterMove(step.Velocity, _body.velocity.ToRule(), _body.isGrounded, against);
            _velocity = after.ToEngine();
            float lean = Swimming.Lean(WaterDepth, after, step.Up, step.Along);
            SwimPitch = Mathf.MoveTowards(SwimPitch, lean, Swimming.LeanPerSecond * dt);
            if (WaterDepth <= 0f && _body.isGrounded) StopSwimming();
        }

        void StopSwimming()
        {
            Now = Doing.Walking;
            SwimPitch = 0f;
        }
    }
}
