using System;

namespace OpenWorld.Rules.Picture
{
    /// <summary>How edges are smoothed.</summary>
    public enum Smoothing
    {
        /// <summary>Two points of the picture in each: nearly free on a phone, whose chip keeps them in its own small memory.</summary>
        Two = 2,

        /// <summary>Four of them.</summary>
        Four = 4,

        /// <summary>Over time, from the pictures before: calm leaves, but the whole picture is read and written again. For computers.</summary>
        OverTime = 100,
    }

    /// <summary>
    /// What a graphics level draws, and how. Six levels, extra low to extreme, for computers and five others, to ultra, for phones: a phone's chip has
    /// a tenth of the memory traffic of a graphics card, so the same name means less of what is far and fine there, not another game.
    /// </summary>
    public sealed class PictureLevel
    {
        static readonly PictureLevel[] s_computer =
        {
            // For chips built into the processor: the owner's laptop (Intel UHD) took 50 to 68 ms for a picture of it, shadows alone 20 (P-0112).
            new PictureLevel
            {
                Shadows = 20f,
                Cascades = 2,
                ShadowPoints = 1024,
                Grass = 0f,
                GrassShare = 0f,
                Trees = 900f,
                TreesOneByOne = 60f,
                TreesBlend = 300f,
                Detail = 0.25f,
                ShapeError = 4f,
                Scale = 0.5f,
                Most = 600,
                GroundError = 20f,
                Light = true,
                Care = 1,
                Sharpen = 0.3f,
                Glow = 0,
            },
            new PictureLevel
            {
                Shadows = 60f,
                Cascades = 2,
                Grass = 42f,
                GrassShare = 0.4f,
                Trees = 2200f,
                TreesOneByOne = 130f,
                Detail = 0.65f,
                Scale = 0.8f,
                Most = 900,
                GroundError = 10f,
                Light = true,
                Care = 1,
                Sharpen = 0.3f,
            },
            new PictureLevel
            {
                Shadows = 130f,
                Cascades = 3,
                Grass = 75f,
                GrassShare = 0.6f,
                Trees = 3800f,
                TreesOneByOne = 170f,
                Detail = 1f,
                Scale = 1f,
                Most = 1080,
                GroundError = 6f,
                Care = 2,
                Sharpen = 0.35f,
                Mirror = 0.30f,
                Rings = true,
                AirLight = 8,
                WetRoads = 1,
            },
            new PictureLevel
            {
                Shadows = 220f,
                Cascades = 4,
                Grass = 120f,
                GrassShare = 0.85f,
                Trees = 5000f,
                TreesOneByOne = 230f,
                Detail = 1.4f,
                Scale = 1f,
                Most = 1260,
                GroundError = 4f,
                Care = 3,
                Sharpen = 0.35f,
                Mirror = 0.45f,
                Rings = true,
                AirLight = 12,
                Blur = 0.25f,
                WetRoads = 2,
            },
            new PictureLevel
            {
                Shadows = 320f,
                Cascades = 4,
                Grass = 170f,
                GrassShare = 1f,
                Trees = 7000f,
                TreesOneByOne = 330f,
                Detail = 2f,
                Scale = 1f,
                Most = 1440,
                GroundError = 3f,
                Care = 4,
                Sharpen = 0.35f,
                Mirror = 0.60f,
                Rings = true,
                AirLight = 16,
                Blur = 0.3f,
                WetRoads = 2,
            },
            // For cards far beyond what Ultra asks (the owner, 2027-01-01: "will it have more graphics when it's run on a 5090?").
            new PictureLevel
            {
                Shadows = 520f,
                Cascades = 4,
                ShadowPoints = 8192,
                Grass = 280f,
                GrassShare = 1f,
                Trees = 9500f,
                TreesOneByOne = 620f,
                TreesBlend = 1800f,
                Detail = 3.2f,
                ShapeError = 0.5f,
                Finest = 1600,
                GroundError = 2f,
                Care = 4,
                Sharpen = 0.3f,
                Mirror = 0.85f,
                MirrorSees = 3500f,
                MirrorSteps = 20,
                Rings = true,
                AirLight = 24,
                Blur = 0.3f,
                WetRoads = 2,
            },
        };

        static readonly PictureLevel[] s_phone =
        {
            Phone(
                new PictureLevel
                {
                    Shadows = 18f,
                    Cascades = 2,
                    Grass = 0f,
                    GrassShare = 0f,
                    Trees = 600f,
                    TreesOneByOne = 60f,
                    Detail = 0.22f,
                    Lines = 540,
                    GroundError = 20f,
                }
            ),
            Phone(
                new PictureLevel
                {
                    Shadows = 28f,
                    Cascades = 2,
                    Grass = 24f,
                    GrassShare = 0.3f,
                    Trees = 900f,
                    TreesOneByOne = 70f,
                    Detail = 0.30f,
                    Lines = 630,
                    GroundError = 14f,
                }
            ),
            Phone(
                new PictureLevel
                {
                    Shadows = 42f,
                    Cascades = 2,
                    Grass = 34f,
                    GrassShare = 0.4f,
                    Trees = 1500f,
                    TreesOneByOne = 80f,
                    Detail = 0.42f,
                    Lines = 720,
                    Rings = true,
                    GroundError = 11f,
                }
            ),
            Phone(
                new PictureLevel
                {
                    Shadows = 65f,
                    Cascades = 2,
                    Grass = 48f,
                    GrassShare = 0.45f,
                    Trees = 2500f,
                    TreesOneByOne = 110f,
                    Detail = 0.52f,
                    Lines = 810,
                    Rings = true,
                    GroundError = 8f,
                    Mirror = 0.25f,
                }
            ),
            Phone(
                new PictureLevel
                {
                    Shadows = 110f,
                    Cascades = 2,
                    Grass = 72f,
                    GrassShare = 0.55f,
                    Trees = 4000f,
                    TreesOneByOne = 160f,
                    Detail = 0.9f,
                    Lines = 1080,
                    Rings = true,
                    GroundError = 6f,
                    Mirror = 0.35f,
                }
            ),
        };

        const float WidestGrass = 1.5f; // wider than that a clump looks squashed
        const float Shutter = 1f / 60f; // of this time Blur is the share

        PictureLevel() { }

        /// <summary>How far shadows are drawn, in metres, and in how many steps of sharpness.</summary>
        public float Shadows { get; private set; }

        public int Cascades { get; private set; }

        /// <summary>Points along one side of the picture the shadows are taken from: a small one is enough for a phone's short shadows.</summary>
        public int ShadowPoints { get; private set; } = 4096;

        /// <summary>How far grass is drawn, in metres, and how much of it.</summary>
        public float Grass { get; private set; }

        public float GrassShare { get; private set; }

        /// <summary>How much wider the clumps grow where there are fewer of them, so that they cover as much ground as all of them would.</summary>
        public float GrassWider => GrassShare > 0f ? Math.Min(WidestGrass, 1f / MathF.Sqrt(GrassShare)) - 1f : 0f;

        /// <summary>How far trees are drawn, in metres.</summary>
        public float Trees { get; private set; }

        /// <summary>
        /// How far each tree is drawn for itself, in metres; beyond that it is a card in a stretch of far forest (World/FarForest). Going through the trees one
        /// by one took the owner's phone 38 of the 60 milliseconds of a picture (P-0074). At least as far as shadows are: a card throws none.
        /// </summary>
        public float TreesOneByOne { get; private set; }

        /// <summary>How far off a tree's card still goes softly from one of its pictures to the next, in metres: three pictures read instead of one.</summary>
        public float TreesBlend { get; private set; } = 900f;

        /// <summary>How long things keep their fine shape as they go further off; 1 is as they were made.</summary>
        public float Detail { get; private set; }

        /// <summary>By how many points of the picture people and vehicles may be off before a finer shape of them is drawn.</summary>
        public float ShapeError { get; private set; } = 1f;

        /// <summary>By how many points of the picture the ground may be off.</summary>
        public float GroundError { get; private set; }

        /// <summary>The light renderer, without the soft dark in corners.</summary>
        public bool Light { get; private set; }

        public Smoothing Edges { get; private set; } = Smoothing.OverTime;

        /// <summary>How much care the smoothing over time takes, 1 to 4, and how much it sharpens after.</summary>
        public int Care { get; private set; }

        public float Sharpen { get; private set; }

        /// <summary>The soft glow round what is very bright: not at all, made quickly at a quarter of the size, or with care.</summary>
        public int Glow { get; private set; } = 2;

        /// <summary>1: a tree goes over from shape to shape in one step; 0: in scattered points, to be smoothed over time (P-0066).</summary>
        public float SwapsAtOnce { get; private set; }

        /// <summary>How sharp the mirror on the water is, as a share of the picture; 0: the sky alone is mirrored.</summary>
        public float Mirror { get; private set; }

        /// <summary>How far that mirror sees, in metres: it draws the world a second time.</summary>
        public float MirrorSees { get; private set; } = 1800f;

        /// <summary>
        /// By how many steps a ray from a brook looks for what stands round it in the picture that is there already (Art/Shaders/IdukkiMirror.hlsl); 0: the
        /// sky alone is mirrored.
        /// </summary>
        public int MirrorSteps { get; private set; } = 12;

        /// <summary>What a wet road mirrors of what stands by it: 0 the sky alone, 1 roughly, 2 with care.</summary>
        public int WetRoads { get; private set; }

        /// <summary>Whether rings run over the water from what stirs it (Rendering/WaterRings).</summary>
        public bool Rings { get; private set; }

        /// <summary>At how many places along each look the light in the air is asked for (World/SunInTheAir); 0: not drawn.</summary>
        public int AirLight { get; private set; }

        /// <summary>How much of a picture's time what moves is blurred over, 0 to 1; 0: not at all.</summary>
        public float Blur { get; private set; }

        /// <summary>Most pictures a second.</summary>
        public int Rate { get; private set; } = 120;

        /// <summary>A screen with fewer lines than this is drawn finer than it is and brought down to it: hair, leaves and wires get calm.</summary>
        int Finest { get; set; }

        float Scale { get; set; } = 1f;

        /// <summary>The most lines a computer's level draws: on a small, very fine screen more cost much and show little (P-0113).</summary>
        int Most { get; set; }

        int Lines { get; set; }

        /// <summary>
        /// How much of this picture's time is blurred over. A shutter is open for a time of its own: when pictures come slowly they are not blurred more.
        /// </summary>
        /// <param name="seconds">How long this picture took.</param>
        public float BlurOver(float seconds) => Blur * Math.Min(1f, Shutter / Math.Max(seconds, 1e-4f));

        /// <summary>How many levels there are to choose from.</summary>
        public static int Count(bool phone) => phone ? s_phone.Length : s_computer.Length;

        public static bool Exists(int level, bool phone) => level >= 0 && level < Count(phone);

        public static PictureLevel Of(int level, bool phone)
        {
            PictureLevel[] all = phone ? s_phone : s_computer;
            return all[Math.Clamp(level, 0, all.Length - 1)];
        }

        /// <summary>
        /// On the way from one level to another: how far and how finely things are drawn goes over little by little; what is there or not, or is made in
        /// another way, stays as it was until the end.
        /// </summary>
        public static PictureLevel Between(PictureLevel from, PictureLevel to, float t)
        {
            if (t >= 1f)
            {
                return to;
            }

            var now = (PictureLevel)from.MemberwiseClone();
            now.Shadows = Maths.Lerp(from.Shadows, to.Shadows, t);
            now.Grass = Maths.Lerp(from.Grass, to.Grass, t);
            now.Trees = Maths.Lerp(from.Trees, to.Trees, t);
            now.TreesOneByOne = Maths.Lerp(from.TreesOneByOne, to.TreesOneByOne, t);
            now.Detail = Maths.Lerp(from.Detail, to.Detail, t);
            now.ShapeError = Maths.Lerp(from.ShapeError, to.ShapeError, t);
            now.GroundError = Maths.Lerp(from.GroundError, to.GroundError, t);
            return now;
        }

        /// <summary>The world is drawn at this share of the screen's points. A phone's screen has far more of them than its size can show.</summary>
        public float ScaleOn(int linesOfTheScreen)
        {
            if (Lines == 0)
            {
                return Finest > 0
                    ? Maths.Clamp(Finest / (float)Math.Max(1, linesOfTheScreen), 1f, 1.5f)
                    : Math.Min(Scale, Most / (float)Math.Max(1, linesOfTheScreen));
            }

            return Maths.Clamp(Lines / (float)Math.Max(1, linesOfTheScreen), 0.4f, 1f);
        }

        static PictureLevel Phone(PictureLevel level)
        {
            level.Light = true;
            level.Edges = level.Lines >= 810 ? Smoothing.Four : Smoothing.Two;
            level.Rate = 60;
            level.ShadowPoints = level.Shadows <= 30f ? 1024 : 2048;
            level.TreesBlend = 300f;
            level.ShapeError = level.Lines >= 810 ? 3f : 5f;
            level.MirrorSees = 450f;
            level.MirrorSteps =
                level.Lines >= 810 ? 8
                : level.Lines >= 720 ? 6
                : 0;
            level.SwapsAtOnce = 1f;
            level.Glow = level.Lines >= 720 ? 1 : 0;
            return level;
        }
    }
}
