using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Idukki.People
{
    /// <summary>The two meshes every umbrella shares: eight panels, drawn tight between the ribs and scalloped at the rim, seen from above and below; and a
    /// stick.</summary>
    static partial class UmbrellaShape
    {
        public const float Shaft = 0.78f;

        const float Radius = 0.52f;
        const int Ribs = 8;
        const int PerPanel = 4;
        const int Steps = Ribs * PerPanel;
        const int Rings = 5;
        const int Sides = 6;

        [AutoStaticsCleanup]
        static Mesh _roof;

        [AutoStaticsCleanup]
        static Mesh _stick;

        public static Mesh Roof => _roof ? _roof : _roof = MakeRoof();

        public static Mesh Stick => _stick ? _stick : _stick = MakeStick();

        static Mesh MakeRoof()
        {
            const int Side = (Rings + 1) * (Steps + 1);
            var points = new Vector3[Side * 2];
            var corners = new List<int>();
            for (int i = 0; i < Side; i++)
            {
                int ring = i / (Steps + 1);
                int step = i % (Steps + 1);
                points[i] = OnTheCloth(ring / (float)Rings, step);
                points[Side + i] = points[i];
                if (ring == Rings || step == Steps)
                {
                    continue;
                }

                int j = i + Steps + 1;
                corners.AddRange(new[] { i, i + 1, j, i + 1, j + 1, j });
                corners.AddRange(new[] { Side + i, Side + j, Side + i + 1, Side + i + 1, Side + j, Side + j + 1 });
            }

            return Made("Umbrella Cloth", points, corners);
        }

        // Between the ribs the cloth hangs in a little.
        static Vector3 OnTheCloth(float share, int step)
        {
            int inThePanel = step % PerPanel;
            float between = inThePanel == 0 ? 0f : 1f - Mathf.Abs(inThePanel * 2f / PerPanel - 1f);
            float angle = step / (float)Steps * Mathf.PI * 2f;
            float away = Radius * share * (1f - 0.10f * between * share);
            return new Vector3(Mathf.Cos(angle) * away, -0.20f * share * share - 0.035f * between * share, Mathf.Sin(angle) * away);
        }

        static Mesh MakeStick()
        {
            var points = new Vector3[Sides * 2];
            var corners = new List<int>();
            for (int k = 0; k < Sides; k++)
            {
                float angle = k * Mathf.PI * 2f / Sides;
                int next = (k + 1) % Sides;
                points[k] = new Vector3(Mathf.Cos(angle) * 0.006f, -0.06f, Mathf.Sin(angle) * 0.006f);
                points[k + Sides] = points[k] + Vector3.up * (Shaft + 0.10f);
                corners.AddRange(new[] { k, k + Sides, next, next, k + Sides, next + Sides });
            }

            return Made("Umbrella Stick", points, corners);
        }

        static Mesh Made(string name, Vector3[] points, List<int> corners)
        {
            var mesh = new Mesh
            {
                name = name,
                hideFlags = HideFlags.HideAndDontSave,
                vertices = points,
                triangles = corners.ToArray(),
            };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
