using System;
using OpenWorld.Rules.Display;
using UnityEngine;
using UnityEngine.UIElements;

namespace Idukki.DevTools
{
    /// <summary>The floating window itself: the strip it is slid by with its buttons, the picture with his view drawn over it, and the numbers.</summary>
    sealed class TopWindow : VisualElement
    {
        static readonly Color Dark = new Color(0.06f, 0.09f, 0.07f, 0.94f);
        static readonly Color Ink = new Color(0.95f, 0.94f, 0.90f);
        static readonly Color Sight = new Color(1f, 0.88f, 0.1f);

        readonly FloatingWindow _place;
        readonly VisualElement _bar = Strip();
        readonly VisualElement _picture = new VisualElement();
        readonly VisualElement _lines = Over();
        readonly VisualElement _corner = new VisualElement();
        readonly Label _foot = new Label();
        readonly Label _title = new Label();
        Vector2 _leftSide;
        Vector2 _rightSide;
        Vector2 _ahead;
        float _unit;
        float _behind;

        /// <param name="closed">Called when he closes it.</param>
        public TopWindow(FloatingWindow place, Texture drawn, Texture trees, Action closed)
        {
            _place = place;
            style.position = Position.Absolute;
            style.backgroundColor = Dark;
            Add(_bar);
            _title.style.flexGrow = 1f;
            _title.style.color = Ink;
            _title.enableRichText = true;
            _bar.Add(_title);
            Press("-", () => _place.Look(1));
            Press("+", () => _place.Look(-1));
            Press("Size", _place.Fill);
            Press("X", closed);
            _picture.style.overflow = Overflow.Hidden;
            _picture.style.backgroundImage = Shown(drawn);
            Add(_picture);
            VisualElement dots = Over();
            dots.style.backgroundImage = Shown(trees);
            _picture.Add(dots);
            _lines.generateVisualContent += DrawHisView;
            _picture.Add(_lines);
            _foot.enableRichText = true;
            _foot.style.color = Ink;
            _foot.style.overflow = Overflow.Hidden;
            _foot.style.unityTextAlign = TextAnchor.MiddleLeft;
            Add(_foot);
            _corner.style.position = Position.Absolute;
            _corner.style.right = 0f;
            _corner.style.bottom = 0f;
            _corner.style.backgroundColor = Sight;
            Add(_corner);
            GoWith(_bar, by => _place.Move(by.x / _unit, by.y / _unit));
            GoWith(_picture, by => _place.Move(by.x / _unit, by.y / _unit));
            GoWith(_corner, by => _place.Pull(by.x / _unit, by.y / _unit));
        }

        /// <summary>Lies where its place says, on a screen of this size in points.</summary>
        public void Lie(Vector2 screen)
        {
            if (screen.y <= 0f)
            {
                return;
            }

            _unit = screen.y;
            _place.Fit(screen.x / screen.y);
            style.left = _place.Left * _unit;
            style.top = _place.Top * _unit;
            float side = _place.Size * _unit;
            style.width = side;
            _bar.style.height = FloatingWindow.Bar * _unit;
            _bar.style.fontSize = _foot.style.fontSize = Mathf.Min(0.026f * _unit, side * 0.055f);
            _picture.style.width = _picture.style.height = side;
            _foot.style.height = FloatingWindow.Foot * _unit;
            _foot.style.paddingLeft = 0.01f * _unit;
            _corner.style.width = _corner.style.height = FloatingWindow.Foot * _unit;
            _title.text = $" {_place.Across:0} m  <color=#FF5540>{_behind * 100f:0}% behind</color>";
        }

        /// <summary>What he sees, as ways over the ground, and the numbers under the picture.</summary>
        /// <param name="behind">Share of what he does not look at that is drawn all the same.</param>
        public void Say(Vector2 leftSide, Vector2 rightSide, Vector2 ahead, string numbers, float behind)
        {
            _behind = behind;
            _leftSide = leftSide;
            _rightSide = rightSide;
            _ahead = ahead;
            _foot.text = numbers;
            _lines.MarkDirtyRepaint();
        }

        static VisualElement Strip()
        {
            var strip = new VisualElement();
            strip.style.flexDirection = FlexDirection.Row;
            strip.style.alignItems = Align.Center;
            return strip;
        }

        static VisualElement Over()
        {
            var over = new VisualElement { pickingMode = PickingMode.Ignore };
            over.style.position = Position.Absolute;
            over.style.left = over.style.top = over.style.right = over.style.bottom = 0f;
            return over;
        }

        static StyleBackground Shown(Texture picture) =>
            picture is RenderTexture drawn
                ? new StyleBackground(Background.FromRenderTexture(drawn))
                : new StyleBackground((Texture2D)picture);

        void Press(string word, Action does)
        {
            var button = new Label(word);
            button.style.backgroundColor = new Color(1f, 1f, 1f, 0.12f);
            button.style.color = Ink;
            button.style.unityTextAlign = TextAnchor.MiddleCenter;
            button.style.height = Length.Percent(84f);
            button.style.width = Length.Percent(13f);
            button.style.marginRight = 3f;
            button.RegisterCallback<PointerDownEvent>(e =>
            {
                e.StopPropagation();
                does();
            });
            _bar.Add(button);
        }

        void DrawHisView(MeshGenerationContext context)
        {
            Painter2D pen = context.painter2D;
            Vector2 middle = _lines.contentRect.center;
            float far = _lines.contentRect.width;
            pen.strokeColor = Sight;
            pen.lineWidth = Mathf.Max(2f, far * 0.006f);
            foreach (Vector2 side in new[] { _leftSide, _rightSide })
            {
                pen.BeginPath();
                pen.MoveTo(middle);
                pen.LineTo(middle + side * far);
                pen.Stroke();
            }

            // He himself: an arrow head the way he looks.
            float size = far * 0.022f;
            var aside = new Vector2(-_ahead.y, _ahead.x);
            pen.fillColor = Color.white;
            pen.BeginPath();
            pen.MoveTo(middle + _ahead * size * 1.6f);
            pen.LineTo(middle - _ahead * size + aside * size);
            pen.LineTo(middle - _ahead * size - aside * size);
            pen.ClosePath();
            pen.Fill();
        }

        // A part that goes with the finger or the pointer that holds it.
        static void GoWith(VisualElement part, Action<Vector2> moved)
        {
            part.RegisterCallback<PointerDownEvent>(e => part.CapturePointer(e.pointerId));
            part.RegisterCallback<PointerUpEvent>(e => part.ReleasePointer(e.pointerId));
            part.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (part.HasPointerCapture(e.pointerId))
                {
                    moved(e.deltaPosition);
                }
            });
        }
    }
}
