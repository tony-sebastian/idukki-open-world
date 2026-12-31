using System.Collections.Generic;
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

        /// <summary>Metres to the edge: more than nothing inside, less than nothing outside.</summary>
        public static float Inside(Vector2[] line, Vector2 p)
        {
            bool within = false;
            float near = float.MaxValue;
            for (int i = 0, j = line.Length - 1; i < line.Length; j = i++)
            {
                Vector2 a = line[i];
                Vector2 b = line[j];
                Vector2 ab = b - a;
                if (a.y > p.y != b.y > p.y && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x)
                {
                    within = !within;
                }

                near = Mathf.Min(near, (a + ab * Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude)) - p).magnitude);
            }
            return within ? near : -near;
        }
    }
}
