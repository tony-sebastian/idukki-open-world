using System;
using System.Numerics;

namespace OpenWorld.Rules.Display
{
    /// <summary>Where a button stands that belongs to a mark on the map: over the mark, under it where there is no room, and never out of the window.</summary>
    public static class BesideAMark
    {
        const float Gap = 22f; // points between the mark and the button, so that the finger does not hide the mark
        const float Edge = 8f;

        /// <summary>The button's top left corner in the window.</summary>
        public static Vector2 Place(Vector2 mark, Vector2 button, Vector2 window)
        {
            float top = mark.Y - Gap - button.Y;
            if (top < Edge)
            {
                top = mark.Y + Gap;
            }

            return new Vector2(Kept(mark.X - button.X * 0.5f, button.X, window.X), Kept(top, button.Y, window.Y));
        }

        /// <summary>Whether the mark itself is seen in the window; its button goes with it.</summary>
        public static bool IsSeen(Vector2 mark, Vector2 window) => mark.X >= 0f && mark.Y >= 0f && mark.X <= window.X && mark.Y <= window.Y;

        static float Kept(float at, float size, float room) => Math.Max(Edge, Math.Min(at, room - size - Edge));
    }
}
