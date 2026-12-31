using Idukki.Rules.Body;
using Idukki.Rules.OnFoot;
using Idukki.Rules.Water;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>
    /// Which movement his body makes on foot, and how far it is turned forward in one. Null is the locomotion: walking, jogging, running and standing.
    /// How a movement begins (ShownMovement), how he dives (HeadFirst) and comes ashore (Landfall) are rules.
    /// </summary>
    sealed class MovementOnFoot
    {
        static readonly int ActSpeed = Animator.StringToHash("ActSpeed");
        static readonly int DiveState = Animator.StringToHash(HeadFirst.Movement);

        readonly Animator _animator;
        readonly PlayerWalker _walker;
        readonly PlayerHealth _health;
        readonly Landfall _landfall = new Landfall();
        readonly HeadFirst _dive = new HeadFirst();
        readonly ShownJump _jump = new ShownJump();
        string _now;

        public MovementOnFoot(Animator animator, PlayerWalker walker)
        {
            _animator = animator;
            _walker = walker;
            _health = walker.GetComponent<PlayerHealth>();
        }

        float OverTheGround => new Vector2(_walker.Velocity.x, _walker.Velocity.z).magnitude;

        public void Step(float dt)
        {
            string wanted = Wanted(dt);
            if (wanted != _now)
            {
                _animator.CrossFadeInFixedTime(wanted ?? "Locomotion", ShownMovement.Fade(_now, wanted), 0, 0f);
            }

            _now = wanted;
            _animator.SetFloat(ActSpeed, ShownMovement.Plays(wanted, _walker.ClimbSeconds, _walker.Velocity.magnitude));
        }

        /// <summary>He sits: whatever he was at is over, also straight from a fall or a climb.</summary>
        public void Sits()
        {
            if (_now != null)
            {
                _animator.CrossFadeInFixedTime("Drive", 0.15f, 0);
            }

            _now = null;
            _animator.SetFloat(ActSpeed, 1f);
        }

        /// <summary>How far his body is turned forward, in degrees: a flip's turn, or a dive's, which follows his flight.</summary>
        public float Turned(float dt)
        {
            Vector3 going = _walker.Velocity;
            bool flies = _walker.Now is Doing.Jumping or Doing.Falling;
            float deep = WaterAround.DepthAhead(_walker.transform.position, going);
            float flight = _dive.Step(dt, flies, OverTheGround, going.y, deep, _walker.Spin, MovementShown.Share(_animator, DiveState));
            return _dive.Turn(dt, _walker.Now == Doing.Swimming, _walker.SwimPitch, flight);
        }

        // A dive in place of a jump, and getting his feet under him in place of a walk, where the rules of the water say so.
        string Wanted(float dt)
        {
            string moves = _landfall.Step(dt, _walker.Now == Doing.Swimming, _walker.WaterDepth, _dive.Now(Jumps(dt)));
            string hurt = _health.Seen.Step(dt, _health.IsDown);
            return moves ?? hurt ?? InHisHands.Clip ?? SeenHurt.Walks(_health.Fraction, _walker.Running);
        }

        string Jumps(float dt) => _jump.Step(dt, _walker.Now == Doing.Jumping, _walker.Now == Doing.Falling, OverTheGround, Moves());

        string Moves()
        {
            return _walker.Now switch
            {
                Doing.Falling => "Fall",
                Doing.Landing => "Land",
                Doing.Rolling => "Roll",
                Doing.Climbing => "Climb",
                Doing.Pushing => "Push",
                Doing.Flipping => "FlipLoop",
                Doing.Sliding => "Slide",
                Doing.Swimming => Strokes.Now(OverTheGround, _walker.Under),
                _ => null,
            };
        }
    }
}
