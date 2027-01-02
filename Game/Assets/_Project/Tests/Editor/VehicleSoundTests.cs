using System;
using NUnit.Framework;
using OpenWorld.Audio;
using OpenWorld.Vehicles;

namespace Idukki.Tests
{
    /// <summary>The generated vehicle sound: right pitch for the engine speed, louder under load, never clipping, horn only when asked.</summary>
    public sealed class VehicleSoundTests
    {
        const int Rate = 48000;

        static float[] Render(float rpm, float load, float kmh, bool horn, float seconds = 2f)
        {
            var synth = new VehicleSoundSynth(Rate, 4, 3u)
            {
                Rpm = rpm,
                Load = load,
                SpeedKmh = kmh,
                Horn = horn,
            };
            for (int i = 0; i < Rate; i++)
            {
                synth.Next(); // let it settle on the targets
            }

            var data = new float[(int)(seconds * Rate)];
            for (int i = 0; i < data.Length; i++)
            {
                data[i] = synth.Next();
            }

            return data;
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

        // Strength of one frequency in a signal (Goertzel).
        static double Tone(float[] x, double hz)
        {
            double w = 2 * Math.PI * hz / Rate;
            double c = 2 * Math.Cos(w);
            double s0;
            double s1 = 0;
            double s2 = 0;
            foreach (float v in x)
            {
                s0 = v + c * s1 - s2;
                s2 = s1;
                s1 = s0;
            }
            return Math.Sqrt(Math.Max(0, s1 * s1 + s2 * s2 - c * s1 * s2)) / x.Length;
        }

        [Test]
        public void AnIdlingFourCylinderFiresTwicePerCrankTurn()
        {
            float[] idle = Render(900f, 0f, 0f, false, 4f); // 900 rpm: 30 firings a second
            Assert.Greater(Tone(idle, 30.0) + Tone(idle, 60.0), 6 * (Tone(idle, 41.0) + Tone(idle, 73.0)));
        }

        [Test]
        public void TheEngineNoteRisesWithEngineSpeed()
        {
            float[] fast = Render(3000f, 1f, 50f, false, 4f); // 100 firings a second
            Assert.Greater(Tone(fast, 100.0) + Tone(fast, 200.0), 4 * (Tone(fast, 30.0) + Tone(fast, 60.0)));
        }

        [Test]
        public void FullThrottleIsLouderThanIdle() =>
            Assert.Greater(Rms(Render(2500f, 1f, 30f, false)), 2.0 * Rms(Render(800f, 0f, 0f, false)));

        [Test]
        public void ItNeverClips() // sound effects stay under -3 dBFS (docs/standards/AUDIO.md)
        {
            foreach (
                float[] x in new[]
                {
                    Render(800f, 0f, 0f, true),
                    Render(3500f, 1f, 110f, true),
                    Render(1500f, 1f, 5f, false),
                    Render(2600f, 1f, 105f, false),
                }
            )
            {
                foreach (float v in x)
                {
                    Assert.Less(Math.Abs(v), 0.708f);
                }
            }
        }

        [Test]
        public void TheHornSoundsOnlyWhilePressed()
        {
            float[] quiet = Render(800f, 0f, 0f, false);
            float[] loud = Render(800f, 0f, 0f, true);
            Assert.Greater(Tone(loud, 415.0), 20 * Tone(quiet, 415.0));
            Assert.Greater(Tone(loud, 523.0), 20 * Tone(quiet, 523.0));
        }

        [Test]
        public void AStandingVehicleMakesNoRoadNoise()
        {
            var a = new VehicleSoundSynth(Rate, 4, 3u) { Rpm = 800f };
            var b = new VehicleSoundSynth(Rate, 4, 3u) { Rpm = 800f, SpeedKmh = 90f };
            double still = 0;
            double moving = 0;
            for (int i = 0; i < Rate * 2; i++)
            {
                float x = a.Next();
                float y = b.Next();
                if (i > Rate)
                {
                    still += x * x;
                    moving += y * y;
                }
            }
            Assert.Greater(moving, still * 1.5);
        }

        [Test]
        public void VolumeSlidersMapToDecibels()
        {
            Assert.AreEqual(0f, GameAudio.Decibels(1f), 0.01f);
            Assert.AreEqual(-80f, GameAudio.Decibels(0f), 0.01f);
            Assert.AreEqual(-12.04f, GameAudio.Decibels(0.5f), 0.05f);
        }
    }
}
