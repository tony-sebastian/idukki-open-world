using UnityEngine;
using UnityEngine.UIElements;

namespace Idukki.UI
{
    /// <summary>A settings gear drawn as vector shapes, so it stays sharp at any screen size. Takes its colour from the USS <c>color</c> property.</summary>
    [UxmlElement]
    public sealed partial class GearIcon : VisualElement
    {
        const int Teeth = 8;

        public GearIcon()
        {
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext context)
        {
            Rect r = contentRect;
            float size = Mathf.Min(r.width, r.height);
            if (size < 4f)
            {
                return;
            }

            Vector2 c = r.center;
            float outer = size * 0.5f;
            float root = outer * 0.74f;
            float hole = outer * 0.30f;
            Painter2D p = context.painter2D;
            p.fillColor = resolvedStyle.color;

            // Outline: each tooth is four points (rise, across the tip, fall, along the root to the next tooth).
            p.BeginPath();
            float step = Mathf.PI * 2f / Teeth;
            float tip = step * 0.20f;
            float foot = step * 0.32f;
            for (int i = 0; i < Teeth; i++)
            {
                float a = i * step;
                Vector2 p0 = Point(c, root, a - foot);
                Vector2 p1 = Point(c, outer, a - tip);
                Vector2 p2 = Point(c, outer, a + tip);
                Vector2 p3 = Point(c, root, a + foot);
                if (i == 0)
                {
                    p.MoveTo(p0);
                }
                else
                {
                    p.LineTo(p0);
                }

                p.LineTo(p1);
                p.LineTo(p2);
                p.LineTo(p3);
            }
            p.ClosePath();
            // The hub hole, wound the same way and cut out by the odd-even rule.
            p.MoveTo(c + new Vector2(hole, 0f));
            p.Arc(c, hole, 0f, 360f);
            p.ClosePath();
            p.Fill(FillRule.OddEven);
        }

        static Vector2 Point(Vector2 centre, float radius, float angle) =>
            centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
    }
}
