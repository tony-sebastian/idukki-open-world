using System.Collections.Generic;
using System.Linq;

namespace Idukki.Rules.Diagnostics
{
    /// <summary>What one picture costs: what is drawn, and the milliseconds the whole and the graphics chip alone take for it.</summary>
    public readonly struct PictureCost
    {
        public PictureCost(long triangles, long draws, float frame, float chip)
        {
            Triangles = triangles;
            Draws = draws;
            Frame = frame;
            Chip = chip;
        }

        public long Triangles { get; }

        public long Draws { get; }

        public float Frame { get; }

        public float Chip { get; }

        /// <summary>Worth a line in the table.</summary>
        public bool Matters => Triangles > 5000 || Draws > 8 || Frame > 0.3f || Chip > 0.3f;

        /// <summary>What holds the pictures up: the graphics chip when it is at work nearly all the time, else the processor.</summary>
        public string Limit
        {
            get
            {
                if (Chip <= 0f) return "the chip's time is not known here";
                return Chip > Frame * 0.85f ? "the graphics chip is the limit" : "the processor is the limit, or nothing is";
            }
        }

        /// <summary>The one in the middle: a single hitch does not move it. 0 when nothing was measured.</summary>
        public static float Middle(IEnumerable<float> all)
        {
            List<float> sorted = all.OrderBy(v => v).ToList();
            return sorted.Count == 0 ? 0f : sorted[sorted.Count / 2];
        }

        public PictureCost Less(PictureCost other)
        {
            return new PictureCost(Triangles - other.Triangles, Draws - other.Draws, Frame - other.Frame, Chip - other.Chip);
        }

        public override string ToString() => $"{Triangles / 1000} k triangles, {Draws} draws, {Frame:0.0} ms, chip {Chip:0.0} ms";
    }
}
