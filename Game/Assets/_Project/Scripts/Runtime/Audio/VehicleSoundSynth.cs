using System;

namespace Idukki.Audio
{
    /// <summary>
    /// A vehicle's sound made from nothing but arithmetic: a four-cylinder diesel (one combustion pulse per firing, ringing through the
    /// block and exhaust), tyres on the road, wind, tyre squeal and a two-tone horn. No Unity types, so it runs on the audio thread, in
    /// tests and in the offline preview renderer alike. Set the targets from the game; call <see cref="Next"/> once per sample.
    /// </summary>
    public sealed class VehicleSoundSynth
    {
        // Targets, written by the game thread and read by the audio thread. Plain floats: a torn read is impossible and a late one is inaudible.
        public volatile float Rpm = 800f;          // engine speed
        public volatile float Load;                // 0 = pedal up, 1 = full throttle
        public volatile float SpeedKmh;            // road speed
        public volatile float Slip;                // 0..1 tyre slide
        public volatile bool Horn;

        readonly float _dt; readonly int _cylinders; uint _noise = 0x9E3779B9u;
        float _rpm = 800f, _load, _speed, _slip, _horn;
        double _cycle;                               // position in the four-stroke cycle, 0..1 = two crank turns
        int _nextCylinder; float _pulse, _pulseDecay, _burst, _burstDecay;
        readonly float[] _cylinderGain, _cylinderLate;
        Resonator _exhaust, _block, _body, _knockLow, _knockHigh, _clatter, _intake, _tyre, _wind, _squeal, _hornBody;
        OnePole _tone, _rumble; double _hornA, _hornB;

        /// <param name="sampleRate">Samples per second of the output.</param>
        /// <param name="cylinders">Firings per four-stroke cycle.</param>
        /// <param name="seed">Makes each vehicle's small irregularities its own.</param>
        public VehicleSoundSynth(int sampleRate, int cylinders = 4, uint seed = 1u)
        {
            _dt = 1f / sampleRate; _cylinders = cylinders; _noise ^= seed * 2654435761u; if (_noise == 0u) _noise = 1u;
            _cylinderGain = new float[cylinders]; _cylinderLate = new float[cylinders];
            // No two cylinders burn alike. This unevenness is most of what makes an idling diesel sound like one.
            for (int i = 0; i < cylinders; i++) { _cylinderGain[i] = 1f + 0.16f * Noise(); _cylinderLate[i] = 0.012f * Noise(); }
            _exhaust = new Resonator(_dt); _block = new Resonator(_dt); _body = new Resonator(_dt); _knockLow = new Resonator(_dt); _knockHigh = new Resonator(_dt); _clatter = new Resonator(_dt);
            _intake = new Resonator(_dt); _tyre = new Resonator(_dt); _wind = new Resonator(_dt); _squeal = new Resonator(_dt); _hornBody = new Resonator(_dt);
            _tone = new OnePole(_dt); _rumble = new OnePole(_dt);
        }

        float Noise() { _noise ^= _noise << 13; _noise ^= _noise >> 17; _noise ^= _noise << 5; return (_noise & 0xFFFFFF) / 8388608f - 1f; }

        /// <summary>The next mono sample, roughly within -1..1 (soft-limited).</summary>
        public float Next()
        {
            // Follow the targets smoothly: an engine has inertia, and stepping a filter clicks.
            _rpm += (Rpm - _rpm) * (1f - (float)Math.Exp(-_dt * 14f)); _load += (Load - _load) * (1f - (float)Math.Exp(-_dt * 18f));
            _speed += (SpeedKmh - _speed) * (1f - (float)Math.Exp(-_dt * 8f)); _slip += (Slip - _slip) * (1f - (float)Math.Exp(-_dt * 20f));
            _horn += ((Horn ? 1f : 0f) - _horn) * (1f - (float)Math.Exp(-_dt * (Horn ? 60f : 22f)));
            float rev = Math.Max(_rpm, 300f) / 60f, rpm01 = Clamp01((_rpm - 800f) / 2800f);

            // --- Engine. One cycle is two crank turns; the cylinders fire evenly through it, each a little early or late.
            _cycle += rev * 0.5 * _dt;
            float firingAt = (_nextCylinder + _cylinderLate[_nextCylinder % _cylinders]) / _cylinders;
            if (_cycle >= firingAt)
            {
                float strength = _cylinderGain[_nextCylinder % _cylinders] * (0.60f + 0.40f * _load) * (1f + 0.05f * Noise());
                _pulse += strength; _burst += strength * (0.55f + 0.45f * _load);
                _nextCylinder++; if (_nextCylinder >= _cylinders) { _nextCylinder = 0; _cycle -= 1.0; }
            }
            // The pressure pulse lasts a fixed slice of the crank turn, so it shortens as the engine speeds up; the burn's hiss is shorter still.
            _pulseDecay = (float)Math.Exp(-_dt * (rev * 16f + 110f)); _burstDecay = (float)Math.Exp(-_dt * (900f + 1500f * rpm01));
            float pulse = _pulse; _pulse *= _pulseDecay; float hiss = _burst * Noise(); _burst *= _burstDecay;

            float firing = rev * _cylinders * 0.5f;                       // firings per second
            float engine =
                  _exhaust.Run(pulse, Math.Max(60f, firing * 2f), 1.6f) * 0.50f                // the exhaust note follows the firing rate
                + _block.Run(pulse, 250f + 80f * rpm01, 3f) * 0.80f                             // the iron block ringing
                + _body.Run(pulse + hiss * 0.3f, 470f + 60f * rpm01, 2.5f) * 0.55f              // bonnet and bulkhead
                + _knockLow.Run(pulse + hiss * 0.6f, 820f, 5f) * (0.42f + 0.22f * _load)        // diesel knock
                + _knockHigh.Run(hiss, 1900f + 500f * rpm01, 4f) * (0.36f + 0.22f * _load)
                + _clatter.Run(hiss, 3600f, 3f) * 0.30f * (1.2f - 0.6f * rpm01)                 // injector and valve clatter, clearest at idle
                + _intake.Run(Noise(), 380f + 900f * rpm01, 1.4f) * (0.012f + 0.07f * _load * rpm01);   // intake and turbo breath under load
            // Off the throttle the sound closes up: less top, less level.
            engine = _tone.Low(engine, 2600f + 6000f * (0.3f + 0.7f * _load) * (0.5f + 0.5f * rpm01));
            engine *= 0.44f * (0.74f + 0.26f * _load) * (0.9f + 0.3f * rpm01);

            // --- Road. Tyre roar grows with speed and rises in pitch; wind arrives later and grows with the square of speed.
            float v = Clamp01(_speed / 110f), white = Noise();
            float tyres = _tyre.Run(white, 160f + 620f * v, 1.1f) * 0.20f * (float)Math.Pow(v, 1.3f) + _rumble.Low(white, 70f) * 0.40f * v;
            float wind = _wind.Run(Noise(), 300f + 500f * v, 0.7f) * 0.24f * v * v;
            float squeal = _squeal.Run(Noise(), 1050f + 380f * _slip, 14f) * 0.05f * _slip * _slip * Clamp01(_speed / 15f);

            // --- Horn: two reedy tones a major third apart through a small metal trumpet. Phases keep running so it never clicks.
            _hornA += 415.0 * _dt; _hornA -= Math.Floor(_hornA); _hornB += 523.0 * _dt; _hornB -= Math.Floor(_hornB);
            float horn = 0f;
            if (_horn > 0.0005f)
            {
                float reedA = (float)(_hornA < 0.38 ? 1.0 : -0.62), reedB = (float)(_hornB < 0.38 ? 1.0 : -0.62);        // narrow pulses: a buzzing reed
                horn = (_hornBody.Run(reedA + reedB, 2300f, 2.2f) * 0.20f + (reedA + reedB) * 0.035f) * _horn;
            }

            float mix = engine + tyres + wind + squeal + horn;
            return 0.7f * (float)Math.Tanh(mix * 0.95f);                  // limiter: never above -3 dBFS, and loud moments round off instead of clipping
        }

        /// <summary>Fills an interleaved buffer; every channel gets the same signal multiplied by what was already there (Unity puts a 3D source's distance and pan there).</summary>
        public void Render(float[] data, int channels)
        {
            for (int i = 0; i < data.Length; i += channels) { float s = Next(); for (int c = 0; c < channels; c++) data[i + c] *= s; }
        }

        static float Clamp01(float x) => x < 0f ? 0f : x > 1f ? 1f : x;

        /// <summary>A two-pole band-pass whose centre and sharpness can move every sample (state-variable form, stable to a quarter of the sample rate).</summary>
        struct Resonator
        {
            readonly float _dt; float _low, _band;
            public Resonator(float dt) { _dt = dt; _low = 0f; _band = 0f; }
            public float Run(float input, float hz, float q)
            {
                float f = 2f * (float)Math.Sin(Math.PI * Math.Min(hz * _dt, 0.24f));
                _low += f * _band; float high = input - _low - _band / q; _band += f * high; return _band;
            }
        }

        struct OnePole
        {
            readonly float _dt; float _y;
            public OnePole(float dt) { _dt = dt; _y = 0f; }
            public float Low(float input, float hz) { _y += (input - _y) * (1f - (float)Math.Exp(-2.0 * Math.PI * hz * _dt)); return _y; }
        }
    }
}
