using System;
using System.Numerics;

namespace OpenWorld.Rules.World
{
    /// <summary>
    /// The light of each hour, by how high the sun stands in degrees: a gold morning, a white noon, dusk, and a night with a moon.
    /// Colours are red, green and blue from 0 to 1. The scene's own light is that of a forenoon ("noon" below): while the sun is high
    /// that is what one sees, and everything else is worked out from there.
    /// </summary>
    public static class HourLight
    {
        /// <summary>Below this the light is the moon's.</summary>
        public const float MoonBelow = -2.5f;

        /// <summary>
        /// The moon at its highest, as a share of the sun at noon. Far more than a real one: films light a night the same way, and the owner "couldn't see
        /// anything sometimes" with half of it (P-0117).
        /// </summary>
        public const float FullMoon = 0.38f;

        /// <summary>The colour of moonlight.</summary>
        public static readonly Vector3 Moonlight = new Vector3(0.60f, 0.72f, 1f);

        // The heights of the sun the rows below belong to. Where a table has one row fewer, its last row is the scene's own light.
        static readonly float[] Heights = { -18f, -9f, -4f, 0f, 4f, 10f, 20f, 35f };
        static readonly float[] SunShare = { 0f, 0f, 0f, .14f, .68f, .92f, 1f, 1f };

        static readonly Vector3[] SkyRows =
        {
            new Vector3(.180f, .225f, .345f),
            new Vector3(.195f, .235f, .355f),
            new Vector3(.225f, .245f, .370f),
            new Vector3(.32f, .32f, .43f),
            new Vector3(.48f, .46f, .52f),
            new Vector3(.60f, .59f, .62f),
            new Vector3(.80f, .80f, .82f),
        };

        static readonly Vector3[] HorizonRows =
        {
            new Vector3(.140f, .175f, .265f),
            new Vector3(.155f, .180f, .265f),
            new Vector3(.215f, .195f, .250f),
            new Vector3(.42f, .31f, .27f),
            new Vector3(.48f, .37f, .28f),
            new Vector3(.58f, .50f, .42f),
            new Vector3(.66f, .62f, .58f),
        };

        static readonly Vector3[] GroundRows =
        {
            new Vector3(.070f, .083f, .100f),
            new Vector3(.070f, .080f, .095f),
            new Vector3(.070f, .070f, .075f),
            new Vector3(.08f, .07f, .05f),
            new Vector3(.17f, .14f, .09f),
            new Vector3(.27f, .24f, .16f),
            new Vector3(.36f, .34f, .23f),
        };

        static readonly Vector3[] HazeRows =
        {
            new Vector3(.018f, .026f, .046f),
            new Vector3(.026f, .033f, .056f),
            new Vector3(.10f, .09f, .12f),
            new Vector3(.38f, .27f, .24f),
            new Vector3(.58f, .42f, .31f),
            new Vector3(.58f, .50f, .44f),
            new Vector3(.50f, .50f, .55f),
        };

        static readonly Vector3[] SunRows =
        {
            new Vector3(1f, .30f, .10f),
            new Vector3(1f, .30f, .10f),
            new Vector3(1f, .34f, .12f),
            new Vector3(1f, .42f, .16f),
            new Vector3(1f, .55f, .27f),
            new Vector3(1f, .70f, .43f),
            new Vector3(1f, .86f, .66f),
        };

        static readonly Vector3[] ZenithRows =
        {
            new Vector3(.0026f, .0042f, .011f),
            new Vector3(.0045f, .0075f, .020f),
            new Vector3(.021f, .036f, .095f),
            new Vector3(.060f, .10f, .25f),
            new Vector3(.085f, .145f, .35f),
            new Vector3(.095f, .17f, .42f),
            new Vector3(.10f, .19f, .47f),
            new Vector3(.10f, .19f, .48f),
        };

        static readonly Vector3[] LowRows =
        {
            new Vector3(.0075f, .010f, .020f),
            new Vector3(.020f, .024f, .040f),
            new Vector3(.15f, .12f, .16f),
            new Vector3(.46f, .33f, .31f),
            new Vector3(.58f, .47f, .40f),
            new Vector3(.56f, .53f, .52f),
            new Vector3(.50f, .55f, .64f),
            new Vector3(.45f, .52f, .66f),
        };

        static readonly Vector3[] GlowRows =
        {
            new Vector3(0f, 0f, 0f),
            new Vector3(.05f, .02f, .012f),
            new Vector3(.50f, .18f, .07f),
            new Vector3(1.25f, .48f, .15f),
            new Vector3(1.05f, .48f, .17f),
            new Vector3(.60f, .34f, .15f),
            new Vector3(.20f, .14f, .08f),
            new Vector3(0f, 0f, 0f),
        };

        /// <summary>The light from the sky overhead.</summary>
        public static Vector3 Sky(float sunHeight, Vector3 noon)
        {
            return Of(SkyRows, sunHeight, noon);
        }

        /// <summary>The light from the horizon.</summary>
        public static Vector3 Horizon(float sunHeight, Vector3 noon)
        {
            return Of(HorizonRows, sunHeight, noon);
        }

        /// <summary>The light thrown back up by the ground.</summary>
        public static Vector3 Ground(float sunHeight, Vector3 noon)
        {
            return Of(GroundRows, sunHeight, noon);
        }

        /// <summary>The colour of the haze.</summary>
        public static Vector3 Haze(float sunHeight, Vector3 noon)
        {
            return Of(HazeRows, sunHeight, noon);
        }

        /// <summary>The colour of the sun's own light: red when it is low.</summary>
        public static Vector3 SunColour(float sunHeight, Vector3 noon)
        {
            return Of(SunRows, sunHeight, noon);
        }

        /// <summary>What the sky itself shows overhead.</summary>
        public static Vector3 Zenith(float sunHeight)
        {
            return Of(ZenithRows, sunHeight, ZenithRows[^1]);
        }

        /// <summary>What the sky shows low down.</summary>
        public static Vector3 Low(float sunHeight)
        {
            return Of(LowRows, sunHeight, LowRows[^1]);
        }

        /// <summary>The glow round the sun when it is low.</summary>
        public static Vector3 Glow(float sunHeight)
        {
            return Of(GlowRows, sunHeight, GlowRows[^1]);
        }

        /// <summary>It is the moon that lights the land.</summary>
        public static bool ByMoon(float sunHeight)
        {
            return sunHeight < MoonBelow;
        }

        /// <summary>The share of its full strength the sun has.</summary>
        public static float SunStrength(float sunHeight)
        {
            return Maths.Clamp(Of(SunShare, sunHeight), 0f, 1f) * Maths.InverseLerp(-1.2f, 0.6f, sunHeight);
        }

        /// <summary>The strength of the moon's light, as a share of the sun's at noon; <paramref name="moonUp"/> is how high it stands (1 overhead).</summary>
        public static float MoonStrength(float sunHeight, float moonUp)
        {
            return FullMoon * Maths.SmoothStep(0f, 1f, Maths.InverseLerp(MoonBelow, -9f, sunHeight)) * Maths.Clamp(moonUp * 9f, 0f, 1f);
        }

        /// <summary>How many times thicker the air is than at noon: the hills breathe out in the morning.</summary>
        public static float MorningMist(float hour)
        {
            float morning = Maths.InverseLerp(4.5f, 6.2f, hour) * (1f - Maths.InverseLerp(7.2f, 9.2f, hour));
            return 1f + 1.5f * morning;
        }

        /// <summary>How bright a colour is to the eye.</summary>
        public static float Brightness(Vector3 colour)
        {
            return colour.X * 0.2126f + colour.Y * 0.7152f + colour.Z * 0.0722f;
        }

        /// <summary>How bright the sky is against the scene's own.</summary>
        public static float Level(Vector3 sky, Vector3 noonSky)
        {
            return Brightness(sky) / MathF.Max(0.01f, Brightness(noonSky));
        }

        /// <summary>How much the lamps are wanted: 0 by day, 1 at night. Dark cloud (0 to 1) brings them on early.</summary>
        public static float Dark(float sunHeight, float cloudDark)
        {
            return MathF.Max(Maths.InverseLerp(3f, -4f, sunHeight), Maths.InverseLerp(0.5f, 0.9f, cloudDark) * 0.55f);
        }

        /// <summary>How much of the sky is the photograph of a forenoon: all of it while the sun is high.</summary>
        public static float Photograph(float sunHeight)
        {
            return Maths.InverseLerp(26f, 36f, sunHeight);
        }

        /// <summary>How much the stars are out.</summary>
        public static float Stars(float sunHeight)
        {
            return Maths.InverseLerp(-7f, -15f, sunHeight);
        }

        /// <summary>How much the moon shows in the sky.</summary>
        public static float MoonShows(float sunHeight)
        {
            return Maths.InverseLerp(1f, -7f, sunHeight);
        }

        /// <summary>How bright the painted sky is, 0 to 1.</summary>
        public static float SkyBrightness(float sunHeight)
        {
            return Maths.Clamp(Brightness(Of(SkyRows, sunHeight, new Vector3(.9f, .92f, .95f))) / 0.92f, 0f, 1f);
        }

        /// <summary>
        /// The light that falls on clouds and far hills: the sun's colour, fading as it sets, and a little of the moon's after. The
        /// fourth number is how strong it is.
        /// </summary>
        public static Vector4 Lit(float sunHeight)
        {
            float sun = Maths.InverseLerp(-7f, 4f, sunHeight);
            float moon = sunHeight < -5f ? 0.035f * Maths.InverseLerp(-5f, -10f, sunHeight) : 0f;
            Vector3 colour = Of(SunRows, sunHeight, new Vector3(1f, .97f, .90f)) * sun + Moonlight * moon;
            return new Vector4(colour, sun + moon);
        }

        /// <summary>
        /// The sun goes behind the hills before it sets. How much of it reaches him, given the height of the ridge in its way in
        /// degrees; a little always stays, because farther slopes still have it.
        /// </summary>
        public static float Reaches(float sunHeight, float ridge)
        {
            if (ByMoon(sunHeight))
            {
                return 1f;
            }

            return Maths.Lerp(0.38f, 1f, Maths.InverseLerp(-1.2f, 1.2f, sunHeight - ridge));
        }

        /// <summary>How far the stars have turned, in degrees, by the hours gone since the game began at 9.6.</summary>
        public static float StarsTurned(double hoursGone)
        {
            return (float)((hoursGone - 9.6) * 3.5 % 360.0);
        }

        static Vector3 Row(Vector3[] table, int i, Vector3 noon)
        {
            return i < table.Length ? table[i] : noon;
        }

        static Vector3 Of(Vector3[] table, float sunHeight, Vector3 noon)
        {
            if (sunHeight <= Heights[0])
            {
                return Row(table, 0, noon);
            }

            for (int i = 1; i < Heights.Length; i++)
            {
                if (sunHeight >= Heights[i])
                {
                    continue;
                }

                float share = Maths.SmoothStep(0f, 1f, Maths.InverseLerp(Heights[i - 1], Heights[i], sunHeight));
                return Vector3.Lerp(Row(table, i - 1, noon), Row(table, i, noon), share);
            }
            return Row(table, Heights.Length - 1, noon);
        }

        static float Of(float[] table, float sunHeight)
        {
            if (sunHeight <= Heights[0])
            {
                return table[0];
            }

            for (int i = 1; i < Heights.Length; i++)
            {
                if (sunHeight >= Heights[i])
                {
                    continue;
                }

                return Maths.Lerp(table[i - 1], table[i], Maths.InverseLerp(Heights[i - 1], Heights[i], sunHeight));
            }
            return table[^1];
        }
    }
}
