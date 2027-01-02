using System.Collections.Generic;
using Idukki.Editor.Art;
using OpenWorld.Core;
using OpenWorld.Rules.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    public static partial class ElectricLines
    {
        /// <summary>All wires of a square, in one mesh for each 128 metres (shader OpenWorld/Wire).</summary>
        sealed class WireMesh
        {
            /// <summary>Half the thickness of a bare wire of aluminium, in metres.</summary>
            public const float Bare = 0.0045f;

            /// <summary>And of a covered one to a house.</summary>
            public const float Covered = 0.008f;

            const float SeenTo = 380f;

            readonly Dictionary<(int, int), Cell> _cells = new Dictionary<(int, int), Cell>();

            sealed class Cell
            {
                public List<Vector3> Points { get; } = new List<Vector3>();
                public List<Vector3> Ways { get; } = new List<Vector3>();
                public List<Vector3> Sides { get; } = new List<Vector3>();
                public List<int> Index { get; } = new List<int>();
            }

            public int Spans { get; private set; }

            /// <summary>Hangs a wire from one place to another.</summary>
            public void Hang(Vector3 from, Vector3 to, float half)
            {
                Spans++;
                Vector3 middle = (from + to) * 0.5f;
                (int, int) key = (TreeCells.At(middle.x), TreeCells.At(middle.z));
                if (!_cells.TryGetValue(key, out Cell cell))
                {
                    _cells[key] = cell = new Cell();
                }

                int parts = Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(from, to) / 4f), 2, 16);
                int first = cell.Points.Count;
                for (int i = 0; i <= parts; i++)
                {
                    float t = (float)i / parts;
                    Vector3 at = ElectricPost.Hangs(from.ToRule(), to.ToRule(), t).ToEngine();
                    Vector3 next = ElectricPost.Hangs(from.ToRule(), to.ToRule(), t + 0.01f).ToEngine();
                    for (int side = -1; side <= 1; side += 2)
                    {
                        cell.Points.Add(at);
                        cell.Ways.Add((next - at).normalized);
                        cell.Sides.Add(new Vector3(side, half, 4f * t * (1f - t)));
                    }

                    if (i > 0)
                    {
                        int o = first + i * 2;
                        cell.Index.AddRange(new[] { o - 2, o - 1, o, o, o - 1, o + 1 });
                    }
                }
            }

            /// <summary>Puts them into the square.</summary>
            public void Put(WorldBuild build, Transform root)
            {
                var look = new Material(MaterialLibrary.Load<Shader>("Packages/com.tonysebastian.openworld/Shaders/Wire.shader"));
                look = MaterialLibrary.Save(look, "M_Wire");
                foreach (Cell cell in _cells.Values)
                {
                    var mesh = new Mesh();
                    mesh.SetVertices(cell.Points);
                    mesh.SetNormals(cell.Ways);
                    mesh.SetUVs(0, cell.Sides);
                    mesh.SetTriangles(cell.Index, 0);
                    Bounds room = mesh.bounds;
                    room.Expand(1f);
                    mesh.bounds = room;
                    build.Meshes.Add(mesh, "Wires");
                    var go = new GameObject("Wires");
                    go.transform.SetParent(root, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var draw = go.AddComponent<MeshRenderer>();
                    draw.sharedMaterial = look;
                    draw.shadowCastingMode = ShadowCastingMode.Off;
                    draw.receiveShadows = false;
                    draw.lightProbeUsage = LightProbeUsage.Off;
                    SeenUpTo(go, draw, SeenTo);
                }
            }
        }

        // Drawn up to so many metres, whatever its size.
        static void SeenUpTo(GameObject go, Renderer draw, float metres)
        {
            var group = go.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(0.01f, new[] { draw }) });
            group.RecalculateBounds();
            group.SetLODs(new[] { new LOD(Mathf.Clamp(group.size / (metres * 2f * 0.577f), 0.005f, 0.9f), new[] { draw }) });
        }
    }
}
