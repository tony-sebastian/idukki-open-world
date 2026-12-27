using System;

namespace Idukki.Audio
{
    /// <summary>One sound within a bird's call: a tone that slides from one pitch to another, pure like a whistle or rough like a caw.</summary>
    public struct BirdNote
    {
        public float Gap, Length;          // silence before it and how long it lasts, seconds
        public float FromHz, ToHz;         // where the pitch starts and ends
        public float Bend;                 // 0 = steady slide; above 0 the slide comes late in the note, below 0 early
        public float Level;                // 0..1 against the call's loudest note
        public float Harsh;                // 0 = clean whistle, 1 = a rasp with little pitch left
        public float TrillHz, TrillDepth;  // a wobble in the pitch (a purr, a rattle): rate, and depth as a fraction of the pitch
        public float Overtones;            // 0 = flute-like, 1 = nasal and reedy

        public BirdNote(float gap, float length, float fromHz, float toHz, float level = 1f, float harsh = 0f, float overtones = 0.15f, float bend = 0f, float trillHz = 0f, float trillDepth = 0f)
        { Gap = gap; Length = length; FromHz = fromHz; ToHz = toHz; Level = level; Harsh = harsh; Overtones = overtones; Bend = bend; TrillHz = trillHz; TrillDepth = trillDepth; }
    }

    /// <summary>
    /// A bird's call as a recipe: the notes of one phrase, how many times the phrase is repeated and how it changes as it repeats.
    /// The recipes are written from field-guide descriptions of each call (pitch range, rhythm, quality), not from recordings, and
    /// have been checked by measurement only: nobody has listened to them yet. See docs/standards/AUDIO.md.
    /// </summary>
    public sealed class BirdCall
    {
        public string Bird, Sounds;        // English name, and the call in words
        public BirdNote[] Phrase;
        public int RepeatsMin = 1, RepeatsMax = 1;
        public float RepeatGap = 0.3f;     // seconds between phrases
        public float Climb;                // pitch change per repeat, as a fraction (the koel climbs, the coucal sinks)
        public float Swell;                // loudness change per repeat, as a fraction
        public float Loudness = 0.6f;      // 0..1: a sunbird is faint, a peacock carries across a valley
        public float ReachMetres = 120f;   // how far away it can still be heard
        public float Commonness = 1f;      // how often it is chosen against the others
        public bool Soars;                 // a bird of the open sky: heard from above

        /// <summary>Lowest and highest pitch any note of the call touches, before climbing.</summary>
        public (float low, float high) PitchRange()
        {
            float low = float.MaxValue, high = 0f;
            foreach (BirdNote n in Phrase) { low = Math.Min(low, Math.Min(n.FromHz, n.ToHz)); high = Math.Max(high, Math.Max(n.FromHz, n.ToHz)); }
            return (low, high);
        }
    }

    /// <summary>The birds of the Idukki hills that can be heard, and the arithmetic that turns a recipe into sound. No Unity types.</summary>
    public static class BirdCalls
    {
        static BirdNote N(float gap, float length, float from, float to, float level = 1f, float harsh = 0f, float overtones = 0.15f, float bend = 0f, float trillHz = 0f, float trillDepth = 0f)
            => new BirdNote(gap, length, from, to, level, harsh, overtones, bend, trillHz, trillDepth);

        public static readonly BirdCall[] All =
        {
            new BirdCall { Bird = "Asian koel", Sounds = "ko-el, ko-el, each higher and more urgent than the last", Phrase = new[] { N(0f, 0.17f, 850f, 960f, 0.7f), N(0.03f, 0.36f, 1000f, 1520f, 1f, 0f, 0.2f, 0.6f) },
                RepeatsMin = 5, RepeatsMax = 8, RepeatGap = 0.34f, Climb = 0.035f, Swell = 0.07f, Loudness = 0.85f, ReachMetres = 260f, Commonness = 1.6f },
            new BirdCall { Bird = "White-cheeked barbet", Sounds = "ku-troo, ku-troo, on and on from the canopy", Phrase = new[] { N(0f, 0.09f, 1000f, 1060f, 0.8f), N(0.02f, 0.22f, 1150f, 1010f, 1f, 0.05f, 0.25f, 0f, 28f, 0.035f) },
                RepeatsMin = 8, RepeatsMax = 14, RepeatGap = 0.33f, Loudness = 0.75f, ReachMetres = 220f, Commonness = 2.0f },
            new BirdCall { Bird = "Coppersmith barbet", Sounds = "tuk... tuk... tuk, a hammer on metal, twice a second", Phrase = new[] { N(0f, 0.075f, 790f, 765f, 1f, 0f, 0.3f) },
                RepeatsMin = 12, RepeatsMax = 24, RepeatGap = 0.42f, Loudness = 0.6f, ReachMetres = 180f, Commonness = 1.2f },
            new BirdCall { Bird = "House crow", Sounds = "caw, caw, flat and nasal", Phrase = new[] { N(0f, 0.27f, 640f, 520f, 1f, 0.72f, 1f, 0.3f) },
                RepeatsMin = 2, RepeatsMax = 4, RepeatGap = 0.24f, Loudness = 0.8f, ReachMetres = 200f, Commonness = 2.2f },
            new BirdCall { Bird = "Large-billed crow", Sounds = "a deeper, hoarser kaaa", Phrase = new[] { N(0f, 0.46f, 500f, 400f, 1f, 0.7f, 1f, 0.4f) },
                RepeatsMin = 1, RepeatsMax = 3, RepeatGap = 0.42f, Loudness = 0.8f, ReachMetres = 220f, Commonness = 1.0f },
            new BirdCall { Bird = "Common myna", Sounds = "a jumble of squeaks, gurgles and whistles", Phrase = new[] { N(0f, 0.09f, 2400f, 3200f, 0.8f), N(0.05f, 0.12f, 1250f, 900f, 0.9f, 0.45f, 0.8f), N(0.04f, 0.2f, 2000f, 2650f, 1f, 0.05f, 0.3f), N(0.06f, 0.08f, 3000f, 2300f, 0.7f, 0.2f, 0.5f) },
                RepeatsMin = 2, RepeatsMax = 3, RepeatGap = 0.3f, Loudness = 0.65f, ReachMetres = 120f, Commonness = 1.8f },
            new BirdCall { Bird = "Red-whiskered bulbul", Sounds = "a cheerful pettigrew", Phrase = new[] { N(0f, 0.09f, 2600f, 3000f, 0.8f), N(0.03f, 0.07f, 3200f, 2800f, 0.9f), N(0.03f, 0.1f, 2500f, 3400f, 1f), N(0.02f, 0.14f, 3000f, 2300f, 0.9f) },
                RepeatsMin = 1, RepeatsMax = 2, RepeatGap = 0.7f, Loudness = 0.55f, ReachMetres = 110f, Commonness = 2.0f },
            new BirdCall { Bird = "Red-vented bulbul", Sounds = "be-care-ful, three bright notes", Phrase = new[] { N(0f, 0.1f, 2100f, 2500f, 0.8f), N(0.04f, 0.1f, 2800f, 2600f, 1f), N(0.04f, 0.16f, 2300f, 1900f, 0.9f) },
                RepeatsMin = 1, RepeatsMax = 3, RepeatGap = 0.6f, Loudness = 0.55f, ReachMetres = 110f, Commonness = 1.5f },
            new BirdCall { Bird = "Oriental magpie-robin", Sounds = "sliding whistles strung into a short song", Phrase = new[] { N(0f, 0.16f, 3000f, 4200f, 0.9f), N(0.05f, 0.12f, 4300f, 3300f, 1f), N(0.06f, 0.2f, 2700f, 3900f, 0.9f, 0f, 0.1f, 0.5f), N(0.05f, 0.1f, 4400f, 4000f, 0.8f), N(0.04f, 0.22f, 3600f, 2600f, 1f, 0f, 0.1f, -0.4f) },
                RepeatsMin = 2, RepeatsMax = 3, RepeatGap = 0.65f, Loudness = 0.6f, ReachMetres = 130f, Commonness = 1.6f },
            new BirdCall { Bird = "Malabar whistling thrush", Sounds = "a slow, wandering whistle like a person whistling to himself", Phrase = new[] { N(0f, 0.42f, 1900f, 2350f, 0.9f, 0f, 0.05f, 0.3f, 5.5f, 0.008f), N(0.08f, 0.3f, 2350f, 1750f, 1f, 0f, 0.05f), N(0.1f, 0.55f, 1700f, 2600f, 1f, 0f, 0.05f, 0.5f, 5.5f, 0.008f), N(0.06f, 0.35f, 2500f, 2050f, 0.9f, 0f, 0.05f), N(0.12f, 0.6f, 2100f, 1600f, 0.85f, 0f, 0.05f, -0.3f, 5f, 0.01f) },
                Loudness = 0.7f, ReachMetres = 200f, Commonness = 1.0f },
            new BirdCall { Bird = "Spotted dove", Sounds = "a soft, purring kroo-kruk-krukroo", Phrase = new[] { N(0f, 0.3f, 530f, 500f, 0.9f, 0.05f, 0.2f, 0f, 21f, 0.03f), N(0.1f, 0.12f, 560f, 540f, 0.8f, 0.05f, 0.2f), N(0.07f, 0.13f, 560f, 530f, 0.9f, 0.05f, 0.2f), N(0.05f, 0.34f, 540f, 470f, 1f, 0.05f, 0.2f, 0f, 21f, 0.03f) },
                RepeatsMin = 2, RepeatsMax = 3, RepeatGap = 1.3f, Loudness = 0.4f, ReachMetres = 90f, Commonness = 1.6f },
            new BirdCall { Bird = "Greater coucal", Sounds = "coop-coop-coop, deep and booming, running downhill", Phrase = new[] { N(0f, 0.17f, 430f, 365f, 1f, 0f, 0.3f) },
                RepeatsMin = 8, RepeatsMax = 14, RepeatGap = 0.27f, Climb = -0.014f, Loudness = 0.7f, ReachMetres = 240f, Commonness = 1.2f },
            new BirdCall { Bird = "Common tailorbird", Sounds = "towit-towit-towit, loud for so small a bird", Phrase = new[] { N(0f, 0.07f, 4200f, 5200f), N(0.015f, 0.06f, 5000f, 4000f, 0.9f) },
                RepeatsMin = 6, RepeatsMax = 12, RepeatGap = 0.16f, Loudness = 0.5f, ReachMetres = 90f, Commonness = 1.5f },
            new BirdCall { Bird = "Purple-rumped sunbird", Sounds = "a thin, high tsiswee-tsiswee", Phrase = new[] { N(0f, 0.05f, 6500f, 7200f, 0.8f), N(0.01f, 0.12f, 7000f, 5500f) },
                RepeatsMin = 3, RepeatsMax = 5, RepeatGap = 0.2f, Loudness = 0.32f, ReachMetres = 60f, Commonness = 1.3f },
            new BirdCall { Bird = "Rose-ringed parakeet", Sounds = "a shrill kee-ak, usually on the wing", Phrase = new[] { N(0f, 0.16f, 3000f, 3600f, 1f, 0.55f, 0.9f), N(0.02f, 0.12f, 3400f, 2600f, 0.9f, 0.6f, 0.9f) },
                RepeatsMin = 2, RepeatsMax = 4, RepeatGap = 0.18f, Loudness = 0.7f, ReachMetres = 170f, Commonness = 1.3f, Soars = true },
            new BirdCall { Bird = "White-throated kingfisher", Sounds = "a loud rattling laugh that runs down the scale", Phrase = new[] { N(0f, 1.1f, 3800f, 2600f, 1f, 0.2f, 0.6f, 0f, 22f, 0.12f) },
                Loudness = 0.75f, ReachMetres = 200f, Commonness = 1.0f },
            new BirdCall { Bird = "Indian cuckoo", Sounds = "four clear notes, bo-ko-ta-ko, the last two lower", Phrase = new[] { N(0f, 0.16f, 1250f, 1250f, 0.9f), N(0.09f, 0.16f, 1250f, 1250f, 1f), N(0.09f, 0.16f, 1050f, 1050f, 0.9f), N(0.09f, 0.18f, 950f, 940f, 0.85f) },
                RepeatsMin = 3, RepeatsMax = 5, RepeatGap = 0.9f, Loudness = 0.7f, ReachMetres = 260f, Commonness = 0.8f },
            new BirdCall { Bird = "Common hawk-cuckoo", Sounds = "pee-pee-ah, climbing to a frantic pitch: the brain-fever bird", Phrase = new[] { N(0f, 0.14f, 2200f, 2300f, 0.8f), N(0.05f, 0.14f, 2550f, 2650f, 0.9f), N(0.05f, 0.2f, 2950f, 3050f, 1f) },
                RepeatsMin = 5, RepeatsMax = 7, RepeatGap = 0.4f, Climb = 0.03f, Swell = 0.08f, Loudness = 0.75f, ReachMetres = 240f, Commonness = 0.7f },
            new BirdCall { Bird = "Jungle babbler", Sounds = "a harsh ke-ke-ke chatter, the whole party at once", Phrase = new[] { N(0f, 0.07f, 1900f, 1700f, 1f, 0.6f, 0.9f) },
                RepeatsMin = 8, RepeatsMax = 16, RepeatGap = 0.09f, Loudness = 0.6f, ReachMetres = 110f, Commonness = 1.4f },
            new BirdCall { Bird = "Black drongo", Sounds = "a metallic tee-hee", Phrase = new[] { N(0f, 0.12f, 2800f, 3300f, 1f, 0.1f, 0.8f), N(0.04f, 0.14f, 2400f, 2000f, 0.9f, 0.3f, 0.8f) },
                RepeatsMin = 2, RepeatsMax = 3, RepeatGap = 0.35f, Loudness = 0.6f, ReachMetres = 130f, Commonness = 1.2f },
            new BirdCall { Bird = "Red-wattled lapwing", Sounds = "did-he-do-it, sharp and insistent", Phrase = new[] { N(0f, 0.11f, 2200f, 2250f, 0.9f, 0.15f, 0.6f), N(0.03f, 0.11f, 2600f, 2650f, 1f, 0.15f, 0.6f), N(0.03f, 0.1f, 2400f, 2400f, 0.9f, 0.15f, 0.6f), N(0.03f, 0.14f, 2000f, 1850f, 1f, 0.15f, 0.6f) },
                RepeatsMin = 2, RepeatsMax = 3, RepeatGap = 0.35f, Loudness = 0.75f, ReachMetres = 220f, Commonness = 0.7f },
            new BirdCall { Bird = "Grey junglefowl", Sounds = "kuk-ka-kurruk-ka, a broken cock-crow from the forest edge", Phrase = new[] { N(0f, 0.09f, 1000f, 1100f, 0.8f, 0.45f, 0.9f), N(0.06f, 0.1f, 1250f, 1300f, 0.9f, 0.45f, 0.9f), N(0.05f, 0.24f, 1300f, 1050f, 1f, 0.45f, 0.9f, 0f, 30f, 0.05f), N(0.05f, 0.12f, 950f, 900f, 0.85f, 0.45f, 0.9f) },
                RepeatsMin = 1, RepeatsMax = 2, RepeatGap = 1.6f, Loudness = 0.75f, ReachMetres = 260f, Commonness = 0.6f },
            new BirdCall { Bird = "Indian peafowl", Sounds = "may-awe, a loud mewing wail", Phrase = new[] { N(0f, 0.3f, 650f, 1050f, 0.9f, 0.25f, 1f, 0.4f), N(0f, 0.6f, 1050f, 780f, 1f, 0.25f, 1f, -0.3f) },
                RepeatsMin = 2, RepeatsMax = 3, RepeatGap = 1.0f, Loudness = 0.9f, ReachMetres = 400f, Commonness = 0.5f },
            new BirdCall { Bird = "Malabar grey hornbill", Sounds = "a cackling kyah-kyah-kyah like mad laughter", Phrase = new[] { N(0f, 0.13f, 1500f, 1200f, 1f, 0.5f, 1f) },
                RepeatsMin = 6, RepeatsMax = 10, RepeatGap = 0.12f, Climb = 0.012f, Loudness = 0.8f, ReachMetres = 260f, Commonness = 0.7f },
            new BirdCall { Bird = "Brahminy kite", Sounds = "a thin, quavering mew from high overhead", Phrase = new[] { N(0f, 0.7f, 2300f, 1500f, 1f, 0.15f, 0.5f, 0.2f, 12f, 0.05f) },
                RepeatsMin = 1, RepeatsMax = 2, RepeatGap = 1.4f, Loudness = 0.55f, ReachMetres = 300f, Commonness = 0.7f, Soars = true },
            new BirdCall { Bird = "Crested serpent eagle", Sounds = "a ringing kluee-wip-wip as it circles above the valley", Phrase = new[] { N(0f, 0.5f, 2000f, 2650f, 1f, 0.05f, 0.4f, 0.5f), N(0.08f, 0.15f, 2600f, 2650f, 0.9f, 0.05f, 0.4f), N(0.07f, 0.15f, 2600f, 2650f, 0.9f, 0.05f, 0.4f) },
                RepeatsMin = 1, RepeatsMax = 2, RepeatGap = 1.8f, Loudness = 0.65f, ReachMetres = 400f, Commonness = 0.6f, Soars = true },
        };

        /// <summary>
        /// One performance of a call as samples between -1 and 1. No two are the same: the bird's own pitch, its timing and the number
        /// of repeats vary with <paramref name="seed"/>, as they do from one bird and one moment to the next.
        /// </summary>
        public static float[] Render(BirdCall call, int sampleRate, uint seed)
        {
            uint state = seed * 747796405u + 2891336453u;
            float Random() { state ^= state << 13; state ^= state >> 17; state ^= state << 5; return (state & 0xFFFFFF) / 16777216f; }
            float voice = 1f + (Random() - 0.5f) * 0.06f;                                   // this bird sings a little sharp or flat
            int repeats = call.RepeatsMin + (int)(Random() * (call.RepeatsMax - call.RepeatsMin + 0.999f));
            float total = 0.05f; foreach (BirdNote n in call.Phrase) total += n.Gap + n.Length; total = repeats * (total * 1.1f + call.RepeatGap * 1.15f) + 0.2f;
            var samples = new float[(int)(total * sampleRate)]; double phase = 0.0; int at = (int)(0.02f * sampleRate); float lowpass = 0f; float dt = 1f / sampleRate;
            for (int r = 0; r < repeats; r++)
            {
                float pitch = voice * (float)Math.Pow(1.0 + call.Climb, r), loud = Math.Min(1f, (float)Math.Pow(1.0 + call.Swell, r - (repeats - 1)));
                foreach (BirdNote n in call.Phrase)
                {
                    at += (int)(n.Gap * (0.94f + Random() * 0.12f) * sampleRate); int length = (int)(n.Length * (0.94f + Random() * 0.12f) * sampleRate);
                    float attack = Math.Min(0.012f, n.Length * 0.25f), release = Math.Min(0.06f, n.Length * 0.35f);
                    for (int i = 0; i < length && at + i < samples.Length; i++)
                    {
                        float t = i * dt, u = (float)i / length, shaped = n.Bend >= 0f ? (float)Math.Pow(u, 1.0 + 2.0 * n.Bend) : 1f - (float)Math.Pow(1.0 - u, 1.0 - 2.0 * n.Bend);
                        float hz = (n.FromHz + (n.ToHz - n.FromHz) * shaped) * pitch; if (n.TrillHz > 0f) hz *= 1f + n.TrillDepth * (float)Math.Sin(2.0 * Math.PI * n.TrillHz * t);
                        // A rasp: the pitch is shaken by noise, so the tone breaks up the way a crow's does.
                        float noise = Random() * 2f - 1f; lowpass += (noise - lowpass) * 0.25f;
                        phase += 2.0 * Math.PI * hz * (1f + n.Harsh * 0.35f * lowpass) * dt;
                        float tone = (float)Math.Sin(phase) + n.Overtones * (0.5f * (float)Math.Sin(2.0 * phase) + 0.3f * (float)Math.Sin(3.0 * phase) + 0.15f * (float)Math.Sin(4.0 * phase));
                        tone = tone * (1f - 0.45f * n.Harsh) + n.Harsh * 0.45f * lowpass * 2f;
                        float envelope = Math.Min(1f, t / attack) * Math.Min(1f, (n.Length - t) / release); if (envelope < 0f) envelope = 0f;
                        samples[at + i] += tone * envelope * envelope * n.Level * loud;
                    }
                    at += length;
                }
                at += (int)(call.RepeatGap * (0.9f + Random() * 0.25f) * sampleRate);
            }
            int end = Math.Min(samples.Length, at + (int)(0.05f * sampleRate)); float peak = 1e-6f; for (int i = 0; i < end; i++) peak = Math.Max(peak, Math.Abs(samples[i]));
            var result = new float[end]; float gain = 0.8f * call.Loudness / peak; for (int i = 0; i < end; i++) result[i] = samples[i] * gain;
            return result;
        }
    }
}
