using System;
using Idukki.Controls;
using Idukki.Core;
using Idukki.Rules.Water;
using Idukki.World;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>What a person on foot is doing. The body picks its movement from this; the numbers behind it are all here.</summary>
    public enum Doing { Walking, Jumping, Falling, Landing, Rolling, Climbing, Swimming, Pushing, Flipping, Sliding, WallRunning }

    /// <summary>
    /// The player on foot: walks, runs, jumps, climbs over what a person could, falls, lands, rolls out of a hard landing at a run, wades and
    /// swims, at a person's speeds (a walk of about 5 km/h, a run of about 14). Turning is done by whoever owns the view (OnFootCamera
    /// sets the heading). One key does what fits: Jump climbs if there is something to climb.
    /// A little beyond a person, never a superman: a second jump in the air is a flip, a running jump goes far, the dive key rolls or slides, and with a wall beside him
    /// at a run he takes a few steps along it and can kick off.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerWalker : MonoBehaviour
    {
        public const float EyeHeight = 1.62f;
        /// <summary>What a person gets up on or over without a run-up: from a step too high to walk up, to a wall they can just reach the top of.</summary>
        public const float LowestClimb = 0.45f, HighestClimb = 2.15f;
        /// <summary>Deeper than this he floats and swims.</summary>
        public const float SwimDepth = Wading.SwimDepth;
        const float ThinWall = 0.6f, RollAbove = 6.5f, HeavyLanding = 3.6f;

        [SerializeField] float _walkSpeed = 1.45f, _runSpeed = 4.0f, _acceleration = 7f, _airControl = 2f;
        [SerializeField] float _jumpHeight = 0.42f, _runningJumpHeight = 0.62f, _gravity = 9.81f, _walkStride = 0.72f, _runStride = 1.15f, _swimSpeed = 0.9f, _fastSwimSpeed = 1.6f;

        const float LeapSpeed = 5.6f, FlipLift = 3.7f, FlipFor = 0.62f, SlideFor = 0.85f, SlideSpeed = 6.2f, WallFor = 0.95f, WallReach = 0.62f;
        bool _flipped, _wallDone; float _wallLeft, _fullHeight; Vector3 _fullCentre, _wallNormal;
        /// <summary>How far round he is in a flip, in degrees: forwards positive, 0 when upright.</summary>
        public float Spin { get; private set; }
        /// <summary>Leaning away from the wall he runs along: -1 to 1, positive when the wall is on his right.</summary>
        public float WallSide { get; private set; }

        CharacterController _body; GameControls _controls; PlayerHealth _health; Vector3 _velocity; float _sinceStep; bool _wasGrounded = true;
        float _dryLimit; bool _scrambling;
        const float ScrambleLimit = 66f;                       // the steepest wet bank he can get up, on hands and feet, in degrees
        float _busy, _inAir; Vector3 _rollWay; Vector3 _climbFrom, _climbTop, _climbTo; float _climbTime, _climbFor;

        public Vector3 Velocity => _velocity;
        public bool Grounded => _body && _body.isGrounded;
        public bool Running { get; private set; }
        public Doing Now { get; private set; } = Doing.Walking;
        /// <summary>How deep he is in water, in metres from the soles; 0 on dry land.</summary>
        public float WaterDepth { get; private set; }
        /// <summary>How high the thing being climbed is, in metres.</summary>
        public float ClimbHeight { get; private set; }
        /// <summary>Metres walked since standing still; the camera's sway and the footsteps follow it.</summary>
        public float Distance { get; private set; }
        /// <summary>Raised at each footfall with its weight, 0 to 1 (a run or a landing is heavier).</summary>
        public event Action<float> Footstep;
        /// <summary>Raised on entering deep water, with the downward speed.</summary>
        public event Action<float> Splash;

        void Awake() { _body = GetComponent<CharacterController>(); _controls = GameControls.Instance; _health = GetComponent<PlayerHealth>(); _dryLimit = _body.slopeLimit; _fullHeight = _body.height; _fullCentre = _body.center; }

        /// <summary>Puts the player somewhere, standing still.</summary>
        public void Teleport(Vector3 position, float heading)
        {
            Placed++;
            Place(position); transform.rotation = Quaternion.Euler(0f, heading, 0f);
            _velocity = Vector3.zero; _wasGrounded = true; Distance = 0f; Now = Doing.Walking; _busy = _inAir = 0f; WaterDepth = 0f; _scrambling = false; _goal = null; _flipped = _wallDone = false; Spin = WallSide = 0f; Crouch(false);
        }

        /// <summary>How often he has been set down somewhere: his body then faces that way at once.</summary>
        public int Placed { get; private set; }

        Vector3? _goal; float _goalFor;
        /// <summary>Has him walk to a place by himself. Any movement key gives him back to the player.</summary>
        public void WalkTo(Vector3 place) { _goal = place; _goalFor = 8f; }
        public bool WalkingByHimself => _goal.HasValue;

        /// <summary>Has him push at something for as long as the caller says; he does nothing else meanwhile.</summary>
        public void Push(bool pushing) { Now = pushing ? Doing.Pushing : Doing.Walking; _velocity = Vector3.zero; _busy = 0f; }

        // A CharacterController that is on puts its owner back where it last was.
        void Place(Vector3 position) { bool was = _body.enabled; _body.enabled = false; transform.position = position; _body.enabled = was; }

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f || !_body.enabled || Now == Doing.Pushing) return;
            if (Now == Doing.Climbing) { Climb(dt); return; }

            Vector2 stick = Vector2.ClampMagnitude(_controls.Walk.ReadValue<Vector2>(), 1f); bool jump = _controls.Jump.WasPressedThisFrame();
            Vector3 way = transform.forward * stick.y + transform.right * stick.x; Running = _controls.Run.IsPressed() && stick.sqrMagnitude > 0.01f;
            if (_goal is { } goal)
            {
                Vector3 to = goal - transform.position; to.y = 0f; _goalFor -= dt;
                if (stick.sqrMagnitude > 0.01f || jump || to.sqrMagnitude < 0.04f || _goalFor <= 0f) _goal = null; else way = to.normalized * 0.75f;
            }
            Wade(); Scramble(); Breathe(dt);
            if (Now == Doing.Swimming || WaterDepth > SwimDepth) { Swim(way, jump, dt); return; }

            bool grounded = _body.isGrounded; _busy = Mathf.Max(0f, _busy - dt); if (_busy <= 0f && Now is Doing.Landing or Doing.Rolling) Now = Doing.Walking; Tricks(way, jump, grounded, dt);
            if (Now == Doing.WallRunning) { AlongWall(jump, dt); return; }
            if (jump && _busy <= 0f && StartClimb(way.sqrMagnitude > 0.01f ? way.normalized : transform.forward)) return;

            float pace = Running ? _runSpeed : _walkSpeed; pace *= Wading.Pace(WaterDepth);        // water drags
            if (Now == Doing.Landing) pace *= 0.35f; else if (_scrambling && WaterDepth < 0.15f) pace = Mathf.Min(pace, 1.1f);
            Vector3 wanted = Now == Doing.Rolling ? _rollWay * 3.6f : Now == Doing.Sliding ? _rollWay * Mathf.Lerp(1.4f, SlideSpeed, _busy / SlideFor) : way * pace, flat = new Vector3(_velocity.x, 0f, _velocity.z);
            flat = Vector3.MoveTowards(flat, wanted, (Now == Doing.Sliding ? 30f : grounded ? _acceleration : _airControl) * dt);
            float vertical = _velocity.y;
            if (grounded)
            {
                vertical = -2f;                                                           // a little push keeps the feet on slopes and steps
                if (jump && _busy <= 0f)
                {
                    bool leap = flat.magnitude > 2.5f; vertical = Mathf.Sqrt(2f * _gravity * (leap ? _runningJumpHeight : _jumpHeight)); if (leap && WaterDepth < 0.15f) flat = flat.normalized * Mathf.Max(flat.magnitude, LeapSpeed); Now = Doing.Jumping; _inAir = 0f;      // at a run the last step throws him forward
                }
            }
            else vertical -= _gravity * dt;

            float fallSpeed = -_velocity.y; _velocity = new Vector3(flat.x, vertical, flat.z);
            _body.Move(_velocity * dt);

            bool nowGrounded = _body.isGrounded;
            if (nowGrounded)
            {
                if (!_wasGrounded) Land(fallSpeed, flat);
                else if (Now is Doing.Falling or Doing.Flipping || (Now == Doing.Jumping && _inAir > 0.1f)) Now = Doing.Walking;
                _inAir = 0f; _flipped = _wallDone = false; Spin = 0f;
            }
            else
            {
                _inAir += dt;
                if (Now is not (Doing.Rolling or Doing.Flipping or Doing.Sliding) && (_inAir > 0.35f || _velocity.y < -3f) && _velocity.y < -0.5f) Now = Doing.Falling;        // walking down a step is not a fall
            }
            _wasGrounded = nowGrounded;
            Steps(nowGrounded, dt);
        }

        // ---- A little beyond a person.

        void Tricks(Vector3 way, bool jump, bool grounded, float dt)
        {
            if (Now == Doing.Sliding && (_busy <= 0f || !grounded && _inAir > 0.15f)) { if (Physics.CheckSphere(transform.position + Vector3.up * (_fullHeight - 0.3f), 0.2f, ~0, QueryTriggerInteraction.Ignore)) _busy = 0.12f; else { Crouch(false); Now = Doing.Walking; } }       // under something low he goes on until he is through
            if (Now == Doing.Flipping) { Spin = Mathf.MoveTowards(Spin, 360f * _spinWay, 360f / FlipFor * dt); if (Mathf.Abs(Spin) >= 360f) { Spin = 0f; Now = Doing.Falling; } }
            if (_busy <= 0f && grounded && Now == Doing.Walking && _controls.Dive.WasPressedThisFrame() && WaterDepth < 0.3f)
            {
                _rollWay = way.sqrMagnitude > 0.01f ? way.normalized : transform.forward; bool fast = new Vector2(_velocity.x, _velocity.z).magnitude > 3f; Now = fast ? Doing.Sliding : Doing.Rolling; _busy = fast ? SlideFor : 0.95f; if (fast) Crouch(true);
            }
            if (grounded || _inAir < 0.08f) return;
            if (jump && !_flipped && Now is Doing.Jumping or Doing.Falling && _velocity.y > -7f) { _flipped = true; _spinWay = way.sqrMagnitude > 0.01f && Vector3.Dot(way, transform.forward) < -0.3f ? -1f : 1f; Spin = 0.01f * _spinWay; Now = Doing.Flipping; _velocity.y = Mathf.Max(_velocity.y, 0f) * 0.4f + FlipLift; return; }
            Vector3 flat = new Vector3(_velocity.x, 0f, _velocity.z); if (_wallDone || Now != Doing.Jumping || flat.magnitude < 3.2f || way.sqrMagnitude < 0.01f) return;
            Vector3 right = Vector3.Cross(Vector3.up, flat.normalized);
            foreach (float side in new[] { 1f, -1f })
                if (Physics.Raycast(transform.position + Vector3.up * 1.1f, right * side, out RaycastHit wall, _body.radius + WallReach, ~0, QueryTriggerInteraction.Ignore) && Mathf.Abs(wall.normal.y) < 0.2f && !wall.rigidbody && Vector3.Dot(flat.normalized, wall.normal) > -0.6f)
                { _wallNormal = wall.normal; _wallLeft = WallFor; _wallDone = true; Now = Doing.WallRunning; WallSide = side; _velocity.y = Mathf.Max(_velocity.y, 1.3f); return; }
        }
        float _spinWay = 1f;

        void AlongWall(bool jump, float dt)
        {
            _wallLeft -= dt; Vector3 flat = new Vector3(_velocity.x, 0f, _velocity.z), along = Vector3.ProjectOnPlane(flat, _wallNormal).normalized;
            bool there = Physics.Raycast(transform.position + Vector3.up * 1.1f, -_wallNormal, out RaycastHit wall, _body.radius + WallReach + 0.15f, ~0, QueryTriggerInteraction.Ignore);
            if (jump) { _velocity = along * 3.6f + _wallNormal * 3.2f + Vector3.up * 3.9f; Now = Doing.Jumping; _flipped = false; _inAir = 0.1f; WallSide = 0f; Footstep?.Invoke(1f); return; }        // kicked off, and a flip is his again
            if (!there || _wallLeft <= 0f || _body.isGrounded) { Now = Doing.Falling; WallSide = 0f; return; }
            _wallNormal = wall.normal; float vertical = _velocity.y - _gravity * 0.32f * dt; _velocity = along * Mathf.Max(3.4f, flat.magnitude - 0.8f * dt) - _wallNormal * 0.5f; _velocity.y = vertical; _body.Move(_velocity * dt); _inAir += dt; _wasGrounded = false;
            _sinceStep += flat.magnitude * dt; if (_sinceStep > _runStride) { _sinceStep = 0f; Footstep?.Invoke(0.7f); }
        }

        void Crouch(bool low) { _body.height = low ? 0.92f : _fullHeight; _body.center = low ? new Vector3(_fullCentre.x, _fullCentre.y - (_fullHeight - 0.92f) * 0.5f, _fullCentre.z) : _fullCentre; }

        void Land(float fallSpeed, Vector3 flat)
        {
            Footstep?.Invoke(Mathf.Clamp01(0.5f + fallSpeed / 8f)); _sinceStep = 0f; if (Now == Doing.Sliding) Crouch(false); Now = Doing.Walking; Spin = 0f;
            float hurt = PlayerHealth.DamageForFall(fallSpeed);
            if (fallSpeed > RollAbove && flat.magnitude > 1.2f) { Now = Doing.Rolling; _busy = 0.95f; _rollWay = flat.normalized; hurt *= 0.45f; }        // carrying speed forward, he rolls and takes less
            else if (fallSpeed > HeavyLanding) { Now = Doing.Landing; _busy = Mathf.Lerp(0.3f, 0.9f, Mathf.InverseLerp(HeavyLanding, 10f, fallSpeed)); }
            if (_health) _health.Damage(hurt);
        }

        void Steps(bool grounded, float dt)
        {
            float moved = new Vector3(_body.velocity.x, 0f, _body.velocity.z).magnitude * dt;
            if (grounded && moved > 0.0005f)
            {
                Distance += moved; _sinceStep += moved;
                if (_sinceStep >= (Running ? _runStride : _walkStride) && Now == Doing.Walking) { _sinceStep = 0f; Footstep?.Invoke(Running ? 0.8f : 0.45f); }
            }
            else if (moved <= 0.0005f) _sinceStep = Mathf.Max(_sinceStep, _walkStride * 0.5f);       // the first step after standing comes quickly
        }

        // ---- Climbing: up onto something, or over it if it is thin (a parapet, a railing, a boundary wall).

        /// <summary>Finds something to climb in a direction: where the top is and where he ends up. False if there is nothing, or no room.</summary>
        public bool FindClimb(Vector3 way, out Vector3 top, out Vector3 to, out float height)
        {
            top = to = default; height = 0f; way.y = 0f; way.Normalize(); Vector3 feet = transform.position; const int All = ~0; const QueryTriggerInteraction NoTriggers = QueryTriggerInteraction.Ignore;
            if (!_body.isGrounded && Now != Doing.Swimming) return false;
            RaycastHit wall = default; bool found = false;
            foreach (float at in new[] { 0.35f, 0.75f, 1.2f, 1.7f })
                if (Physics.Raycast(feet + Vector3.up * at, way, out RaycastHit hit, _body.radius + 0.75f, All, NoTriggers) && hit.normal.y < 0.55f && !(hit.collider is CharacterController) && (!found || hit.distance < wall.distance)) { wall = hit; found = true; }
            if (!found) return false;
            if (wall.rigidbody && wall.rigidbody.linearVelocity.sqrMagnitude > 1f) return false;                        // not onto a moving vehicle
            float above = feet.y + HighestClimb + 0.25f; Vector3 lip = new Vector3(wall.point.x, above, wall.point.z) + way * 0.10f;
            if (!Physics.Raycast(lip, Vector3.down, out RaycastHit edge, HighestClimb + 0.25f, All, NoTriggers) || edge.normal.y < 0.7f) return false;
            height = edge.point.y - feet.y; if (height < LowestClimb || height > HighestClimb) return false;
            if (Physics.Raycast(feet + Vector3.up * 1f, Vector3.up, height + 0.75f, All, NoTriggers)) return false;     // something overhead
            // Does the top go on, or is there nothing behind it? Over a thin wall he goes on down the other side.
            Vector3 beyond = new Vector3(wall.point.x, edge.point.y, wall.point.z) + way * (ThinWall + _body.radius);
            bool thin = !Physics.Raycast(beyond + Vector3.up * 0.4f, Vector3.down, 0.4f + 0.3f, All, NoTriggers);
            top = new Vector3(wall.point.x, edge.point.y, wall.point.z) - way * 0.12f; to = thin ? beyond + Vector3.up * 0.06f : new Vector3(wall.point.x, edge.point.y + 0.03f, wall.point.z) + way * (_body.radius + 0.12f);
            Vector3 low = to + Vector3.up * (_body.radius + 0.1f), high = to + Vector3.up * (_body.height - _body.radius);
            return !Physics.CheckCapsule(low, high, _body.radius * 0.85f, All, NoTriggers);
        }

        bool StartClimb(Vector3 way)
        {
            if (!FindClimb(way, out Vector3 top, out Vector3 to, out float height)) return false;
            _climbFrom = transform.position; _climbTop = top; _climbTo = to; _climbTime = 0f; ClimbHeight = height; _climbFor = 0.42f + 0.34f * height; Now = Doing.Climbing; Climbing = way; _velocity = Vector3.zero; return true;
        }

        /// <summary>The way he is facing while climbing.</summary>
        public Vector3 Climbing { get; private set; }
        /// <summary>How long the present climb takes, in seconds.</summary>
        public float ClimbSeconds => _climbFor;

        void Climb(float dt)
        {
            _climbTime += dt; float t = Mathf.Clamp01(_climbTime / _climbFor), up = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.72f, t)), over = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 1f, t));
            Vector3 low = Vector3.Lerp(_climbFrom, new Vector3(_climbTop.x, _climbFrom.y, _climbTop.z), Mathf.InverseLerp(0f, 0.4f, t)); low.y = Mathf.Lerp(_climbFrom.y, _climbTo.y, up);
            Place(Vector3.Lerp(low, _climbTo, over));
            if (t < 1f) return;
            Now = Doing.Walking; _velocity = Climbing * 1.2f; _wasGrounded = false; _inAir = 0f; WaterDepth = 0f;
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

        bool Bed(float within, out RaycastHit bed) => Physics.Raycast(transform.position + Vector3.up * 0.5f, Vector3.down, out bed, 0.5f + within, ~0, QueryTriggerInteraction.Ignore) && !(bed.collider is CharacterController);

        // River banks are steeper than anything he can walk up. From the water he may scramble up one, until he stands on easier ground.
        void Scramble()
        {
            if (WaterDepth > 0.05f) _scrambling = true; else if (_scrambling && Bed(0.6f, out RaycastHit under) && Vector3.Angle(under.normal, Vector3.up) < _dryLimit - 8f) _scrambling = false;
            _body.slopeLimit = _scrambling ? ScrambleLimit : _dryLimit;
        }

        /// <summary>His head is under water.</summary>
        public bool Under => Wading.HeadIsUnder(WaterDepth);
        /// <summary>The air he has left, 1 to 0. At 0 he begins to drown.</summary>
        public float Breath => _lungs.Air;
        /// <summary>How his body lies while he swims under water: degrees below (positive) or above the level.</summary>
        public float SwimPitch { get; private set; }

        readonly Lungs _lungs = new Lungs();
        Vector3 _current;

        void Breathe(float dt)
        {
            float harm = _lungs.Step(Under, Running, dt);
            if (harm > 0f && _health) _health.Damage(harm);
        }

        // The rules of the water are in Idukki.Rules.Water (Wading, Lungs, Swimming). Here the keys and the water are read, he is moved, and
        // what the world did to the move is handed back.
        void Swim(Vector3 way, bool jump, float dt)
        {
            Now = Doing.Swimming;
            bool dive = _controls.Dive.IsPressed();
            bool rise = _controls.Jump.IsPressed();
            Vector3 ahead = way.sqrMagnitude > 0.01f ? way.normalized : transform.forward;
            if (jump && !Under && StartClimb(ahead)) return;        // out onto a bank or a rock

            if (!dive && Wading.CanStand(WaterDepth) && (_body.isGrounded || Bed(0.3f, out _)))
            {
                Now = Doing.Walking;        // standing again
                _wasGrounded = true;
                SwimPitch = 0f;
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
                Rise = rise,
                Depth = WaterDepth,
                Current = _current.ToRule(),
                Speed = _swimSpeed,
                FastSpeed = _fastSwimSpeed,
                Gravity = _gravity,
            };
            SwimStep step = Swimming.Step(_velocity.ToRule(), stroke, dt);
            _body.Move(step.Velocity.ToEngine() * dt);

            bool against = (_body.collisionFlags & CollisionFlags.Sides) != 0;
            System.Numerics.Vector3 after = Swimming.AfterMove(step.Velocity, _body.velocity.ToRule(), _body.isGrounded, against);
            _velocity = after.ToEngine();
            float lean = Swimming.Lean(WaterDepth, after, step.Up, step.Along);
            SwimPitch = Mathf.MoveTowards(SwimPitch, lean, Swimming.LeanPerSecond * dt);

            if (WaterDepth > 0f || !_body.isGrounded) return;
            Now = Doing.Walking;
            SwimPitch = 0f;
        }
    }
}
