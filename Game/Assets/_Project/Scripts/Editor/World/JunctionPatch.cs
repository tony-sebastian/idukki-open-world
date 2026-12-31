using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>The tarmac of one junction as a single surface (<see cref="JunctionBuilder"/>), with the ground it needs under it.</summary>
    public sealed class JunctionPatch
    {
        public int Junction { get; set; }
        public Mesh Surface { get; set; }
        public Mesh Skirt { get; set; }
        public Vector2 Centre { get; set; }
        public float Reach { get; set; } // Reach: how far from the centre the surface extends
        public List<int> Members { get; } = new List<int>(); // the junctions it covers (several, when they are a few metres apart)
        public List<int> Roads { get; } = new List<int>(); // the roads that meet here (indices into the list of runs)
        public SheetField Field { get; set; }
        public bool Tar { get; set; }
        public bool Earth { get; set; } // its height everywhere; whether tar and bare earth are parts of it (sub-meshes, tar first)

        // points of the surface, close enough together to shape the terrain under it
        public List<(Vector2 p, float h)> Ground { get; } = new List<(Vector2, float)>();
    }
}
