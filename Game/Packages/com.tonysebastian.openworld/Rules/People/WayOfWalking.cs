using System;
using OpenWorld.Rules.Body;

namespace OpenWorld.Rules.People
{
    /// <summary>
    /// How one person walks, as against the next: his own steps, the swing of each arm, how he carries himself and sets his feet. Drawn once for him, from
    /// what has been measured of grown people walking (docs/ANIMATION.md, "Walking and standing"); the walk itself is the same captured one for all.
    /// </summary>
    public readonly struct WayOfWalking
    {
        const float StepsDiffer = 0.083f; // steps a minute: 110, give or take 9
        const float SpeedDiffers = 0.13f; // less than measured (0.19): nobody of the village hurries on the road
        const float LeftSwing = 0.72f; // 33 degrees on average and the right arm 29, right-handed or not; he of the captured walk swings 46
        const float RightSwing = 0.62f;
        const float SwingDiffers = 0.25f;
        const float ToesDiffer = 5.6f; // degrees
        const float LeansDiffer = 2.2f;
        const float HeadDiffers = 4f;
        const float OldBend = 8f;
        const float OldSpeed = 0.84f;
        const float OldSwing = 0.75f;
        const float OldHead = 5f; // he lifts his head again over the bent back
        const float AtMost = 2f; // times the usual difference: nobody is a caricature

        WayOfWalking(Draw draw, bool old)
        {
            Steps = 1f + draw.Next() * StepsDiffer;
            Speed = (1f + draw.Next() * SpeedDiffers) * (old ? OldSpeed : 1f);
            float swing = old ? OldSwing : 1f;
            LeftArm = Math.Max(0.25f, (LeftSwing + draw.Next() * SwingDiffers) * swing);
            RightArm = Math.Max(0.25f, (RightSwing + draw.Next() * SwingDiffers) * swing);
            ToesOut = draw.Next() * ToesDiffer;
            Lean = draw.Next() * LeansDiffer + (old ? OldBend : 0f);
            Head = draw.Next() * HeadDiffers - (old ? OldHead : 0f);
        }

        /// <summary>How many steps he takes beside others of his speed: 1.1 is a tenth more, and each as much shorter.</summary>
        public float Steps { get; }

        /// <summary>How fast he goes of his own accord, beside the usual.</summary>
        public float Speed { get; }

        /// <summary>How far his arms swing beside the captured walk.</summary>
        public float LeftArm { get; }

        public float RightArm { get; }

        /// <summary>Degrees his feet point further out than the captured ones.</summary>
        public float ToesOut { get; }

        /// <summary>Degrees he bends forward, or back.</summary>
        public float Lean { get; }

        /// <summary>Degrees he looks further down.</summary>
        public float Head { get; }

        public static WayOfWalking Of(int seed, bool old) => new WayOfWalking(new Draw(seed), old);

        /// <summary>
        /// The captured walk he is shown in, and how fast it is played. Somebody small goes as fast as the tall one beside him with more and shorter steps.
        /// </summary>
        /// <param name="speed">How fast he goes, in metres a second.</param>
        /// <param name="size">How long his legs are beside those the movements are measured on.</param>
        public (float Clip, float Rate) Legs(float speed, float walk, float run, float size)
        {
            return StepsAtSpeed.For(speed, walk, run, size, Steps / MathF.Sqrt(size));
        }

        // Numbers about nought as they come in nature: most near it, few far off. The same seed gives the same ones.
        sealed class Draw
        {
            uint _state;

            public Draw(int seed) => _state = ((uint)seed * 2654435761u) ^ 0x9E3779B9u;

            public float Next()
            {
                float sum = Share() + Share() + Share() + Share() - 2f;
                return Maths.Clamp(sum * 1.732f, -AtMost, AtMost);
            }

            float Share()
            {
                _state = (_state * 747796405u) + 2891336453u;
                uint word = ((_state >> (int)((_state >> 28) + 4u)) ^ _state) * 277803737u;
                return ((word >> 22) ^ word) / 4294967296f;
            }
        }
    }
}
