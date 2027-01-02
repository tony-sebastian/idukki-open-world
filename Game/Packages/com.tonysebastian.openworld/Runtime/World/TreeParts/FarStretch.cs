using System.Collections.Generic;
using OpenWorld.Core;
using OpenWorld.Rules.World;
using UnityEngine;

namespace OpenWorld.World
{
    /// <summary>A stretch of far forest in the world, and which of its cells he could see.</summary>
    sealed class FarStretch
    {
        const int Cells = ForestRuns.Across * ForestRuns.Across;

        readonly Mesh _shape;
        readonly Matrix4x4 _at;
        readonly Bounds[] _parts = new Bounds[ForestRuns.Count];
        readonly int _there;
        readonly Vector3[] _askedFrom = new Vector3[Cells];
        int _hidden;

        public FarStretch(Mesh shape, Vector3 corner)
        {
            _shape = shape;
            _at = Matrix4x4.Translate(corner);
            for (int part = 0; part < _parts.Length; part++)
            {
                Bounds room = shape.GetSubMesh(part).bounds;
                room.center += corner;
                _parts[part] = room;
            }

            for (int cell = 0; cell < Cells; cell++)
            {
                _there |= shape.GetSubMesh(PartOf(cell)).indexCount > 0 ? 1 << cell : 0;
            }
        }

        static int PartOf(int cell)
        {
            int column = cell % ForestRuns.Across;
            return ForestRuns.Part(cell / ForestRuns.Across, column, column);
        }

        /// <summary>Asks for one of its cells whether the land hides it.</summary>
        public void Ask(int cell, Vector3 eye, BehindLand land)
        {
            if ((_there & (1 << cell)) == 0)
            {
                return;
            }

            Bounds room = _parts[PartOf(cell)];
            bool hidden = land.Hides(eye.ToRule(), room.min.ToRule(), room.max.ToRule());
            _hidden = hidden ? _hidden | (1 << cell) : _hidden & ~(1 << cell);
            _askedFrom[cell] = eye;
        }

        /// <summary>Draws what an eye sees of it.</summary>
        /// <param name="view">A box round all it sees.</param>
        /// <param name="sides">Of its view.</param>
        /// <param name="he">Where he is: by that it is known what the land hides and how far the forest goes.</param>
        /// <param name="all">What the land hides as well.</param>
        /// <param name="parts">Room to work in.</param>
        public void Draw(Bounds view, Plane[] sides, Vector3 he, float reach, bool all, List<int> parts, RenderParams how)
        {
            if (
                _parts[ForestRuns.Whole].SqrDistance(he) > reach * reach
                || !_parts[ForestRuns.Whole].Intersects(view)
                || !GeometryUtility.TestPlanesAABB(sides, _parts[ForestRuns.Whole])
            )
            {
                return;
            }

            int seen = 0;
            for (int cell = 0; cell < Cells; cell++)
            {
                seen |= IsSeen(cell, view, sides, he, all) ? 1 << cell : 0;
            }

            parts.Clear();
            ForestRuns.Choose(_there, seen, parts);
            foreach (int part in parts)
            {
                how.worldBounds = _parts[part];
                Graphics.RenderMesh(how, _shape, part, _at);
            }
        }

        bool IsSeen(int cell, Bounds view, Plane[] sides, Vector3 he, bool all)
        {
            bool stands = (_there & (1 << cell)) != 0;
            bool hidden =
                !all && (_hidden & (1 << cell)) != 0 && (he - _askedFrom[cell]).sqrMagnitude < FarTrees.StaysTrue * FarTrees.StaysTrue;
            Bounds room = _parts[PartOf(cell)];
            return stands && !hidden && room.Intersects(view) && GeometryUtility.TestPlanesAABB(sides, room);
        }
    }
}
