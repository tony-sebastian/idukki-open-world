using System;

namespace OpenWorld.Rules.Picture
{
    /// <summary>
    /// Keeps the pace on a level the player chose himself. A screen shows a picture only on its own beat: one that comes a little late waits for the next, and
    /// thirty a second are twenty at once (P-0115). So before the graphics chip runs out of time the picture is drawn with fewer points, and with all of them
    /// again when there is time to spare. What is drawn stays as the level says. Auto has steps of its own (<see cref="AutomaticLevel"/>).
    /// </summary>
    public sealed class SteadyPicture
    {
        /// <summary>The chip's time for a picture, in milliseconds: a little under the 33.3 of thirty a second.</summary>
        public const float Budget = 30f;

        /// <summary>Never fewer than this share of the lines: below it one sees it.</summary>
        public const float Least = 0.7f;

        const float Step = 0.05f; // each change makes the picture's memory anew: not in tiny steps
        const float LooksFor = 0.5f;
        const float Spare = 0.9f;
        const int GoodLooksToGoUp = 5;

        float _seconds;
        float _chip;
        int _pictures;
        int _good;

        /// <summary>The share of the level's own lines that is drawn, 1 for all.</summary>
        public float Sharpness { get; private set; } = 1f;

        /// <summary>A picture has been drawn. True when the sharpness has changed with it.</summary>
        /// <param name="chip">The milliseconds the graphics chip took; 0 where it does not tell.</param>
        /// <param name="counts">The world is there and no menu is open.</param>
        public bool Drawn(float seconds, float chip, bool counts)
        {
            if (!counts || chip <= 0f)
            {
                Forget();
                return false;
            }

            _seconds += seconds;
            _chip += chip;
            _pictures++;
            if (_seconds < LooksFor)
            {
                return false;
            }

            float took = _chip / _pictures;
            Forget();
            return Judge(took);
        }

        void Forget()
        {
            _seconds = 0f;
            _chip = 0f;
            _pictures = 0;
        }

        // The chip's time goes with the points, which are the square of the lines.
        bool Judge(float took)
        {
            if (took > Budget)
            {
                _good = 0;
                return GoTo(Math.Min(Sharpness - Step, Sharpness * MathF.Sqrt(Budget / took)), MathF.Floor);
            }

            float finer = (Sharpness + Step) / Sharpness;
            _good = took * finer * finer < Budget * Spare ? _good + 1 : 0;
            if (_good < GoodLooksToGoUp)
            {
                return false;
            }

            _good = 0;
            return GoTo(Sharpness + Step, MathF.Round);
        }

        bool GoTo(float wanted, Func<float, float> steps)
        {
            float now = Maths.Clamp(steps(wanted / Step + 0.01f) * Step, Least, 1f);
            bool changed = MathF.Abs(now - Sharpness) > Step * 0.5f;
            Sharpness = now;
            return changed;
        }
    }
}
