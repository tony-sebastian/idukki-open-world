using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Idukki.UI
{
    /// <summary>The way to the marked spot, drawn as a line over a map. Its points are in the element's own pixels.</summary>
    [UxmlElement]
    public sealed partial class RouteLine : VisualElement
    {
        readonly List<Vector2> _points = new List<Vector2>();
        float _width = 6f;

        public RouteLine()
        {
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = 0;
            style.top = 0;
            generateVisualContent += Draw;
        }

        public void Show(IEnumerable<Vector2> points, float width)
        {
            _points.Clear();
            _points.AddRange(points);
            _width = width;
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext context)
        {
            if (_points.Count < 2)
            {
                return;
            }

            Painter2D p = context.painter2D;
            p.lineJoin = LineJoin.Round;
            p.lineCap = LineCap.Round;
            foreach (
                (Color colour, float width) in new[]
                {
                    (new Color(0.05f, 0.08f, 0.06f, 0.9f), _width * 1.7f),
                    (new Color(0.89f, 0.44f, 0.35f, 1f), _width),
                }
            )
            {
                p.strokeColor = colour;
                p.lineWidth = width;
                p.BeginPath();
                p.MoveTo(_points[0]);
                for (int i = 1; i < _points.Count; i++)
                {
                    p.LineTo(_points[i]);
                }

                p.Stroke();
            }
        }
    }
}
