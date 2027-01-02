using System;
using System.Collections.Generic;
using System.Numerics;

namespace OpenWorld.Rules.Display
{
    /// <summary>What a mark on the large map stands for.</summary>
    public enum MapMark
    {
        /// <summary>A house, his vehicle, the marked spot, himself: never left out.</summary>
        Spot,
        Important,
        Place,
        Road,
        Water,
        Note,
    }

    /// <summary>
    /// Names on the map give way to one another: they are asked for in the order of their weight, and one that would lie on another is left out until there
    /// is room. An important place keeps its mark even without its name.
    /// </summary>
    public sealed class MapNamesRoom
    {
        const float Beyond = 200f;
        const float BeyondAbove = 60f;
        const float WidestName = 300f;
        const float LargeLetter = 15f;
        const float SmallLetter = 9.5f;
        const float Above = 14f;
        const float High = 50f;

        readonly List<(float Left, float Top, float Right, float Bottom)> _taken =
            new List<(float Left, float Top, float Right, float Bottom)>();

        public void Begin()
        {
            _taken.Clear();
        }

        /// <param name="letters">How long its name is; 0: it has none.</param>
        /// <param name="from">The zoom from which on it is shown.</param>
        public (bool Mark, bool Name) Ask(MapMark mark, int letters, Vector2 at, float zoom, float from, Vector2 window)
        {
            bool near = at.X > -Beyond && at.X < window.X + Beyond && at.Y > -BeyondAbove && at.Y < window.Y + BeyondAbove;
            if (zoom < from || !near)
            {
                return (false, false);
            }

            if (letters == 0)
            {
                return (true, false);
            }

            bool large = mark == MapMark.Place || mark == MapMark.Important;
            float half = Math.Min(WidestName, letters * (large ? LargeLetter : SmallLetter)) * 0.5f;
            var room = (Left: at.X - half, Top: at.Y - Above, Right: at.X + half, Bottom: at.Y - Above + High);
            bool clash =
                mark != MapMark.Spot
                && _taken.Exists(t => t.Left < room.Right && t.Right > room.Left && t.Top < room.Bottom && t.Bottom > room.Top);
            if (clash)
            {
                return (mark == MapMark.Important, false);
            }

            _taken.Add(room);
            return (true, true);
        }
    }
}
