using System;

namespace OpenWorld.Rules.Vehicles
{
    /// <summary>
    /// How bodywork gives way where it is struck: most in the middle, crumpled rather than smooth, and never deeper than metal goes.
    /// </summary>
    public readonly struct Dent
    {
        /// <summary>No place is ever pushed further in than so many metres.</summary>
        public const float Deepest = 0.32f;

        /// <summary>The blows, from all sides, a vehicle's own explosion gives its bodywork.</summary>
        public const int OfAnExplosion = 7;

        /// <summary>How hard each of them is, as a change of speed.</summary>
        public const float BlowOfAnExplosion = 9f;

        const float ReachOfAKnock = 0.62f;
        const float TakenWithoutADent = 1.2f;
        const float DepthForEachMetreASecond = 0.040f;

        /// <summary>A blow that changed the vehicle's speed by so many metres a second.</summary>
        public Dent(float changeOfSpeed)
        {
            Reach = ReachOfAKnock * Maths.Lerp(0.55f, 1.5f, Maths.Clamp(changeOfSpeed / 14f, 0f, 1f));
            Depth = Math.Clamp((changeOfSpeed - TakenWithoutADent) * DepthForEachMetreASecond, 0f, Deepest);
        }

        /// <summary>How far round the place the metal moves, in metres.</summary>
        public float Reach { get; }

        /// <summary>How deep it goes in the middle, in metres.</summary>
        public float Depth { get; }

        /// <summary>How far the metal goes in so far from the middle. <paramref name="noise"/> between 0 and 1 makes it crumple.</summary>
        public float At(float metresFromTheMiddle, float noise)
        {
            if (metresFromTheMiddle >= Reach)
            {
                return 0f;
            }

            float near = 1f - metresFromTheMiddle / Reach;
            near *= near * (3f - 2f * near);
            return Depth * near * (0.65f + 0.7f * noise);
        }
    }

    /// <summary>How a crash sounds, and how far off it is heard.</summary>
    public readonly struct CrashSound
    {
        public CrashSound(float changeOfSpeed)
        {
            Name =
                changeOfSpeed > 7f ? "Crash_Hard"
                : changeOfSpeed > 3f ? "Crash"
                : "Knock";
            Loudness = Maths.Clamp(0.25f + changeOfSpeed / 10f, 0f, 1f);
            Near = Maths.Lerp(4f, 14f, Maths.Clamp(changeOfSpeed / 12f, 0f, 1f));
        }

        public string Name { get; }

        public float Loudness { get; }

        /// <summary>Within so many metres it is heard at full loudness.</summary>
        public float Near { get; }

        /// <summary>The splinters that fly.</summary>
        public static int Shards(float changeOfSpeed) => Math.Clamp((int)(changeOfSpeed * 3f), 4, 40);
    }

    /// <summary>
    /// What is seen of a vehicle's state: by its health a thin grey wisp of smoke, then thick and dark; flames once it burns.
    /// </summary>
    public readonly struct SmokeAndFlames
    {
        public SmokeAndFlames(Condition state)
        {
            float bad = state.Wrecked ? 0.7f : Maths.Clamp(1f - state.Health / Condition.Smokes, 0f, 1f);
            Smokes = state.Health < Condition.Smokes;
            Smoke = Smokes ? Maths.Lerp(5f, 20f, bad) : 0f;
            Grey = Maths.Lerp(0.72f, 0.07f, bad);
            Thick = Maths.Lerp(0.28f, 0.75f, bad);
            Burns = state.OnFire || state.Wrecked;
            Flames =
                state.OnFire ? 16f
                : state.StillBurning ? 9f
                : 0f;
        }

        public bool Smokes { get; }

        /// <summary>Puffs a second.</summary>
        public float Smoke { get; }

        /// <summary>1 white, 0 black.</summary>
        public float Grey { get; }

        /// <summary>1: nothing is seen through it.</summary>
        public float Thick { get; }

        public bool Burns { get; }

        /// <summary>Flames a second.</summary>
        public float Flames { get; }

        /// <summary>The light a fire throws. <paramref name="noise"/> wanders between 0 and 1.</summary>
        public static float Glow(float noise) => 5f * Maths.Lerp(0.6f, 1.25f, noise);
    }
}
