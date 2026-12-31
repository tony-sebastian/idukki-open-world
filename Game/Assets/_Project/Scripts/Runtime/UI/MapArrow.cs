using UnityEngine;
using UnityEngine.UIElements;

namespace Idukki.UI
{
    /// <summary>The player's marker on the minimap: an arrowhead pointing up, drawn as vector shapes in the USS <c>color</c> with a dark edge.</summary>
    [UxmlElement]
    public sealed partial class MapArrow : VisualElement
    {
        public MapArrow()
        {
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext context)
        {
            Rect r = contentRect;
            if (r.width < 4f || r.height < 4f)
            {
                return;
            }

            Vector2 tip = new Vector2(r.center.x, r.yMin + 1f);
            Vector2 left = new Vector2(r.xMin + 2f, r.yMax - 2f);
            Vector2 right = new Vector2(r.xMax - 2f, r.yMax - 2f);
            Vector2 notch = new Vector2(r.center.x, r.yMax - r.height * 0.28f);
            Painter2D p = context.painter2D;
            p.fillColor = resolvedStyle.color;
            p.strokeColor = new Color(0.05f, 0.08f, 0.06f, 1f);
            p.lineWidth = 4f;
            p.lineJoin = LineJoin.Round;
            p.BeginPath();
            p.MoveTo(tip);
            p.LineTo(right);
            p.LineTo(notch);
            p.LineTo(left);
            p.ClosePath();
            p.Fill();
            p.Stroke();
        }
    }
}
