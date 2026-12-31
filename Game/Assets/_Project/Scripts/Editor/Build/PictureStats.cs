using UnityEngine;

namespace Idukki.Editor.Build
{
    /// <summary>
    /// Numbers that describe a picture well enough to tell "this is still the game" from "the render is broken", without minding that
    /// a tree moved: overall brightness, contrast, the share of missing-shader magenta and near-black pixels, and a coarse grid of
    /// brightness for comparing the layout of two pictures.
    /// </summary>
    public readonly struct PictureStats
    {
        public const int GridWidth = 16;
        public const int GridHeight = 9;
        public readonly float Brightness;
        public readonly float Contrast;
        public readonly float Magenta;
        public readonly float Black;
        public readonly float[] Grid;

        public PictureStats(Color32[] pixels, int width, int height)
        {
            double sum = 0;
            double sumSquares = 0;
            int magenta = 0;
            int black = 0;
            Grid = new float[GridWidth * GridHeight];
            var counts = new int[GridWidth * GridHeight];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Color32 c = pixels[y * width + x];
                    float l = (0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b) / 255f;
                    sum += l;
                    sumSquares += l * l;
                    if (c.r > 200 && c.b > 200 && c.g < 80)
                    {
                        magenta++;
                    }

                    if (l < 0.02f)
                    {
                        black++;
                    }

                    int cell =
                        Mathf.Min(GridHeight - 1, y * GridHeight / height) * GridWidth + Mathf.Min(GridWidth - 1, x * GridWidth / width);
                    Grid[cell] += l;
                    counts[cell]++;
                }
            }

            int n = Mathf.Max(1, width * height);
            Brightness = (float)(sum / n);
            Contrast = Mathf.Sqrt(Mathf.Max(0f, (float)(sumSquares / n) - Brightness * Brightness));
            Magenta = magenta / (float)n;
            Black = black / (float)n;
            for (int i = 0; i < Grid.Length; i++)
            {
                Grid[i] /= Mathf.Max(1, counts[i]);
            }
        }

        public PictureStats(Texture2D picture)
            : this(picture.GetPixels32(), picture.width, picture.height) { }

        /// <summary>How alike two pictures are laid out: 1 when light and dark fall in the same places, 0 when unrelated, negative when inverted.</summary>
        public static float LayoutMatch(PictureStats a, PictureStats b)
        {
            float ma = 0;
            float mb = 0;
            int n = a.Grid.Length;
            for (int i = 0; i < n; i++)
            {
                ma += a.Grid[i];
                mb += b.Grid[i];
            }
            ma /= n;
            mb /= n;
            float ab = 0;
            float aa = 0;
            float bb = 0;
            for (int i = 0; i < n; i++)
            {
                float da = a.Grid[i] - ma;
                float db = b.Grid[i] - mb;
                ab += da * db;
                aa += da * da;
                bb += db * db;
            }
            return aa < 1e-8f || bb < 1e-8f ? 0f : ab / Mathf.Sqrt(aa * bb);
        }

        /// <summary>Empty when the picture is a plausible view of the game; otherwise what is wrong with it.</summary>
        public string Fault()
        {
            if (Magenta > 0.002f)
            {
                return $"{Magenta:P1} of it is magenta: a shader is missing";
            }

            if (Contrast < 0.04f)
            {
                return $"it is nearly one flat colour (contrast {Contrast:0.000})";
            }

            if (Brightness < 0.08f)
            {
                return $"it is almost black (brightness {Brightness:0.00})";
            }

            if (Brightness > 0.80f)
            {
                return $"it is washed out (brightness {Brightness:0.00})";
            }

            if (Black > 0.45f)
            {
                return $"{Black:P0} of it is pure black";
            }

            return "";
        }

        /// <summary>Empty when this picture still looks like the approved one; otherwise how it differs.</summary>
        public string DifferenceFrom(PictureStats approved)
        {
            if (Mathf.Abs(Brightness - approved.Brightness) > 0.10f)
            {
                return $"brightness {Brightness:0.00}, approved {approved.Brightness:0.00}";
            }

            float match = LayoutMatch(this, approved);
            if (match < 0.55f)
            {
                return $"layout match {match:0.00} (1 is identical, below 0.55 is a different picture)";
            }

            return "";
        }
    }
}
