using System;

namespace OpenWorld.Vehicles
{
    /// <summary>
    /// What a vehicle sounds like, one sample at a time. The game thread sets the targets; the audio thread calls <see cref="Render"/>.
    /// No Unity types, so tests and the offline preview hear exactly what the game plays. Two kinds: <see cref="VehicleSoundSampler"/>
    /// plays recorded engine loops, <see cref="VehicleSoundSynth"/> generates everything.
    /// </summary>
    public abstract class VehicleVoice
    {
        volatile float _rpm = 800f;
        volatile float _load;
        volatile float _speedKmh;
        volatile float _slip;
        volatile float _shake;
        volatile float _rough;
        volatile float _mud;
        volatile float _wet;
        volatile int _gear = 1;
        volatile bool _horn;
        volatile bool _engineOn = true;
        volatile bool _inside;

        // Written by the game thread and read by the audio thread. Plain floats: a torn read is impossible and a late one is inaudible.
        public float Rpm
        {
            get => _rpm;
            set => _rpm = value;
        } // engine speed
        public float Load
        {
            get => _load;
            set => _load = value;
        } // 0 = pedal up, 1 = full throttle
        public float SpeedKmh
        {
            get => _speedKmh;
            set => _speedKmh = value;
        } // road speed
        public float Slip
        {
            get => _slip;
            set => _slip = value;
        } // 0..1 tyre slide
        public float Shake
        {
            get => _shake;
            set => _shake = value;
        } // 0..1 how hard the body is being thrown about
        public float Rough
        {
            get => _rough;
            set => _rough = value;
        } // 0 = tarmac, 1 = earth and gravel under every wheel
        public float Mud
        {
            get => _mud;
            set => _mud = value;
        } // 0..1 soft wet earth instead of stones
        public float Wet
        {
            get => _wet;
            set => _wet = value;
        } // 0..1 water on the road, thrown up by the tyres
        public int Gear
        {
            get => _gear;
            set => _gear = value;
        } // a change is heard as the lever going home
        public bool Horn
        {
            get => _horn;
            set => _horn = value;
        }
        public bool EngineOn
        {
            get => _engineOn;
            set => _engineOn = value;
        } // false: switched off. Turning it on cranks and starts the engine
        public bool Inside
        {
            get => _inside;
            set => _inside = value;
        } // heard from the driver's seat

        /// <summary>Comes into hearing with everything as it is by now: an engine that was started out of hearing is not started again in front of
        /// us.</summary>
        public virtual void ComeIntoHearing() { }

        /// <summary>The next mono sample, soft-limited to stay under -3 dBFS.</summary>
        public abstract float Next();

        /// <summary>Fills an interleaved buffer; every channel gets the same signal multiplied by what was already there (Unity puts a 3D source's distance and
        /// pan there).</summary>
        public void Render(float[] data, int channels)
        {
            for (int i = 0; i < data.Length; i += channels)
            {
                float s = Next();
                for (int c = 0; c < channels; c++)
                {
                    data[i + c] *= s;
                }
            }
        }

        protected static float Clamp01(float x) =>
            x < 0f ? 0f
            : x > 1f ? 1f
            : x;

        /// <summary>A two-pole band-pass whose centre and sharpness can move every sample (state-variable form, stable to a quarter of the sample
        /// rate).</summary>
        protected struct Resonator
        {
            readonly float _dt;
            float _low;
            float _band;

            public Resonator(float dt)
            {
                _dt = dt;
                _low = 0f;
                _band = 0f;
            }

            public float Run(float input, float hz, float q)
            {
                float f = 2f * (float)Math.Sin(Math.PI * Math.Min(hz * _dt, 0.24f));
                _low += f * _band;
                float high = input - _low - _band / q;
                _band += f * high;
                return _band;
            }
        }

        protected struct OnePole
        {
            readonly float _dt;
            float _y;

            public OnePole(float dt)
            {
                _dt = dt;
                _y = 0f;
            }

            public float Low(float input, float hz)
            {
                _y += (input - _y) * (1f - (float)Math.Exp(-2.0 * Math.PI * hz * _dt));
                return _y;
            }
        }
    }
}
