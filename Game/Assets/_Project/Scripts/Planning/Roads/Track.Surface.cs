using UnityEngine;

namespace Idukki.Planning
{
    public sealed partial class Track
    {
        // ---- The ground.

        /// <summary>What the surface does at a place: how far above or below the track's own line, and what it is made of.</summary>
        public struct Bit
        {
            public float H;
            public float Mud;
            public float Rock;
            public float Gravel;
            public float Wet;
        }

        static float N(float x, float y) => Noise.At(x + 131.7f, y + 57.3f);

        static float Bell(float x) => Mathf.Exp(-x * x);

        Bit One(Kind what, float s, float u)
        {
            float wander = (N(s * 0.05f, 3f) - 0.5f) * 0.7f;
            float a = Mathf.Abs(u - wander) - 0.73f;
            float ruts = Bell(a / 0.24f);
            Bit b = BareEarth(s, u, ruts);
            switch (what)
            {
                case Kind.Ruts:
                {
                    b = Ruts(s, u, wander, a, ruts, b);
                    b.Mud = 0.55f * ruts * N(s * 0.2f, 7f);
                    b.Wet = b.Mud * 0.6f;
                    break;
                }
                case Kind.Mud:
                {
                    // Deep and slippery, but with long, soft edges along the way: a lip that a wheel cannot climb in mud would hold a jeep for good (the test
                    // drives every stretch from several lines).
                    b = Mud(s, u, a, b);
                    break;
                }
                case Kind.Rocks:
                case Kind.Ford:
                {
                    b = Rocks(what, s, u, b);
                    break;
                }
                case Kind.Ledges:
                {
                    b = Ledges(s, u, b);
                    b.Gravel = Mathf.Clamp01(0.8f - b.Rock);
                    break;
                }
                case Kind.Roots:
                {
                    b = Roots(s, u, ruts, b);
                    break;
                }
                case Kind.Holes:
                {
                    b = Holes(s, u, b);
                    break;
                }
                case Kind.Across:
                    b.H += u * 0.215f - 0.05f * ruts;
                    break;
                case Kind.Loose:
                    b.H += (N(s * 3.1f, u * 3.1f) - 0.5f) * 0.10f - 0.10f * ruts + (N(s * 0.45f, u * 0.9f) - 0.5f) * 0.16f;
                    b.Gravel = 1f;
                    break;
            }
            return b;
        }

        static Bit BareEarth(float s, float u, float ruts)
        {
            float fine = (N(s * 2.3f, u * 2.3f) - 0.5f) * 0.045f + (N(s * 0.7f, u * 0.7f) - 0.5f) * 0.09f;
            var b = new Bit
            {
                H = fine - 0.05f * ruts,
                Gravel = Mathf.Clamp01(N(s * 0.31f, u * 0.6f) * 2.2f - 0.85f) * 0.8f,
                Mud = Mathf.Clamp01(N(s * 0.12f + 60f, u * 0.4f) * 2.6f - 1.55f) * 0.7f,
            };
            b.Wet = b.Mud * 0.45f;
            return b;
        }

        static Bit Holes(float s, float u, Bit b)
        {
            float side = (float)System.Math.Tanh(u / 0.45f);
            float wave = Mathf.Sin(s * 2f * Mathf.PI / 5.4f);
            b.H += 0.19f * wave * side * Mathf.Clamp01((2.4f - Mathf.Abs(u)) * 1.2f) - 0.04f;
            b.Mud = Mathf.Clamp01(-wave * side) * 0.6f;
            b.Wet = b.Mud * 0.5f;
            return b;
        }

        static Bit Roots(float s, float u, float ruts, Bit b)
        {
            float h = 0f;
            int c = Mathf.FloorToInt(s / 1.15f);
            for (int i = -2; i <= 2; i++)
            {
                var r = new System.Random(unchecked((c + i) * 6151 ^ Seed));
                float at = (c + i + (float)r.NextDouble()) * 1.15f;
                float tilt = ((float)r.NextDouble() - 0.5f) * 1.3f;
                float tall = 0.05f + 0.10f * (float)r.NextDouble();
                float x = s - at - u * tilt - 0.12f * Mathf.Sin(u * 2.4f + i);
                h = Mathf.Max(h, tall * Bell(x / 0.17f));
            }
            b.H += h - 0.05f * ruts;
            b.Mud = 0.35f;
            b.Rock = 0f;
            return b;
        }

        Bit Ledges(float s, float u, Bit b)
        {
            const float Tread = 5.2f;
            float slant = s + u * 0.45f + (N(u * 0.8f, s * 0.07f) - 0.5f) * 1.5f;
            float k = slant / Tread;
            float f = k - Mathf.Floor(k);
            float up = Climbs(s) ? 1f : -1f;
            float saw = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.86f, 0.97f, up > 0f ? f : 1f - f)) - (up > 0f ? f : 1f - f);
            b.H += 0.27f * saw * 1f + 0.03f * N(s * 3f, u * 3f);
            b.Rock = Mathf.Clamp01(0.35f + 1.2f * Bell((f - 0.93f) / 0.12f) + (N(s * 0.5f, u * 0.5f) - 0.5f));
            return b;
        }

        static Bit Rocks(Kind what, float s, float u, Bit b)
        {
            float cell = what == Kind.Ford ? 0.62f : 0.95f;
            float high = 0f;
            int cs = Mathf.FloorToInt(s / cell);
            int cu = Mathf.FloorToInt(u / cell);
            for (int i = -1; i <= 1; i++)
            {
                for (int j = -1; j <= 1; j++)
                {
                    var r = new System.Random(unchecked((cs + i) * 7919 ^ (cu + j) * 104729 ^ Seed));
                    float ox = (cs + i + 0.2f + 0.6f * (float)r.NextDouble()) * cell;
                    float oy = (cu + j + 0.2f + 0.6f * (float)r.NextDouble()) * cell;
                    float size = cell * (0.28f + 0.30f * (float)r.NextDouble());
                    float top = size * (0.28f + 0.40f * (float)r.NextDouble());
                    float q = ((s - ox) * (s - ox) + (u - oy) * (u - oy)) / (size * size);
                    if (q < 1f)
                    {
                        high = Mathf.Max(high, top * Mathf.Pow(1f - q, 0.42f));
                    }
                }
            }

            b.H += high * (what == Kind.Ford ? 0.6f : 1f) - 0.05f;
            b.Rock = Mathf.Clamp01(high * 16f);
            b.Gravel = 1f - b.Rock;
            if (what == Kind.Ford)
            {
                b.Wet = 0.9f;
            }

            return b;
        }

        Bit Mud(float s, float u, float a, Bit b)
        {
            float r = Bell(a / 0.34f);
            float pool = 0f;
            b.H +=
                -(0.16f + 0.14f * N(s * 0.17f, 4f)) * r
                + 0.09f * Bell((Mathf.Abs(a) - 0.52f) / 0.18f)
                + (N(s * 0.8f, u * 1.4f + 9f) - 0.5f) * 0.09f;
            foreach (var (ps, pu, pr) in Pools)
            {
                float along = (s - ps) / (pr * 1.6f);
                float over = (u - pu) / pr;
                float d2 = along * along + over * over;
                if (d2 >= 5f)
                {
                    continue;
                }

                pool = Mathf.Max(pool, Mathf.Exp(-d2 * 0.9f));
                b.Wet += Mathf.Exp(-d2 * 0.5f);
            }
            b.H -= 0.24f * pool;
            b.Mud = Mathf.Clamp01(1.15f - Mathf.Max(0f, Mathf.Abs(u) - 1.6f));
            b.Gravel = 0f;
            b.Wet = Mathf.Clamp01(b.Wet + 0.55f * b.Mud);
            return b;
        }

        static Bit Ruts(float s, float u, float wander, float a, float ruts, Bit b)
        {
            float deep = 0.13f + 0.22f * N(s * 0.13f, u > wander ? 9f : 2f);
            b.H += -deep * ruts + 0.07f * Bell((Mathf.Abs(a) - 0.40f) / 0.16f);
            return b;
        }

        /// <summary>The edge of what wheels have worn: never a ruled line.</summary>
        public static float Ragged(float s, float u) =>
            Half - 0.75f + 1.25f * N(s * 0.19f, u > 0f ? 21f : 33f) + 0.35f * (N(s * 1.1f, u > 0f ? 5f : 13f) - 0.5f);

        /// <summary>Where grass and fallen leaves have the ground: the sides, and here and there the strip between the wheels.</summary>
        public static float Green(Kind what, float s, float u)
        {
            float edge = Mathf.InverseLerp(-0.45f, 0.55f, Mathf.Abs(u) - Ragged(s, u) + (N(s * 1.7f, u * 1.7f) - 0.5f) * 1.1f);
            float middle = what is Kind.Mud or Kind.Ford or Kind.Ledges
                ? 0f
                : Mathf.Clamp01(1f - Mathf.Abs(u - (N(s * 0.05f, 3f) - 0.5f) * 0.7f) / 0.36f)
                    * Mathf.Clamp01(N(s * 0.09f, 71f) * 3.2f - 1.2f)
                    * Mathf.Clamp01(N(s * 1.9f, u * 1.9f + 40f) * 2.4f - 0.5f);
            return Mathf.Clamp01(Mathf.Max(edge, middle));
        }

        /// <summary>The surface so far along and so far aside.</summary>
        public Bit Look(float s, float u)
        {
            const float Blend = 7f;
            var o = new Bit();
            float sum = 0f;
            foreach (Stretch t in Stretches)
            {
                float w = Mathf.Clamp01(Mathf.Min((s - t.From) / Blend, (t.To - s) / Blend) * 0.5f + 0.5f);
                if (w <= 0f)
                {
                    continue;
                }

                if (t.From <= 0f && s < t.From + 1f || t.To >= Length && s > t.To - 1f)
                {
                    w = 1f;
                }

                Bit b = One(t.What, s, u);
                o.H += b.H * w;
                o.Mud += b.Mud * w;
                o.Rock += b.Rock * w;
                o.Gravel += b.Gravel * w;
                o.Wet += b.Wet * w;
                sum += w;
            }
            if (sum > 0f)
            {
                o.H /= sum;
                o.Mud /= sum;
                o.Rock /= sum;
                o.Gravel /= sum;
                o.Wet /= sum;
            }
            float end = Mathf.Clamp01((Mathf.Min(s, Length - s) - 3.2f) / 5f);
            o.H *= end;
            return o;
        }

        /// <summary>Grip as a share of dry tarmac, how the ground holds a wheel back, and how wet it is.</summary>
        public (float grip, float soft, float wet) Holds(float s)
        {
            float g = 0f;
            float q = 0f;
            float m = 0f;
            float sum = 0f;
            foreach (Stretch t in Stretches)
            {
                float w = Mathf.Clamp01(Mathf.Min(s - t.From, t.To - s) * 0.5f + 0.5f);
                if (w <= 0f)
                {
                    continue;
                }

                (float a, float b, float c) = t.What switch
                {
                    Kind.Mud => (0.52f, 0.115f, 0.95f),
                    Kind.Ruts => (0.70f, 0.05f, 0.45f),
                    Kind.Rocks => (0.80f, 0.03f, 0.1f),
                    Kind.Ledges => (0.84f, 0.02f, 0.05f),
                    Kind.Roots => (0.68f, 0.04f, 0.35f),
                    Kind.Holes => (0.70f, 0.045f, 0.4f),
                    Kind.Loose => (0.64f, 0.05f, 0.05f),
                    Kind.Ford => (0.62f, 0.06f, 1f),
                    _ => (0.76f, 0.035f, 0.15f),
                };
                g += a * w;
                q += b * w;
                m += c * w;
                sum += w;
            }
            return sum > 0f ? (g / sum, q / sum, m / sum) : (0.76f, 0.035f, 0.15f);
        }
    }
}
