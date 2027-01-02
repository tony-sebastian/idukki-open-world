using System;

namespace OpenWorld.Rules.Vehicles
{
    /// <summary>What one wheel stands on.</summary>
    public struct Footing
    {
        /// <summary>It runs on bare earth, not on a made road.</summary>
        public bool Bare;

        /// <summary>The grip, as a share of dry tarmac.</summary>
        public float Grip;

        /// <summary>How softly the earth gives: the share of the wheel's load that holds it back.</summary>
        public float Soft;

        /// <summary>The wheel's load, in newtons.</summary>
        public float Load;

        /// <summary>How far the tyre slides, sideways or along, whichever is more.</summary>
        public float Slides;
    }

    /// <summary>The ground under all the wheels: how well it holds, how hard it holds back, and how much the tyres slide on it.</summary>
    public sealed class UnderTheWheels
    {
        /// <summary>Beaten earth, dry, as a share of tarmac's grip.</summary>
        public const float EarthGrip = 0.80f;

        /// <summary>How softly beaten earth gives.</summary>
        public const float EarthSoft = 0.030f;

        const float GripChanges = 4f;

        readonly float[] _grip;
        float _softest;
        float _slides;
        float _holds;
        int _bare;
        int _down;

        public UnderTheWheels(int wheels)
        {
            _grip = new float[wheels];
            Array.Fill(_grip, 1f);
        }

        /// <summary>The share of the wheels that run on bare ground, 0 to 1.</summary>
        public float OffTheTarmac { get; private set; }

        /// <summary>How soft and wet the earth is, 0 (stones, tar) to 1 (mud).</summary>
        public float SoftGround { get; private set; }

        /// <summary>The grip under the wheels, as a share of dry tarmac.</summary>
        public float Grip { get; private set; } = 1f;

        /// <summary>How much the tyres are sliding, 0 (gripping) to 1 (fully sliding).</summary>
        public float Slip { get; private set; }

        /// <summary>The force the soft ground holds the vehicle back with, in newtons.</summary>
        public float HoldsBack { get; private set; }

        public void Begin()
        {
            _softest = 0f;
            _slides = 0f;
            _holds = 0f;
            _bare = 0;
            _down = 0;
            HoldsBack = 0f;
        }

        /// <summary>A wheel that touches the ground. Returns its grip now: a tyre does not lose or find it at once.</summary>
        /// <param name="wetRoad">What the rain leaves of the grip.</param>
        public float Touches(int wheel, Footing hit, float wetRoad, float dt)
        {
            float grip = Maths.Towards(_grip[wheel], hit.Grip * wetRoad, GripChanges * dt);
            _grip[wheel] = grip;
            _down++;
            if (hit.Bare)
            {
                _bare++;
            }

            _softest = MathF.Max(_softest, hit.Soft);
            _slides = MathF.Max(_slides, hit.Slides);
            _holds += grip;
            HoldsBack += hit.Soft * hit.Load;
            return grip;
        }

        /// <param name="wet">How wet the earth is, 0 to 1.</param>
        public void End(float wet)
        {
            Slip = Maths.InverseLerp(0.3f, 0.95f, _slides);
            SoftGround = _bare == 0 ? 0f : Maths.Clamp(Maths.InverseLerp(0.03f, 0.10f, _softest) + wet * 0.7f, 0f, 1f);
            if (_down == 0)
            {
                return;
            }

            OffTheTarmac = _bare / (float)_down;
            Grip = _holds / _down;
        }
    }
}
