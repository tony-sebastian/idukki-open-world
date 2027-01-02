using System.Collections.Generic;
using Idukki.Planning;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// The end of the world: once round it, on the ridges, stands a wall nobody sees and nobody passes. The hills and the forest go on behind it as they are.
    /// </summary>
    public static class WorldEdge
    {
        public const string Name = "World Edge";
        const float Above = 400f;
        const float Below = 80f;

        public static void Create(WorldPlan plan)
        {
            Vector2[] line = WorldRegion.Points(plan.Region.edge);
            if (line.Length < 3)
            {
                Debug.LogWarning("IDUKKI_WARN the world has no edge: he can walk out of it");
                return;
            }
            var v = new List<Vector3>();
            var t = new List<int>();
            for (int i = 0; i < line.Length; i++)
            {
                float ground = plan.Region.Smooth(line[i].x, line[i].y);
                v.Add(plan.ToScene(line[i], ground - Below));
                v.Add(plan.ToScene(line[i], ground + Above));
                int a = i * 2;
                int b = (i + 1) % line.Length * 2;
                t.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1, a, b, a + 1, b, b + 1, a + 1 });
            } // from both sides
            var mesh = new Mesh { name = "SM_World_Edge" };
            mesh.SetVertices(v);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            UnityEditor.AssetDatabase.CreateAsset(mesh, WorldBuild.Gen + "/SM_World_Edge.asset");
            var go = new GameObject(Name) { isStatic = true };
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            Debug.Log($"IDUKKI_EDGE {line.Length} points round the world");
        }
    }
}
