using OpenWorld.Core;
using OpenWorld.Rules.OnFoot;
using OpenWorld.Rules.Water;
using OpenWorld.World;
using UnityEngine;

namespace OpenWorld.Player
{
    /// <summary>The man in water: how deep he is in it, wading, the current, swimming, and up the wet bank out of it (Rules/Water,
    /// Rules/OnFoot/WetBank).</summary>
    sealed class InTheWater
    {
        const float FastestInWater = 14f; // metres a second, as for what falls into it
        const float Deep = 99f;
        const float FeelsAbove = 0.5f; // over his soles he begins to look for the ground

        readonly ManAfoot _he;
        readonly float _gravity;
        readonly float _dryLimit;
        Vector3 _current;
        float _bed = Deep; // the depth of the water where he is

        public InTheWater(ManAfoot he, float gravity)
        {
            _he = he;
            _gravity = gravity;
            _dryLimit = he.Body.slopeLimit;
        }

        /// <summary>From his soles, in metres; 0 on dry land.</summary>
        public float Depth { get; private set; }

        /// <summary>How upright he swims because the bed is near, 0 to 1.</summary>
        public float Upright { get; private set; }

        /// <summary>How his body lies under water: degrees below (positive) or above the level.</summary>
        public float Pitch { get; private set; }

        /// <summary>He gets up a bank on hands and feet, steeper than he could walk.</summary>
        public bool Scrambles { get; private set; }

        public bool Under => Wading.HeadIsUnder(Depth);

        /// <summary>He swims, or it is too deep to stand.</summary>
        public bool Carries => _he.Course.Now == Doing.Swimming || Wading.Floats(Depth);

        /// <summary>Out of it at once: he was put somewhere, or has climbed up.</summary>
        public void Out() => Depth = 0f;

        public void SetDown()
        {
            Scrambles = false;
            Out();
        }

        /// <summary>Feels how deep it is here. Returns how fast he comes down into deep water at this moment; none if he does not.</summary>
        public float? Wade(float dt)
        {
            bool floated = Wading.Floats(Depth);
            bool wet = WaterMap.Find(_he.It.position, out Water water);
            Depth = wet ? Mathf.Max(0f, water.Surface - _he.It.position.y) : 0f;
            _current = Depth > 0f ? water.Flow : Vector3.zero;
            _bed = Depth > 0f && Bed(Footing.FeelsFrom, out RaycastHit ground) ? Depth + Mathf.Max(0f, ground.distance - FeelsAbove) : Deep;
            Upright = Footing.Upright(_bed, Under);
            Vector3 against = _he.Velocity - _current;
            float pace = new Vector2(against.x, against.z).magnitude; // what keeps his feet on the ground is no movement
            if (RingField.IsStirredBy(Depth, pace))
            {
                var surface = new Vector3(_he.It.position.x, water.Surface, _he.It.position.z);
                OpenWorld.Rendering.WaterRings.Stir(surface, pace / FastestInWater);
            }

            bool swims = _he.Course.Now == Doing.Swimming;
            float push = swims ? 0f : Wading.PushOfCurrent(Depth); // wading in a current he is pushed along with it
            if (push > 0f)
            {
                _he.Body.Move(_current * (push * dt));
            }

            Bank();
            if (floated || swims || !Wading.Floats(Depth))
            {
                return null;
            }

            float down = Mathf.Max(0f, -_he.Velocity.y);
            _he.Course.Swims();
            _he.Velocity = Wading.BrokenFall(_he.Velocity.ToRule()).ToEngine(); // the water breaks the fall: no damage
            return down;
        }

        /// <summary>He has ground under his feet here, and does not mean to dive.</summary>
        public bool CanStand(bool dive) => !dive && (Footing.Bears(Depth, _bed) || (Wading.CanStand(Depth) && _he.Body.isGrounded));

        public void Swim(Vector3 way, bool fast, bool dive, bool rise, float dt)
        {
            Camera eye = Camera.main;
            var stroke = new SwimStroke
            {
                Way = way.ToRule(),
                Facing = _he.It.forward.ToRule(),
                LookUp = eye ? eye.transform.forward.y : 0f,
                Fast = fast,
                Dive = dive,
                Rise = rise,
                Depth = Depth,
                Upright = Upright,
                Current = _current.ToRule(),
                Gravity = _gravity,
            };
            SwimStep step = Swimming.Step(_he.Velocity.ToRule(), stroke, dt);
            _he.Body.Move(step.Velocity.ToEngine() * dt);

            bool against = (_he.Body.collisionFlags & CollisionFlags.Sides) != 0;
            System.Numerics.Vector3 after = Swimming.AfterMove(step.Velocity, _he.Body.velocity.ToRule(), _he.Body.isGrounded, against);
            _he.Velocity = after.ToEngine();
            Pitch = Mathf.MoveTowards(Pitch, Swimming.Lean(Depth, after, step.Up, step.Along), Swimming.LeanPerSecond * dt);
            if (Depth <= 0f && _he.Body.isGrounded)
            {
                Leave(false);
            }
        }

        /// <param name="stands">In water he can stand in; otherwise on dry land.</param>
        public void Leave(bool stands)
        {
            _he.Course.LeavesTheWater(stands);
            Pitch = 0f;
        }

        void Bank()
        {
            float? slope = Scrambles && Bed(0.6f, out RaycastHit under) ? Vector3.Angle(under.normal, Vector3.up) : (float?)null;
            Scrambles = WetBank.Scrambles(Scrambles, Depth, slope, _dryLimit);
            _he.Body.slopeLimit = Scrambles ? WetBank.Steepest : _dryLimit;
        }

        bool Bed(float within, out RaycastHit bed)
        {
            bool found = Physics.Raycast(
                _he.It.position + Vector3.up * FeelsAbove,
                Vector3.down,
                out bed,
                FeelsAbove + within,
                ~0,
                QueryTriggerInteraction.Ignore
            );
            return found && bed.collider is not CharacterController;
        }
    }
}
