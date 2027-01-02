using System;

namespace OpenWorld.Vehicles
{
    /// <summary>
    /// A vehicle's sound from recordings, the way driving games do it: steady engine loops at several speeds, each played faster or
    /// slower to match the engine and faded into its neighbours. Nothing here is a recording of driving or of a gear change; the gears
    /// are heard because the engine speed really drops and climbs. Tyres, body rattle, gear lever, horn, start and switch-off sit on top.
    /// </summary>
    public sealed class VehicleSoundSampler : VehicleVoice
    {
        /// <summary>A steady engine recording and the pitch of its firing note as recorded, in Hz.</summary>
        public sealed class Loop
        {
            public float[] Data { get; set; }
            public float Note { get; set; }
            public double At { get; set; }
        }

        /// <summary>The recordings, mono at <see cref="SampleRate"/>. Loops are seamless and all have the same loudness (RMS 0.125).</summary>
        public sealed class Bank
        {
            public int SampleRate { get; set; } = 48000;
            public Loop[] Pulling { get; set; }
            public Loop[] Coasting { get; set; } // engine under load and with the pedal up, lowest note first
            public float[] Tyres { get; set; }
            public float[] Gravel { get; set; }
            public float[] Mud { get; set; }
            public float[] Rattle { get; set; }
            public float[] Horn { get; set; } // loops
            public float[] Start { get; set; }
            public float[] Stop { get; set; }
            public float[] Lever { get; set; } // played once
            public float StartFiresAt { get; set; } // seconds into Start at which the engine is running

            // The loops are played at IdleNote (Hz) at IdleRpm, rising a little slower than the revs. Rising exactly with the revs
            // stretches a loop so far from its own pitch that it stops sounding like metal. RevRange above idle it is at its loudest.
            public float IdleRpm { get; set; } = 850f;
            public float IdleNote { get; set; } = 45f;
            public float NoteRise { get; set; } = 0.75f;
            public float RevRange { get; set; } = 2000f;
        }

        struct Shot
        {
            public float[] Data;
            public double At;
            public float Gain;
        }

        readonly float _dt;
        readonly float _rate;
        readonly Bank _bank;
        readonly Shot[] _shots = new Shot[3];
        const int StartShot = 0;
        const int StopShot = 1;
        const int LeverShot = 2;
        float _rpm;
        float _load;
        float _speed;
        float _slip;
        float _shake;
        float _horn;
        float _engine;
        float _inside;
        float _sinceStart;
        bool _on;
        int _gear;
        uint _noise;
        double _tyresAt;
        double _gravelAt;
        double _mudAt;
        float _rough;
        float _mud;
        float _wet;
        double _rattleAt;
        double _hornAt;
        OnePole _cabin;
        Resonator _wind;
        Resonator _squeal;
        Resonator _spray;

        /// <param name="running">True when the engine is already turning over; false to hear it start.</param>
        public VehicleSoundSampler(int outputRate, Bank bank, uint seed = 1u, bool running = false)
        {
            _dt = 1f / outputRate;
            _bank = bank;
            _rate = bank.SampleRate / (float)outputRate;
            _noise = seed * 2654435761u;
            if (_noise == 0u)
            {
                _noise = 1u;
            }

            _rpm = running ? bank.IdleRpm : 0f;
            _on = running;
            _engine = running ? 1f : 0f;
            _sinceStart = 99f;
            _gear = Gear;
            _cabin = new OnePole(_dt);
            _wind = new Resonator(_dt);
            _squeal = new Resonator(_dt);
            _spray = new Resonator(_dt);
            // Two of the same vehicle side by side must not play the same recording in step.
            _bank = new Bank
            {
                SampleRate = bank.SampleRate,
                Pulling = Copy(bank.Pulling),
                Coasting = Copy(bank.Coasting),
                Tyres = bank.Tyres,
                Gravel = bank.Gravel,
                Mud = bank.Mud,
                Rattle = bank.Rattle,
                Horn = bank.Horn,
                Start = bank.Start,
                Stop = bank.Stop,
                Lever = bank.Lever,
                StartFiresAt = bank.StartFiresAt,
                IdleRpm = bank.IdleRpm,
                IdleNote = bank.IdleNote,
                NoteRise = bank.NoteRise,
                RevRange = bank.RevRange,
            };
        }

        // Shares the samples, keeps its own play position.
        Loop[] Copy(Loop[] from)
        {
            var to = new Loop[from.Length];
            for (int i = 0; i < to.Length; i++)
            {
                to[i] = new Loop
                {
                    Data = from[i].Data,
                    Note = from[i].Note,
                    At = (Noise() * 0.5f + 0.5f) * (from[i].Data.Length - 2),
                };
            }

            return to;
        }

        public override void ComeIntoHearing()
        {
            _on = EngineOn;
            _engine = _on ? 1f : 0f;
            _sinceStart = 99f;
            _gear = Gear;
            _rpm = Rpm;
            _load = Load;
            _speed = SpeedKmh;
            Play(StartShot, null, 0f);
            Play(StopShot, null, 0f);
        }

        float Noise()
        {
            _noise ^= _noise << 13;
            _noise ^= _noise >> 17;
            _noise ^= _noise << 5;
            return (_noise & 0xFFFFFF) / 8388608f - 1f;
        }

        static float Read(float[] data, ref double at, double step)
        {
            int i = (int)at;
            int j = i + 1;
            if (j >= data.Length)
            {
                j = 0;
            }

            float f = (float)(at - i);
            float s = data[i] + (data[j] - data[i]) * f;
            at += step;
            if (at >= data.Length)
            {
                at -= data.Length;
            }

            return s;
        }

        float Once(int which)
        {
            ref Shot shot = ref _shots[which];
            if (shot.Data == null)
            {
                return 0f;
            }

            int i = (int)shot.At;
            if (i >= shot.Data.Length - 1)
            {
                shot.Data = null;
                return 0f;
            }
            float f = (float)(shot.At - i);
            float s = shot.Data[i] + (shot.Data[i + 1] - shot.Data[i]) * f;
            shot.At += _rate;
            return s * shot.Gain;
        }

        void Play(int which, float[] data, float gain)
        {
            _shots[which] = new Shot { Data = data, Gain = data == null ? 0f : gain };
        }

        // The two loops either side of the wanted note, faded so that the loudness stays level between them. All loops keep turning.
        float Engine(Loop[] loops, float note)
        {
            float sum = 0f;
            for (int i = 0; i < loops.Length; i++)
            {
                Loop l = loops[i];
                float w = 1f;
                if (note < l.Note)
                {
                    if (i > 0)
                    {
                        w = Clamp01(Position(loops[i - 1].Note, l.Note, note));
                    }
                }
                else if (i < loops.Length - 1)
                {
                    w = Clamp01(1f - Position(l.Note, loops[i + 1].Note, note));
                }

                double at = l.At;
                float s = Read(l.Data, ref at, _rate * note / l.Note);
                l.At = at;
                if (w > 0f)
                {
                    sum += s * (float)Math.Sqrt(w);
                }
            }
            return sum;
        }

        // Stones, soft earth, or both, by what is under the wheels.
        float Ground(float v)
        {
            _mud += (Mud - _mud) * _dt * 6f;
            float stones = Read(_bank.Gravel, ref _gravelAt, _rate * (0.8f + 0.4f * v));
            if (_bank.Mud == null || _mud < 0.01f)
            {
                return stones;
            }

            return stones * (float)Math.Sqrt(1f - 0.9f * _mud)
                + Read(_bank.Mud, ref _mudAt, _rate * (0.7f + 0.5f * v)) * (float)Math.Sqrt(_mud);
        }

        static float Position(float low, float high, float note) => (float)(Math.Log(note / low) / Math.Log(high / low));

        public override float Next()
        {
            Switches();
            FollowTheVehicle();

            // --- Engine. Two families: pulling, and holding the vehicle back with the pedal up. The pedal fades between them.
            float engine = EngineSound();

            // --- Road, body, gear lever.
            float v = Clamp01(_speed / 90f);
            float tyres = Read(_bank.Tyres, ref _tyresAt, _rate * (0.6f + 0.6f * v)) * 1.1f * (float)Math.Pow(v, 1.2f);
            // Off the tarmac the stones are heard from walking pace on, and drown the hum of the tread.
            _rough += (Rough - _rough) * _dt * 9f;
            if (_bank.Gravel != null && _rough > 0.01f)
            {
                tyres = tyres * (1f - 0.7f * _rough) + Ground(v) * 0.95f * _rough * (float)Math.Pow(Clamp01(_speed / 45f), 0.7f);
            }

            float rattle = Read(_bank.Rattle, ref _rattleAt, _rate) * (0.9f * _shake + 0.10f * v);
            float lever = Once(LeverShot);
            float wind = _wind.Run(Noise(), 300f + 500f * v, 0.7f) * 0.14f * v * v;
            float squeal =
                _squeal.Run(Noise(), 1050f + 380f * _slip, 14f)
                * 0.05f
                * _slip
                * _slip
                * Clamp01(_speed / 15f)
                * (1f - 0.8f * _wet)
                * (1f - _rough);
            // Water thrown up by the tread: a broad hiss that grows with speed.
            _wet += (Wet - _wet) * _dt * 4f;
            if (_wet > 0.01f)
            {
                tyres += _spray.Run(Noise(), 2300f + 1500f * v, 0.6f) * 0.16f * _wet * (float)Math.Pow(Clamp01(_speed / 70f), 1.3f);
            }

            float horn = _horn > 0.001f ? Read(_bank.Horn, ref _hornAt, _rate) * 3.2f * _horn : 0f;
            if (_horn <= 0.001f)
            {
                _hornAt = 0;
            }

            // --- From the driver's seat the bonnet and floor take the edge off the engine and tyres; the lever and the rattling are in there with you.
            float outside = engine + tyres + horn;
            float muffled = _cabin.Low(outside, 1500f);
            outside += (muffled * 0.85f + outside * 0.15f - outside) * _inside;
            float mix = outside + wind * (1f + _inside) + squeal + rattle * (0.6f + 0.5f * _inside) + lever * (0.35f + 0.65f * _inside);
            return 0.7f * (float)Math.Tanh(mix * 1.4f);
        }

        float EngineSound()
        {
            float rev01 = Clamp01((_rpm - _bank.IdleRpm) / _bank.RevRange);
            float note = _bank.IdleNote * (float)Math.Pow(Math.Max(_rpm, 500f) / _bank.IdleRpm, _bank.NoteRise);
            float pull = Clamp01(_load * 2.5f);
            float engine =
                Engine(_bank.Pulling, note) * (float)Math.Sqrt(pull) + Engine(_bank.Coasting, note) * (float)Math.Sqrt(1f - pull);
            engine *= (0.80f + 0.45f * rev01 + 1.00f * _load) * _engine;
            engine += Once(StartShot) * (1f - 0.6f * _engine) + Once(StopShot);
            return engine;
        }

        void FollowTheVehicle()
        {
            _rpm += (Rpm - _rpm) * _dt * 14f;
            _load += (Load - _load) * _dt * 14f;
            _speed += (SpeedKmh - _speed) * _dt * 8f;
            _slip += (Slip - _slip) * _dt * 20f;
            _shake += (Shake - _shake) * _dt * (Shake > _shake ? 40f : 6f);
            _horn += ((Horn ? 1f : 0f) - _horn) * _dt * (Horn ? 60f : 25f);
            _inside += ((Inside ? 1f : 0f) - _inside) * _dt * 12f;
            _sinceStart += _dt;
            bool turning = _on && _sinceStart >= _bank.StartFiresAt;
            _engine += ((turning ? 1f : 0f) - _engine) * _dt * (turning ? 5f : 14f);
        }

        void Switches()
        {
            if (EngineOn != _on)
            {
                _on = EngineOn;
                if (_on)
                {
                    Play(StartShot, _bank.Start, 1f);
                    Play(StopShot, null, 0f);
                    _sinceStart = 0f;
                    _rpm = _bank.IdleRpm;
                }
                else
                {
                    Play(StopShot, _bank.Stop, 1f);
                    Play(StartShot, null, 0f);
                }
            }
            if (Gear != _gear)
            {
                _gear = Gear;
                if (_on)
                {
                    Play(LeverShot, _bank.Lever, 0.55f);
                }
            }
        }
    }
}
