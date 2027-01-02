using System.Collections.Generic;
using OpenWorld.Rules.Display;
using OpenWorld.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace Idukki.UI
{
    /// <summary>The small round map: it turns with the view, slides under him, and shows the way he has marked on the large one.</summary>
    sealed class HudMap
    {
        const float WindowRadius = 147f; // inside the 300 px ring (Hud.uss)
        const float Middle = 150f;

        readonly VisualElement _rotor;
        readonly VisualElement _zoom;
        readonly VisualElement _image;
        readonly VisualElement _arrow;
        readonly VisualElement _goal = HudPart.Dot("goal-dot");
        readonly Label _north;
        readonly RouteLine _way = new RouteLine();
        readonly Vector2 _world;
        readonly List<VisualElement> _pieces = new List<VisualElement>();
        int _squaresShown = -1;
        int _wayShown = -1;
        float _metres = MapSight.NearMetres;

        public HudMap(VisualElement root, Texture2D sheet, Vector2 world, IEnumerable<WorldPlace> places)
        {
            _rotor = root.Q("map-rotor");
            _zoom = root.Q("map-zoom");
            _image = root.Q("map-image");
            _arrow = root.Q("map-arrow");
            _north = root.Q<Label>("north");
            _world = world;

            // The map is laid out at one pixel per metre and scaled by the zoom element, so nothing is laid out again while driving.
            Size(_image, world);
            if (sheet)
            {
                _image.style.backgroundImage = new StyleBackground(sheet);
            }

            foreach (WorldPlace place in places)
            {
                VisualElement dot = HudPart.Dot("place-dot");
                Put(dot, place.transform.position);
                _image.Add(dot);
            }

            Size(_way, world);
            _image.Add(_way);
            _image.Add(_goal);
        }

        /// <summary>The view's heading is up; the arrow shows which way he or his vehicle points within it.</summary>
        public void Step(Transform view, Transform subject, float kmh, float dt)
        {
            LayTheSquares();
            LayTheWay();
            float up = MapProjection.Heading(view.forward);
            _metres = MapSight.Ease(_metres, kmh, dt);
            float scale = WindowRadius / _metres;
            Vector2 at = MapProjection.ToMap(subject.position, _world);
            _rotor.style.rotate = new Rotate(-up);
            _zoom.style.scale = new Scale(new Vector3(scale, scale, 1f));
            _image.style.translate = new Translate(-at.x, -at.y);
            _arrow.style.rotate = new Rotate(MapProjection.Heading(subject.forward) - up);
            Vector2 north = MapProjection.OnRim(0f, up, Middle);
            _north.style.left = Middle + north.x - 15f;
            _north.style.top = Middle + north.y - 15f;
        }

        // Each square that is loaded lays its own, finer piece of map over the sheet.
        void LayTheSquares()
        {
            if (_squaresShown == WorldTile.Version)
            {
                return;
            }

            _squaresShown = WorldTile.Version;
            foreach (VisualElement old in _pieces)
            {
                old.RemoveFromHierarchy();
            }

            _pieces.Clear();
            foreach (WorldTile square in WorldTile.Loaded)
            {
                if (!square.Map)
                {
                    continue;
                }

                var piece = new VisualElement { pickingMode = PickingMode.Ignore };
                piece.style.position = Position.Absolute;
                Put(piece, new Vector3(square.Corner.x, 0f, square.Corner.y + square.Size));
                Size(piece, new Vector2(square.Size, square.Size));
                piece.style.backgroundImage = new StyleBackground(square.Map);
                _image.Insert(0, piece);
                _pieces.Add(piece);
            }
        }

        void LayTheWay()
        {
            if (_wayShown == MarkedSpot.Version)
            {
                return;
            }

            _wayShown = MarkedSpot.Version;
            var line = new List<Vector2>();
            foreach (Vector3 point in MarkedSpot.Way)
            {
                line.Add(MapProjection.ToMap(point, _world));
            }

            _way.Show(line, 6f);
            _goal.There(MarkedSpot.Goal != null);
            if (MarkedSpot.Goal is { } goal)
            {
                Put(_goal, goal);
            }
        }

        void Put(VisualElement element, Vector3 place)
        {
            Vector2 at = MapProjection.ToMap(place, _world);
            element.style.left = at.x;
            element.style.top = at.y;
        }

        static void Size(VisualElement element, Vector2 size)
        {
            element.style.width = size.x;
            element.style.height = size.y;
        }
    }
}
