using System;
using System.Collections.Generic;
using System.IO;
using OpenWorld.Rules.Vehicles;
using OpenWorld.Vehicles;
using UnityEngine;

namespace Idukki.Editor.Audio
{
    public static partial class AudioAssets
    {
        sealed class TestDrive
        {
            const int rate = 48000;
            const float step = 1f / rate;
            readonly string _vehicle;
            readonly VehicleSpec _spec;
            readonly VehicleSoundBank _sounds;
            VehicleSoundSampler _voice;
            List<float> _samples;
            float _v;
            float _pause;
            float _slope;
            float _rpm;
            int _gear;
            string _log;
            int _idleEnd;

            public TestDrive(string vehicle, VehicleSpec spec, VehicleSoundBank sounds)
            {
                _vehicle = vehicle;
                _spec = spec;
                _sounds = sounds;
            }

            public void Run()
            {
                DriveAbout();
                Save();
            }

            void DriveAbout()
            {
                _voice = new VehicleSoundSampler(rate, _sounds.Load(), 7u) { EngineOn = false };
                _samples = new List<float>();
                _v = 0f;
                _pause = 0f;
                _slope = 0f;
                _rpm = 0f;
                _gear = 0;
                _log = "";
                Part("off", 0.5f, 0f);
                _voice.EngineOn = true;
                Part("start", 3.5f, 0f);
                _idleEnd = _samples.Count;
                Part("flat-out", 15f, 1f);
                Part("cruise", 4f, 0.35f);
                _slope = _vehicle == "auto" ? 0.09f : 0.20f;
                Part("hill", 9f, 1f);
                _slope = 0f;
                Part("bumps", 1.5f, 0.3f, false, 0.8f);
                Part("lift-off", 7f, 0f);
                _v = 0f;
                _gear = 0;
                Part("standing", 1.5f, 0f);
                Part("horn", 1.2f, 0f, true);
                Part("idle", 1f, 0f);
                _voice.EngineOn = false;
                Part("switch-off", 3f, 0f);
                _voice.Inside = true;
                _voice.EngineOn = true;
                Part("inside", 1.2f, 0f);
                Part("inside-drive", 10f, 1f);
            }

            void Save()
            {
                float peak = 0f;
                double sum = 0;
                foreach (float s in _samples)
                {
                    peak = Mathf.Max(peak, Mathf.Abs(s));
                    sum += s * s;
                }
                Directory.CreateDirectory("Builds/Previews");
                string file = "Builds/Previews/" + _vehicle + "_sound.wav";
                using (var w = new BinaryWriter(File.Create(file)))
                {
                    int bytes = _samples.Count * 2;
                    w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                    w.Write(36 + bytes);
                    w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                    w.Write(16);
                    w.Write((short)1);
                    w.Write((short)1);
                    w.Write(rate);
                    w.Write(rate * 2);
                    w.Write((short)2);
                    w.Write((short)16);
                    w.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                    w.Write(bytes);
                    foreach (float s in _samples)
                    {
                        w.Write((short)Mathf.RoundToInt(Mathf.Clamp(s, -1f, 1f) * 32767f));
                    }
                }
                Debug.Log(
                    $"IDUKKI_SOUND_OK {file} seconds={_samples.Count / (float)rate:0.0} peak={peak:0.000} "
                        + $"rms={Math.Sqrt(sum / _samples.Count):0.000} idleSamples={_idleEnd} parts:{_log}"
                );
            }

            void Part(string name, float seconds, float pedal, bool horn = false, float shake = 0f)
            {
                _log += $" {_samples.Count / (float)rate:0.0}={name}";
                for (float t = 0f; t < seconds; t += step)
                {
                    int next = _spec.NextGear(_v, _gear);
                    if (next != _gear)
                    {
                        _gear = next;
                        _pause = 0.45f;
                        _log += $" {_samples.Count / (float)rate:0.0}=gear{_gear + 1}";
                    }
                    float push = _pause > 0f ? 0f : pedal;
                    _pause -= step;
                    float force =
                        _spec.DriveForce(_v, _gear) * push
                        - _spec.Resistance(_v) * (_v > 0.05f ? 1f : 0f)
                        - _slope * _spec.MassKg * 9.81f
                        - (
                            push < 0.02f && _v > 0.05f
                                ? _spec.EngineBrakingNm * _spec.GearRatios[_gear] * _spec.FinalDrive / _spec.TyreRadius * 0.5f
                                : 0f
                        );
                    _v = Mathf.Max(0f, _v + force / _spec.MassKg * step);
                    _rpm += (_spec.RpmAt(_v, _gear, push) - _rpm) * step * 12f;
                    _voice.Rpm = _rpm;
                    _voice.Load = push;
                    _voice.SpeedKmh = _v * 3.6f;
                    _voice.Horn = horn;
                    _voice.Gear = _gear + 1;
                    _voice.Shake = shake;
                    _samples.Add(_voice.Next());
                }
            }
        }
    }
}
