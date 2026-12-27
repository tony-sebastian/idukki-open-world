using System;
using Idukki.Controls;
using Idukki.World;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>What a person on foot is doing. The body picks its movement from this; the numbers behind it are all here.</summary>
    public enum Doing { Walking, Jumping, Falling, Landing, Rolling, Climbing, Swimming, Pushing }

    /// <summary>
    /// The player on foot: walks, runs, jumps, climbs over what a person could, falls, lands, rolls out of a hard landing at a run, wades and
    /// swims, at a person's speeds (a walk of about 5 km/h, a run of about 14). Turning is done by whoever owns the view (OnFootCamera
    /// sets the heading). One key does what fits: Jump climbs if there is something to climb.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerWalker : MonoBehaviour
    {
        public const float EyeHeight = 1.62f;
        /// <summary>What a person gets up on or over without a run-up: from a step too high to walk up, to a wall they can just reach the top of.</summary>
        public const float LowestClimb = 0.45f, HighestClimb = 2.15f;
        /// <summary>Deeper than this he floats and swims.</summary>
        public const float SwimDepth = 1.30f;
        const float ThinWall = 0.6f, RollAbove = 6.5f, HeavyLanding = 3.6f, FloatUpright = 1.42f, FloatFlat = 1.02f;

        [SerializeField] float _walkSpeed = 1.45f, _runSpeed = 4.0f, _acceleration = 7f, _airControl = 2f;
        [SerializeField] float _jumpHeight = 0.42f, _runningJumpHeight = 0.62f, _gravity = 9.81f, _walkStride = 0.72f, _runStride = 1.15f, _swimSpeed = 0.9f, _fastSwimSpeed = 1.6f;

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

        void Awake() { _body = GetComponent<CharacterController>(); _controls = GameControls.Instance; _health = GetComponent<PlayerHealth>(); _dryLimit = _body.slopeLimit; }

        /// <summary>Puts the player somewhere, standing still.</summary>
        public void Teleport(Vector3 position, float heading)
        {
            Place(position); transform.rotation = Quaternion.Euler(0f, heading, 0f);
            _velocity = Vector3.zero; _wasGrounded = true; Distance = 0f; Now = Doing.Walking; _busy = _inAir = 0f; WaterDepth = 0f; _scrambling = false; _goal = null;
        }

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
            Wade(); Scramble();
            if (Now == Doing.Swimming || WaterDepth > SwimDepth) { Swim(way, jump, dt); return; }

            bool grounded = _body.isGrounded; _busy = Mathf.Max(0f, _busy - dt); if (_busy <= 0f && (Now == Doing.Landing || Now == Doing.Rolling)) Now = Doing.Walking;
            if (jump && _busy <= 0f && StartClimb(way.sqrMagnitude > 0.01f ? way.normalized : transform.forward)) return;

            float pace = Running ? _runSpeed : _walkSpeed; if (WaterDepth > 0.15f) pace *= Mathf.Lerp(1f, 0.35f, WaterDepth / SwimDepth);        // water drags
            if (Now == Doing.Landing) pace *= 0.35f; else if (_scrambling && WaterDepth < 0.15f) pace = Mathf.Min(pace, 1.1f);
            Vector3 wanted = Now == Doing.Rolling ? _rollWay * 3.6f : way * pace, flat = new Vector3(_velocity.x, 0f, _velocity.z);
            flat = Vector3.MoveTowards(flat, wanted, (grounded ? _acceleration : _airControl) * dt);
            float vertical = _velocity.y;
            if (grounded)
            {
                vertical = -2f;                                                           // a little push keeps the feet on slopes and steps
                if (jump && _busy <= 0f) { vertical = Mathf.Sqrt(2f * _gravity * (flat.magnitude > 2.5f ? _runningJumpHeight : _jumpHeight)); Now = Doing.Jumping; _inAir = 0f; }
            }
            else vertical -= _gravity * dt;

            float fallSpeed = -_velocity.y; _velocity = new Vector3(flat.x, vertical, flat.z);
            _body.Move(_velocity * dt);

            bool nowGrounded = _body.isGrounded;
            if (nowGrounded)
            {
                if (!_wasGrounded) Land(fallSpeed, flat);
                else if (Now == Doing.Falling || (Now == Doing.Jumping && _inAir > 0.1f)) Now = Doing.Walking;
                _inAir = 0f;
            }
            else
            {
                _inAir += dt;
                if (Now != Doing.Rolling && (_inAir > 0.35f || _velocity.y < -3f) && _velocity.y < -0.5f) Now = Doing.Falling;        // walking down a step is not a fall
            }
            _wasGrounded = nowGrounded;
            Steps(nowGrounded, dt);
        }

        void Land(float fallSpeed, Vector3 flat)
        {
            Footstep?.Invoke(Mathf.Clamp01(0.5f + fallSpeed / 8f)); _sinceStep = 0f; Now = Doing.Walking;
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
            bool was = WaterDepth > SwimDepth; WaterDepth = WaterMap.Instance && WaterMap.Instance.SurfaceAt(transform.position, out float surface) ? Mathf.Max(0f, surface - transform.position.y) : 0f;
            if (!was && WaterDepth > SwimDepth && Now != Doing.Swimming) { Splash?.Invoke(Mathf.Max(0f, -_velocity.y)); Now = Doing.Swimming; _velocity *= 0.4f; }        // the water breaks the fall: no damage
        }

        bool Bed(float within, out RaycastHit bed) => Physics.Raycast(transform.position + Vector3.up * 0.5f, Vector3.down, out bed, 0.5f + within, ~0, QueryTriggerInteraction.Ignore) && !(bed.collider is CharacterController);

        // River banks are steeper than anything he can walk up. From the water he may scramble up one, until he stands on easier ground.
        void Scramble()
        {
            if (WaterDepth > 0.05f) _scrambling = true; else if (_scrambling && Bed(0.6f, out RaycastHit under) && Vector3.Angle(under.normal, Vector3.up) < _dryLimit - 8f) _scrambling = false;
            _body.slopeLimit = _scrambling ? ScrambleLimit : _dryLimit;
        }

        void Swim(Vector3 way, bool jump, float dt)
        {
            Now = Doing.Swimming; if (jump && StartClimb(way.sqrMagnitude > 0.01f ? way.normalized : transform.forward)) return;        // out onto a bank or a rock
            if (WaterDepth < SwimDepth - 0.12f && (_body.isGrounded || Bed(0.3f, out _))) { Now = Doing.Walking; _wasGrounded = true; return; }                    // standing again
            Vector3 flat = Vector3.MoveTowards(new Vector3(_velocity.x, 0f, _velocity.z), way * (Running ? _fastSwimSpeed : _swimSpeed), 2.2f * dt);
            // Upright in the water when still, stretched out on it when moving; he bobs back to that depth like a cork, slowly.
            float ride = Mathf.Lerp(FloatUpright, FloatFlat, Mathf.InverseLerp(0.15f, 0.6f, flat.magnitude)); float rise = Mathf.Clamp((WaterDepth - ride) * 3.2f, -1.5f, 1.8f);
            float vertical = Mathf.MoveTowards(_velocity.y, WaterDepth <= 0f ? -4f : rise, 14f * dt);
            _velocity = new Vector3(flat.x, vertical, flat.z); _body.Move(_velocity * dt); if (WaterDepth <= 0f && _body.isGrounded) Now = Doing.Walking;
        }
    }
}
