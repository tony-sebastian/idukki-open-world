using System.Collections.Generic;
using Idukki.Player;
using Idukki.World;
using OpenWorld.Core;
using OpenWorld.Rules.Display;
using OpenWorld.Vehicles;
using OpenWorld.World;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Idukki.UI
{
    /// <summary>What stands on the large map: houses, places, roads and rivers by name, his vehicle, the marked spot, and himself.</summary>
    sealed class MapMarks
    {
        [NoAutoStaticsCleanup]
        static readonly Dictionary<MapNames.Kind, MapMark> Kinds = new Dictionary<MapNames.Kind, MapMark>
        {
            { MapNames.Kind.Important, MapMark.Important },
            { MapNames.Kind.Place, MapMark.Place },
            { MapNames.Kind.Road, MapMark.Road },
            { MapNames.Kind.Water, MapMark.Water },
            { MapNames.Kind.Spot, MapMark.Note },
        };

        sealed class Standing
        {
            public VisualElement Mark { get; set; }
            public Label Name { get; set; }
            public MapMark What { get; set; }
            public System.Numerics.Vector2 At { get; set; }
            public float From { get; set; }
        }

        readonly VisualElement _layer;
        readonly Vector2 _size;
        readonly List<Standing> _all = new List<Standing>();
        readonly MapNamesRoom _room = new MapNamesRoom();

        public MapMarks(VisualElement layer, Vector2 size)
        {
            _layer = layer;
            _size = size;
        }

        public void Build(PlayerSession player)
        {
            _layer.Clear();
            _all.Clear();

            // The houses first: their names are never left out, so the others give way to them.
            foreach (House house in House.All)
            {
                Add(MapMark.Spot, house.Owned ? "home" : "sale", house.Name, house.transform.position);
            }

            foreach (MapNames.Entry e in Object.FindAnyObjectByType<MapNames>().Entries)
            {
                if (Kinds.TryGetValue(e.What, out MapMark what))
                {
                    Add(what, DotOf(what), e.Name, new Vector3(e.At.x, 0f, e.At.y), e.Weight);
                }
            }

            VehicleController car = player.FirstVehicle;
            if (car && car.gameObject.activeSelf && player.Vehicle != car)
            {
                Add(MapMark.Spot, "car", "", car.transform.position);
            }

            if (MarkedSpot.Goal is { } goal)
            {
                Add(MapMark.Spot, "goal", "", goal);
            }

            VisualElement arrow = new MapArrow();
            arrow.AddToClassList("mark__arrow");
            arrow.style.rotate = new Rotate(MapProjection.Heading(player.transform.forward));
            Add(MapMark.Spot, "", "", player.transform.position).Add(arrow);
        }

        /// <summary>Puts every mark where it lies in the window now, and leaves out the names there is no room for.</summary>
        public void Lay(MapSheet sheet)
        {
            _room.Begin();
            foreach (Standing one in _all)
            {
                System.Numerics.Vector2 at = sheet.ToWindow(one.At);
                (bool mark, bool name) = _room.Ask(one.What, one.Name.text.Length, at, sheet.Zoom, one.From, sheet.Window);
                one.Mark.There(mark);
                one.Name.There(name);
                one.Mark.style.left = at.X;
                one.Mark.style.top = at.Y;
            }
        }

        static string DotOf(MapMark what)
        {
            return what == MapMark.Important ? "important"
                : what == MapMark.Place ? "place"
                : "";
        }

        VisualElement Add(MapMark what, string dot, string name, Vector3 at, float from = 0f)
        {
            VisualElement mark = HudPart.Dot("mark");
            mark.AddToClassList("mark--" + what.ToString().ToLowerInvariant());
            if (dot.Length > 0)
            {
                VisualElement point = HudPart.Dot("dot");
                point.AddToClassList("dot--" + dot);
                mark.Add(point);
            }

            var label = new Label(name) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("mark__name");
            mark.Add(label);
            _layer.Add(mark);
            _all.Add(
                new Standing
                {
                    Mark = mark,
                    Name = label,
                    What = what,
                    At = MapProjection.ToMap(at, _size).ToRule(),
                    From = from,
                }
            );
            return mark;
        }
    }
}
