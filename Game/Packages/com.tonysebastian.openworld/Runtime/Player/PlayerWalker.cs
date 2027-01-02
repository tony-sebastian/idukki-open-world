using System;
using OpenWorld.Cameras;
using OpenWorld.Controls;
using OpenWorld.Core;
using OpenWorld.Rules.OnFoot;
using OpenWorld.Rules.Water;
using UnityEngine;

namespace OpenWorld.Player
{
    /// <summary>
    /// The player on foot: walks, runs, jumps, climbs over what a person could, falls, lands, rolls out of a hard landing at a run, wades and swims. Turning is
    /// done by whoever owns the view (OnFootCamera sets the heading). How fast, how high, how far and what comes of it are rules (Rules/OnFoot, Rules/Water);
    /// here the keys and the world are read, he is moved, and what the world did to the move is handed back.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerWalker : MonoBehaviour, IWalks
    {
        [SerializeField]
        float _eyes = 1.62f;

        /// <summary>How high his eyes are as he stands: the camera's place in his own view.</summary>
        float _struckUntil;

        public float EyeHeight => _eyes;

        public void SeeFrom(float eyes) => _eyes = eyes;

        /// <summary>What a person gets up on or over without a run-up: from a step too high to walk up, to a wall they can just reach the top of.</summary>
        public const float LowestClimb = ClimbOver.Lowest;
        public const float HighestClimb = ClimbOver.Highest;

        /// <summary>Deeper than this he floats and swims.</summary>
        public const float SwimDepth = Wading.SwimDepth;

        [SerializeField]
        float _walkSpeed = 1.45f;

        [SerializeField]
        float _runSpeed = 4.0f;

        [SerializeField]
        float _acceleration = 7f;

        [SerializeField]
        float _airControl = 2f;

        [SerializeField]
        float _jumpHeight = 0.42f;

        [SerializeField]
        float _runningJumpHeight = 0.62f;

        [SerializeField]
        float _gravity = 9.81f;

        readonly Afoot _course = new Afoot();
        readonly Lungs _lungs = new Lungs();
        readonly Footfalls _feet = new Footfalls();
        readonly ByHimself _byHimself = new ByHimself();
        CharacterController _body;
        GameControls _controls;
        PlayerHealth _health;
        ManAfoot _he;
        InTheWater _water;
        OnDryLand _land;
        UpOnSomething _climb;
        Stature _stature;

        /// <summary>Raised at each footfall with its weight, 0 to 1 (a run or a landing is heavier).</summary>
        public event Action<float> Footstep;

        /// <summary>Raised on entering deep water, with the downward speed.</summary>
        public event Action<float> Splash;

        public Doing Now => _course.Now;

        public Vector3 Velocity => _he?.Velocity ?? Vector3.zero;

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

        public bool WalkingByHimself => _byHimself.Goes;

        /// <summary>How far round he is in a flip, in degrees: forwards positive, 0 when upright.</summary>
        public float Spin => _course.Spin;

        /// <summary>Leaning away from the wall he runs along: -1 to 1, positive when the wall is on his right.</summary>
        public float WallSide => _course.WallSide;

        /// <summary>How high the thing being climbed is, in metres; the way he faces while climbing; and how long it takes.</summary>
        public float ClimbHeight => _climb?.Height ?? 0f;

        public Vector3 Climbing => _climb?.Way ?? Vector3.zero;

        public float ClimbSeconds => _climb?.Seconds ?? 0f;

        /// <summary>How deep he is in water, in metres from the soles; 0 on dry land.</summary>
        public float WaterDepth => _water?.Depth ?? 0f;

        /// <summary>His head is under water.</summary>
        public bool Under => Wading.HeadIsUnder(WaterDepth);

        /// <summary>The air he has left, 1 to 0. At 0 he begins to drown.</summary>
        public float Breath => _lungs.Air;

        /// <summary>How upright he swims because the bed is near, 0 to 1.</summary>
        public float Upright => _water?.Upright ?? 0f;

        /// <summary>How his body lies while he swims under water: degrees below (positive) or above the level.</summary>
        public float SwimPitch => _water?.Pitch ?? 0f;

        /// <summary>Puts the player somewhere, standing still.</summary>
        public void Teleport(Vector3 position, float heading)
        {
            Placed++;
            _he.Place(position);
            transform.rotation = Quaternion.Euler(0f, heading, 0f);
            _he.Velocity = Vector3.zero;
            _feet.Restart();
            _byHimself.Stops();
            _water.SetDown();
            _course.SetDown();
            _stature.Is(_course.Low);
        }

        /// <summary>He rolls, whatever he was at: thrown off something.</summary>
        public void Rolls() => _course.Rolls();

        /// <summary>He has left a vehicle that went or flew, with so much speed: he is in the air.</summary>
        public void Leaps(Vector3 speed, float dt)
        {
            _he.Velocity = speed;
            _course.Jumps();
            _body.Move(speed * dt); // off the ground that he last stood on
            _course.InTheAir(speed.y, dt);
        }

        /// <summary>A vehicle has run into him, with so much of its speed straight at him.</summary>
        /// <returns>It threw him.</returns>
        public bool IsRunInto(Vector3 itsSpeed, float straight)
        {
            if (!Knocked.IsThrown(straight) || Time.time < _struckUntil)
            {
                return false;
            }

            _struckUntil = Time.time + Knocked.OnceIn;
            Leaps(Knocked.Flies(itsSpeed.ToRule()).ToEngine(), Time.deltaTime);
            Rolls();
            Hurt(Knocked.Hurt(straight));
            return true;
        }

        /// <summary>He is in the water already, not fallen into it.</summary>
        public void Floats(Vector3 speed)
        {
            _course.Swims();
            _he.Velocity = speed;
        }

        /// <summary>His air, while he sits in something and does not walk or swim himself.</summary>
        public void Breathes(bool under, float dt) => Hurt(_lungs.Step(under, false, dt));

        /// <summary>Has him walk to a place by himself. Any movement key gives him back to the player.</summary>
        public void WalkTo(Vector3 place) => _byHimself.To(place.ToRule());

        /// <summary>Has him push at something for as long as the caller says; he does nothing else meanwhile.</summary>
        public void Push(bool pushing)
        {
            _course.Push(pushing);
            _he.Velocity = Vector3.zero;
        }

        /// <summary>Finds something to climb in a direction: where the top is and where he ends up. False if there is nothing, or no room.</summary>
        public bool FindClimb(Vector3 way, out Vector3 top, out Vector3 to, out float height) =>
            _climb.Find(way, out top, out to, out height);

        void Awake()
        {
            _body = GetComponent<CharacterController>();
            _controls = GameControls.Instance;
            _health = GetComponent<PlayerHealth>();
            _he = new ManAfoot(_body, _course);
            _water = new InTheWater(_he, _gravity);
            _climb = new UpOnSomething(_he);
            _stature = new Stature(_body);
            var gait = new Gait
            {
                Walk = _walkSpeed,
                Run = _runSpeed,
                Quickens = _acceleration,
                QuickensInTheAir = _airControl,
                Jump = _jumpHeight,
                RunningJump = _runningJumpHeight,
                Gravity = _gravity,
            };
            _land = new OnDryLand(_he, gait, _water, _climb, _stature, _feet);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || !_body.enabled || Now == Doing.Pushing)
            {
                return;
            }

            if (Now == Doing.Climbing)
            {
                if (_climb.Step(dt))
                {
                    _water.Out();
                }

                return;
            }

            bool jump = _controls.Jump.WasPressedThisFrame();
            Vector3 way = Way(jump, dt);
            float? plunge = _water.Wade(dt);
            if (plunge != null)
            {
                Splash?.Invoke(plunge.Value);
            }

            Hurt(_lungs.Step(Under, Running, dt));
            if (_water.Carries)
            {
                Swim(way, jump, dt);
            }
            else
            {
                OnLand(way, jump, dt);
            }

            _stature.Is(_course.Low);
        }

        // Where he is to go: as the player pushes him, or by himself to a place.
        Vector3 Way(bool jump, float dt)
        {
            Vector2 stick = Vector2.ClampMagnitude(_controls.Walk.ReadValue<Vector2>(), 1f);
            Steered = stick.sqrMagnitude > 0.01f;
            Running = _controls.Run.IsPressed() && Steered;
            Vector3 pushed = transform.forward * stick.y + transform.right * stick.x;
            return _byHimself.Way(transform.position.ToRule(), Steered || jump, dt)?.ToEngine() ?? pushed;
        }

        void OnLand(Vector3 way, bool jump, float dt)
        {
            _land.Step(way, Running, jump, _controls.Dive.WasPressedThisFrame(), Freely, dt);
            if (_land.Footfall > 0f)
            {
                Footstep?.Invoke(_land.Footfall);
            }

            Hurt(_land.Hurt);
        }

        void Hurt(float points)
        {
            if (points > 0f && _health)
            {
                _health.Damage(points);
            }
        }

        void Swim(Vector3 way, bool jump, float dt)
        {
            _course.Swims();
            bool dive = _controls.Dive.IsPressed();
            if (jump && !Under && _climb.Begin(_he.Ahead(way)))
            {
                return; // out onto a bank or a rock
            }

            if (_water.CanStand(dive))
            {
                _water.Leave(true);
            }
            else
            {
                _water.Swim(way, Running, dive, _controls.Jump.IsPressed(), dt);
            }
        }
    }
}
