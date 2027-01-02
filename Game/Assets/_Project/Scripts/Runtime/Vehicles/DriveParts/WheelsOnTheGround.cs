using Idukki.Rules.Vehicles;
using Idukki.World;
using UnityEngine;

namespace Idukki.Vehicles
{
    /// <summary>
    /// The wheels as Unity has them: turned, driven, braked, drawn, and asked what they stand on. How well that holds is the rule's
    /// (Rules/Vehicles/UnderTheWheels).
    /// </summary>
    sealed class WheelsOnTheGround
    {
        readonly WheelCollider[] _wheels;
        readonly Transform[] _seen;
        readonly int[] _steered;
        readonly int[] _driven;
        readonly float[] _along;
        readonly float[] _across;
        readonly float[] _grip;

        public WheelsOnTheGround(WheelCollider[] wheels, Transform[] seen, int[] steered, int[] driven)
        {
            _wheels = wheels;
            _seen = seen;
            _steered = steered;
            _driven = driven;
            _along = System.Array.ConvertAll(wheels, w => w.forwardFriction.stiffness);
            _across = System.Array.ConvertAll(wheels, w => w.sidewaysFriction.stiffness);
            _grip = System.Array.ConvertAll(wheels, _ => 1f);
            Under = new UnderTheWheels(wheels.Length);
        }

        public UnderTheWheels Under { get; }

        /// <summary>At least one wheel touches the ground.</summary>
        public bool Any
        {
            get
            {
                foreach (WheelCollider w in _wheels)
                {
                    if (w.isGrounded)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public bool All
        {
            get
            {
                foreach (WheelCollider w in _wheels)
                {
                    if (!w.isGrounded)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        public void Turn(float degrees)
        {
            foreach (int i in _steered)
            {
                _wheels[i].steerAngle = degrees;
            }
        }

        /// <param name="braked">A foot or a hand is on the brake.</param>
        public void Give(AtTheWheels torque, bool braked, float speed)
        {
            foreach (WheelCollider w in _wheels)
            {
                w.motorTorque = 0f;
                w.brakeTorque = LockedWheel.Brake(torque.Brake, braked, w.rpm, speed);
            }

            foreach (int i in _driven)
            {
                _wheels[i].motorTorque = torque.Drive;
            }
        }

        public void Feel(float dt)
        {
            Under.Begin();
            for (int i = 0; i < _wheels.Length; i++)
            {
                if (_wheels[i].GetGroundHit(out WheelHit hit))
                {
                    Hold(i, Under.Touches(i, On(hit), Weather.Hold, dt));
                }
            }

            Under.End(Weather.Instance ? Weather.Instance.Wet : 0f);
        }

        /// <summary>The wheels that are seen follow the ones that roll.</summary>
        public void Draw()
        {
            for (int i = 0; i < _wheels.Length; i++)
            {
                _wheels[i].GetWorldPose(out Vector3 position, out Quaternion rotation);
                _seen[i].SetPositionAndRotation(position, rotation);
            }
        }

        static Footing On(WheelHit hit)
        {
            var on = new Footing
            {
                Grip = 1f,
                Load = hit.force,
                Slides = Mathf.Max(Mathf.Abs(hit.sidewaysSlip), Mathf.Abs(hit.forwardSlip)),
            };
            if (hit.collider is TerrainCollider)
            {
                on.Bare = true;
                on.Grip = UnderTheWheels.EarthGrip;
                on.Soft = UnderTheWheels.EarthSoft;
            }
            else if (hit.collider.TryGetComponent(out TrailSurface trail))
            {
                on.Bare = true;
                trail.At(hit.point, out on.Grip, out on.Soft, out _);
            }

            return on;
        }

        void Hold(int wheel, float grip)
        {
            if (_grip[wheel] == grip)
            {
                return;
            }

            _grip[wheel] = grip;
            WheelCollider w = _wheels[wheel];
            WheelFrictionCurve along = w.forwardFriction;
            WheelFrictionCurve across = w.sidewaysFriction;
            along.stiffness = _along[wheel] * grip;
            across.stiffness = _across[wheel] * grip;
            w.forwardFriction = along;
            w.sidewaysFriction = across;
        }
    }
}
