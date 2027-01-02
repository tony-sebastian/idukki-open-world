using System;
using System.Numerics;

namespace OpenWorld.Rules.Display
{
    /// <summary>
    /// The large map under its window: which part of it is seen and how large. It is slid, grown about a place, and pinched with two fingers; it always
    /// fills its window. A place on the sheet is given in metres from its top left corner, one in the window in the window's own points.
    /// </summary>
    public sealed class MapSheet
    {
        public const float ZoomMost = 3f;
        const float ZoomLeastEver = 0.02f;

        readonly Vector2 _size;
        Vector2 _window = Vector2.One;

        public MapSheet(Vector2 size, float zoom)
        {
            _size = size;
            Zoom = zoom;
            Centre = size * 0.5f;
        }

        /// <summary>The place on the sheet in the middle of the window.</summary>
        public Vector2 Centre { get; private set; }

        /// <summary>Points of the window to a metre.</summary>
        public float Zoom { get; private set; }

        public Vector2 Window => _window;

        float ZoomLeast => Math.Max(ZoomLeastEver, Math.Max(_window.X / _size.X, _window.Y / _size.Y));

        public Vector2 ToWindow(Vector2 onSheet) => (onSheet - Centre) * Zoom + _window * 0.5f;

        public Vector2 ToSheet(Vector2 inWindow) => Centre + (inWindow - _window * 0.5f) / Zoom;

        public void Fit(Vector2 window)
        {
            _window = window;
            Hold();
        }

        public void Show(Vector2 onSheet)
        {
            Centre = onSheet;
            Hold();
        }

        /// <summary>The sheet goes with the hand that moves so far.</summary>
        public void Slide(Vector2 by)
        {
            Centre -= by / Zoom;
            Hold();
        }

        /// <summary>What lies under <paramref name="about"/> stays there while all grows about it.</summary>
        public void Grow(float by, Vector2 about)
        {
            Vector2 under = ToSheet(about);
            Zoom = Maths.Clamp(Zoom * by, ZoomLeast, ZoomMost);
            Centre = under - (about - _window * 0.5f) / Zoom;
            Hold();
        }

        /// <summary>One of two fingers goes from one place to another while the other lies still: the sheet stays under both.</summary>
        public void Pinch(Vector2 from, Vector2 to, Vector2 other)
        {
            float before = Math.Max(1f, Vector2.Distance(from, other));
            float now = Math.Max(1f, Vector2.Distance(to, other));
            Slide((to - from) * 0.5f);
            Grow(now / before, (to + other) * 0.5f);
        }

        void Hold()
        {
            Zoom = Maths.Clamp(Zoom, ZoomLeast, ZoomMost);
            Vector2 half = _window * 0.5f / Zoom;
            Centre = new Vector2(Within(Centre.X, half.X, _size.X), Within(Centre.Y, half.Y, _size.Y));
        }

        static float Within(float centre, float half, float size)
        {
            float middle = size * 0.5f;
            return Maths.Clamp(centre, Math.Min(half, middle), Math.Max(size - half, middle));
        }
    }
}
