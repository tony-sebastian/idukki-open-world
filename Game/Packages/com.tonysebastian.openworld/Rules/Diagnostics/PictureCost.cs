using System.Collections.Generic;
using System.Linq;

namespace OpenWorld.Rules.Diagnostics
{
    /// <summary>
    /// What one picture costs: what is drawn, and the milliseconds for it. The whole goes in steps of the screen's own beat (16.7 ms on most), so what each
    /// worker is really busy is told apart: the game's own code, handing the picture over to the graphics chip, and the chip.
    /// </summary>
    public readonly struct PictureCost
    {
        public PictureCost(long triangles, long draws, float frame, float chip, float game = 0f, float hands = 0f)
        {
            Triangles = triangles;
            Draws = draws;
            Frame = frame;
            Chip = chip;
            Game = game;
            Hands = hands;
        }

        public long Triangles { get; }

        public long Draws { get; }

        public float Frame { get; }

        public float Chip { get; }

        public float Game { get; }

        /// <summary>Handing the picture over to the chip: it grows with the number of draws.</summary>
        public float Hands { get; }

        /// <summary>Whether as many pictures a second come as asked. The screen's beat is never quite even: a little over is let pass.</summary>
        public bool Holds(float pace) => Frame > 0f && Frame <= 1000f / pace * 1.03f;

        /// <summary>The last of these, from the plainest level to the richest, that holds the pace; "none" when none does.</summary>
        public static string Best(IEnumerable<(string Name, PictureCost Cost)> levels, float pace) =>
            levels.Where(l => l.Cost.Holds(pace)).Select(l => l.Name).DefaultIfEmpty("none").Last();

        /// <summary>The same in words, for the table.</summary>
        public string Against(float pace) => $"{this}, {(Holds(pace) ? "holds" : "does NOT hold")} {pace:0} pictures a second";

        /// <summary>What holds the pictures up: the graphics chip when it is at work nearly all the time, else the processor.</summary>
        public string Limit
        {
            get
            {
                if (Chip <= 0f)
                {
                    return "the chip's time is not known here";
                }

                return Chip > Frame * 0.85f ? "the graphics chip is the limit" : "the processor is the limit, or nothing is";
            }
        }

        /// <summary>The one in the middle: a single hitch does not move it. 0 when nothing was measured.</summary>
        public static float Middle(IEnumerable<float> all)
        {
            List<float> sorted = all.OrderBy(v => v).ToList();
            return sorted.Count == 0 ? 0f : sorted[sorted.Count / 2];
        }

        /// <summary>The middle of several, each number for itself.</summary>
        public static PictureCost Middle(IReadOnlyCollection<PictureCost> all) =>
            new PictureCost(
                (long)Middle(all.Select(c => (float)c.Triangles)),
                (long)Middle(all.Select(c => (float)c.Draws)),
                Middle(all.Select(c => c.Frame)),
                Middle(all.Select(c => c.Chip)),
                Middle(all.Select(c => c.Game)),
                Middle(all.Select(c => c.Hands))
            );

        public PictureCost Less(PictureCost other)
        {
            return new PictureCost(
                Triangles - other.Triangles,
                Draws - other.Draws,
                Frame - other.Frame,
                Chip - other.Chip,
                Game - other.Game,
                Hands - other.Hands
            );
        }

        public override string ToString()
        {
            return $"{Triangles / 1000} k triangles, {Draws} draws, {Frame:0.0} ms (game {Game:0.0}, handing over {Hands:0.0}, chip {Chip:0.0})";
        }
    }
}
