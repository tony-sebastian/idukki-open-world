using System;
using NUnit.Framework;
using OpenWorld.Vehicles;

namespace Idukki.Tests
{
    /// <summary>The recorded vehicle sound: the shipped files are fit to loop, and the mixer turns engine speed, gears, start and switch-off into
    /// sound.</summary>
    [TestFixture("jeep")]
    [TestFixture("auto")]
    public sealed class VehicleSamplerTests
    {
        readonly bool _auto;
        float Idle => _auto ? 1300f : 800f;
        float Fast => _auto ? 4300f : 2600f;

        public VehicleSamplerTests(string vehicle) => _auto = vehicle == "auto";

        const int Rate = 48000;
        VehicleSoundSampler.Bank _bank;

        [OneTimeSetUp]
        public void Load() =>
            _bank = (_auto ? Idukki.Editor.Audio.AudioAssets.AutoSounds() : Idukki.Editor.Audio.AudioAssets.JeepSounds()).Load();

        VehicleSoundSampler Running(float rpm, float load, float kmh = 0f) =>
            new VehicleSoundSampler(Rate, _bank, 3u, true)
            {
                Rpm = rpm,
                Load = load,
                SpeedKmh = kmh,
            };

        static float[] Take(VehicleSoundSampler v, float seconds)
        {
            var x = new float[(int)(seconds * Rate)];
            for (int i = 0; i < x.Length; i++)
            {
                x[i] = v.Next();
            }

            return x;
        }

        static double Rms(float[] x)
        {
            double s = 0;
            foreach (float v in x)
            {
                s += v * v;
            }

            return Math.Sqrt(s / x.Length);
        }

        [Test]
        public void EveryLoopIsSeamless()
        {
            void Check(string name, float[] d, float atLeast = 2f)
            {
                Assert.Greater(d.Length, atLeast * Rate, name + " is long enough to loop");
                double step = 0;
                for (int i = 1; i < d.Length; i++)
                {
                    step = Math.Max(step, Math.Abs(d[i] - d[i - 1]));
                }

                Assert.LessOrEqual(Math.Abs(d[0] - d[^1]), step, name + " clicks where it wraps round");
                Assert.That(Rms(d), Is.InRange(0.10, 0.15), name + " level");
            }
            foreach (var l in _bank.Pulling)
            {
                Check("pulling " + l.Note, l.Data);
            }

            foreach (var l in _bank.Coasting)
            {
                Check("coasting " + l.Note, l.Data);
            }

            Check("tyres", _bank.Tyres);
            Check("gravel", _bank.Gravel);
            Check("rattle", _bank.Rattle);
            Check("horn", _bank.Horn, 0.5f);
        }

        [Test]
        public void EngineLoopsAreInOrderOfPitch()
        {
            foreach (var family in new[] { _bank.Pulling, _bank.Coasting })
            {
                for (int i = 1; i < family.Length; i++)
                {
                    Assert.Greater(family[i].Note, family[i - 1].Note * 1.1f);
                }
            }
        }

        [Test]
        public void TheEngineIsRunningWithinASecondOfTheKey()
        {
            var v = new VehicleSoundSampler(Rate, _bank, 3u) { EngineOn = false };
            Assert.Less(Rms(Take(v, 0.5f)), 0.001, "silent while switched off");
            v.EngineOn = true;
            Assert.Less(_bank.StartFiresAt, 0.7f);
            Take(v, 1f);
            Assert.Greater(Rms(Take(v, 1f)), 0.03, "running");
            v.EngineOn = false;
            Take(v, 3f);
            Assert.Less(Rms(Take(v, 0.5f)), 0.003, "silent again after switching off");
        }

        [Test]
        public void FullThrottleIsLouderThanIdle()
        {
            var fast = Running(Fast, 1f);
            Take(fast, 1f);
            var idle = Running(Idle, 0f);
            Take(idle, 1f);
            Assert.Greater(Rms(Take(fast, 2f)), 1.6 * Rms(Take(idle, 2f)));
        }

        [Test]
        public void AGearChangeIsHeard()
        {
            var a = Running(1500f, 0f);
            var b = Running(1500f, 0f);
            Take(a, 1f);
            Take(b, 1f);
            b.Gear = 2;
            float[] x = Take(a, 0.4f);
            float[] y = Take(b, 0.4f);
            for (int i = 0; i < x.Length; i++)
            {
                y[i] -= x[i];
            }

            Assert.Greater(Rms(y), 0.005, "the lever going home");
        }

        [Test]
        public void GravelIsHeardUnderTheWheelsOffTheTarmac()
        {
            VehicleSoundSampler Rolling(float rough) =>
                new VehicleSoundSampler(Rate, _bank, 3u)
                {
                    EngineOn = false,
                    SpeedKmh = 25f,
                    Rough = rough,
                };
            var road = Rolling(0f);
            var earth = Rolling(1f);
            Take(road, 1f);
            Take(earth, 1f);
            Assert.Greater(Rms(Take(earth, 2f)), 1.5 * Rms(Take(road, 2f)), "stones are louder than tarmac at 25 km/h");
        }

        [Test]
        public void ItNeverClips() // sound effects stay under -3 dBFS (docs/standards/AUDIO.md)
        {
            var v = Running(_auto ? 5300f : 3500f, 1f, 110f);
            v.Shake = 1f;
            v.Rough = 1f;
            v.Slip = 1f;
            v.Horn = true;
            foreach (float s in Take(v, 3f))
            {
                Assert.Less(Math.Abs(s), 0.708f);
            }
        }
    }
}
