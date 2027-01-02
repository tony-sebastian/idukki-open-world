using System;
using System.Globalization;

namespace OpenWorld.Rules.Display
{
    /// <summary>
    /// A small window that floats over the game: it is slid about, pulled larger or smaller, and with one press filled and brought back. It never leaves the
    /// screen. Everything is told as shares of the screen's height, from the top left corner, so that it lies the same on a phone as on a computer.
    /// </summary>
    public sealed class FloatingWindow
    {
        public const float Smallest = 0.26f;
        public const float Bar = 0.06f; // the strip it is held by, above the picture
        public const float Foot = 0.045f; // the strip with the numbers, under the picture

        const float Margin = 0.01f;
        const float Usual = 0.36f;
        const float FromTheRight = 0.34f; // there a phone has its button for the menu, and the pictures a second are told

        static readonly float[] Steps = { 40f, 80f, 150f, 300f, 600f, 1200f, 2500f };

        int _step = 3;
        float _wide = 16f / 9f;
        float _before = Usual;

        /// <summary>From the left edge.</summary>
        public float Left { get; private set; } = float.MaxValue;

        /// <summary>From the upper edge.</summary>
        public float Top { get; private set; } = Margin;

        /// <summary>A side of the picture, which is a square.</summary>
        public float Size { get; private set; } = Usual;

        /// <summary>Metres from one side of the picture to the other.</summary>
        public float Across => Steps[_step];

        float Largest => Math.Min(1f - Bar - Foot, _wide) - 2f * Margin;

        /// <summary>The screen is so many times as wide as it is high.</summary>
        public void Fit(float wide)
        {
            _wide = wide;
            if (Left == float.MaxValue)
            {
                Left = wide - Size - FromTheRight;
            }

            Hold();
        }

        public void Move(float right, float down)
        {
            Left += right;
            Top += down;
            Hold();
        }

        /// <summary>Pulled at its lower right corner.</summary>
        public void Pull(float right, float down)
        {
            Size += Math.Max(right, down) > 0f ? Math.Max(right, down) : Math.Min(right, down);
            Hold();
        }

        /// <summary>As large as it goes, and with the next press as it was before.</summary>
        public void Fill()
        {
            bool full = Size >= Largest - Margin;
            if (!full)
            {
                _before = Size;
            }

            Size = full ? _before : Largest;
            Hold();
        }

        /// <summary>One step nearer to him (-1) or further off (1).</summary>
        public void Look(int further) => _step = Math.Clamp(_step + further, 0, Steps.Length - 1);

        /// <summary>Whether a place of the screen lies in it.</summary>
        public bool Holds(float right, float down) =>
            right >= Left && right <= Left + Size && down >= Top && down <= Top + Bar + Size + Foot;

        public string Write() => string.Join(" ", Number(Left), Number(Top), Number(Size), Number(_step));

        /// <summary>As it was kept, or as it is at first when that cannot be read.</summary>
        public static FloatingWindow Read(string kept)
        {
            var window = new FloatingWindow();
            string[] parts = kept.Split(' ');
            var numbers = new float[4];
            for (int i = 0; i < numbers.Length; i++)
            {
                if (
                    parts.Length != numbers.Length
                    || !float.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out numbers[i])
                )
                {
                    return window;
                }
            }

            window.Left = numbers[0];
            window.Top = numbers[1];
            window.Size = numbers[2];
            window._step = Math.Clamp((int)numbers[3], 0, Steps.Length - 1);
            return window;
        }

        static string Number(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);

        void Hold()
        {
            Size = Math.Clamp(Size, Smallest, Math.Max(Smallest, Largest));
            Left = Math.Clamp(Left, Margin, Math.Max(Margin, _wide - Size - Margin));
            Top = Math.Clamp(Top, Margin, Math.Max(Margin, 1f - Bar - Size - Foot - Margin));
        }
    }
}
