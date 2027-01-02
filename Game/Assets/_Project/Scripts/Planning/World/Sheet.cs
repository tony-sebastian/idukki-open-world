using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Idukki.Planning
{
    /// <summary>A surface as it is planned: points, triangles, and the place of each point in the picture on it. The builder makes a mesh of it.</summary>
    public sealed class Sheet
    {
        public Sheet(IReadOnlyList<Vector3> points, IReadOnlyList<Vector2> picture, params IReadOnlyList<int>[] parts)
        {
            Points = points;
            Picture = picture;
            Parts = parts;
            Low = points.Count == 0 ? Vector3.zero : points.Aggregate(Vector3.Min);
            High = points.Count == 0 ? Vector3.zero : points.Aggregate(Vector3.Max);
        }

        public IReadOnlyList<Vector3> Points { get; }
        public IReadOnlyList<Vector2> Picture { get; }

        /// <summary>The corners of its triangles, three by three, for each kind of stuff it is made of.</summary>
        public IReadOnlyList<int>[] Parts { get; }

        /// <summary>Which way it faces at a point, where that is not for its triangles to say.</summary>
        public IReadOnlyList<Vector3?> Faces { get; set; }

        /// <summary>Its tangents are wanted: what lies on it has a picture of its unevenness.</summary>
        public bool Uneven { get; set; } = true;

        public Vector3 Low { get; }
        public Vector3 High { get; }
    }
}
