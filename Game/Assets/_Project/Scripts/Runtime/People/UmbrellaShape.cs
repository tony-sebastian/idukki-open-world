using System.Collections.Generic;
using System.Linq;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Idukki.People
{
    /// <summary>
    /// The two shapes every umbrella shares. What opens: eight panels drawn tight between the ribs, each with its own facing so that the seams show, seen from
    /// above and below, and the steel under them (ribs, and the stretchers that the runner pushes out). What is held: the shaft with its tip, and the
    /// handle with its crook. Dome, rim and handle follow a free model that was looked at beside it (Mint, "Open Black Umbrella", CC0); that one is a single
    /// shell of 18,600 triangles which cannot open, so its file is not used.
    /// </summary>
    static partial class UmbrellaShape
    {
        public const float Shaft = 0.78f;

        const float Radius = 0.54f;
        const float Drop = 0.29f;
        const int Ribs = 8;
        const int PerPanel = 4;
        const int Rings = 6;
        const float HangsIn = 0.012f; // the cloth between two ribs, at the rim
        const float CutIn = 0.10f; // and how far the rim is cut in between them
        const float Rib = 0.0019f; // radius of the steel
        const float Shank = 0.0048f;
        const float Grip = 0.0125f;
        const float Crook = 0.034f;
        const float Runner = -0.25f; // where the stretchers come together, under the top

        [AutoStaticsCleanup]
        static Mesh _roof;

        [AutoStaticsCleanup]
        static Mesh _stick;

        /// <summary>First the cloth, then the steel.</summary>
        public static Mesh Roof => _roof ? _roof : _roof = MakeRoof();

        /// <summary>First the steel, then the handle.</summary>
        public static Mesh Stick => _stick ? _stick : _stick = MakeStick();

        static Mesh MakeRoof()
        {
            var made = new Shape();
            for (int panel = 0; panel < Ribs; panel++)
            {
                Panel(made, panel);
            }

            made.NextPart();
            for (int rib = 0; rib < Ribs; rib++)
            {
                float turn = rib / (float)Ribs;
                made.Tube(Enumerable.Range(0, Rings + 1).Select(r => UnderTheCloth(r / (float)Rings, turn)).ToArray(), Rib, 3);
                made.Tube(new[] { new Vector3(0f, Runner, 0f), UnderTheCloth(0.52f, turn) }, Rib, 3);
            }

            made.Tube(new[] { new Vector3(0f, Runner - 0.03f, 0f), new Vector3(0f, Runner + 0.012f, 0f) }, Shank * 1.9f, 8);
            return made.Done("Umbrella Cloth");
        }

        static Mesh MakeStick()
        {
            var made = new Shape();
            made.Tube(new[] { Vector3.zero, Vector3.up * (Shaft + 0.02f) }, Shank, 8);
            made.Tube(new[] { Vector3.up * (Shaft - 0.004f), Vector3.up * (Shaft + 0.055f) }, Shank * 0.8f, 6);
            made.NextPart();
            var way = new List<Vector3> { new Vector3(0f, 0.10f, 0f), new Vector3(0f, -0.075f, 0f) };
            for (int i = 1; i <= 7; i++)
            {
                float angle = i / 7f * Mathf.PI * 1.06f;
                way.Add(new Vector3(0f, -0.075f - Mathf.Sin(angle) * Crook, Crook - Mathf.Cos(angle) * Crook));
            }

            made.Tube(way.ToArray(), Grip, 8);
            return made.Done("Umbrella Stick");
        }

        static void Panel(Shape made, int panel)
        {
            var above = new int[(Rings + 1) * (PerPanel + 1)];
            var below = new int[above.Length];
            for (int i = 0; i < above.Length; i++)
            {
                int step = i % (PerPanel + 1);
                Vector3 at = OnTheCloth(i / (PerPanel + 1) / (float)Rings, panel, step / (float)PerPanel);
                above[i] = made.Point(at);
                below[i] = made.Point(at);
            }

            for (int i = 0; i < Rings * (PerPanel + 1); i++)
            {
                if (i % (PerPanel + 1) == PerPanel)
                {
                    continue;
                }

                int j = i + PerPanel + 1;
                made.Face(above[i], above[i + 1], above[j], above[j + 1]);
                made.Face(below[i], below[j], below[i + 1], below[j + 1]);
            }
        }

        // Between the ribs the cloth hangs in a little, towards the rim more.
        static Vector3 OnTheCloth(float share, int panel, float across)
        {
            float between = 1f - Mathf.Pow(Mathf.Abs(across * 2f - 1f), 2f);
            float turn = (panel + across) / Ribs;
            Vector3 taut = Vector3.Lerp(AtTheRib(share, panel / (float)Ribs), AtTheRib(share, (panel + 1f) / Ribs), across);
            Vector3 round = AtTheRib(share, turn);
            Vector3 at = Vector3.Lerp(round, taut, 0.7f);
            float cut = 1f - CutIn * between * share * share * share;
            return new Vector3(at.x * cut, at.y * cut - HangsIn * between * share, at.z * cut);
        }

        static Vector3 AtTheRib(float share, float turn)
        {
            float angle = turn * Mathf.PI * 2f;
            float away = Radius * Mathf.Sin(share * 1.25f) / Mathf.Sin(1.25f);
            return new Vector3(Mathf.Cos(angle) * away, -Drop * share * share, Mathf.Sin(angle) * away);
        }

        // The tips look out a finger's breadth beyond the cloth.
        static Vector3 UnderTheCloth(float share, float turn)
        {
            Vector3 at = AtTheRib(share, turn);
            return share < 1f ? at + Vector3.down * (Rib * 1.6f) : new Vector3(at.x * 1.018f, at.y - 0.004f, at.z * 1.018f);
        }

        // Points and faces as they come, in parts that each have a material.
        sealed class Shape
        {
            readonly List<Vector3> _points = new List<Vector3>();
            readonly List<List<int>> _parts = new List<List<int>> { new List<int>() };

            public int Point(Vector3 at)
            {
                _points.Add(at);
                return _points.Count - 1;
            }

            public void NextPart() => _parts.Add(new List<int>());

            public void Face(int a, int b, int c, int d) => _parts[^1].AddRange(new[] { a, b, c, b, d, c });

            /// <summary>A rod along a way, closed at both ends.</summary>
            public void Tube(Vector3[] way, float radius, int sides)
            {
                Vector3 side = Vector3
                    .Cross(way[1] - way[0], Mathf.Abs((way[1] - way[0]).normalized.y) > 0.9f ? Vector3.right : Vector3.up)
                    .normalized;
                int first = _points.Count;
                for (int i = 0; i < way.Length; i++)
                {
                    Vector3 along = (way[Mathf.Min(i + 1, way.Length - 1)] - way[Mathf.Max(i - 1, 0)]).normalized;
                    side = Vector3.ProjectOnPlane(side, along).normalized;
                    for (int k = 0; k < sides; k++)
                    {
                        Point(way[i] + Quaternion.AngleAxis(k * 360f / sides, along) * side * radius);
                    }
                }

                for (int i = 0; i < (way.Length - 1) * sides; i++)
                {
                    int next = i % sides == sides - 1 ? i + 1 - sides : i + 1;
                    Face(first + i, first + next, first + i + sides, first + next + sides);
                }

                End(way[0], first, sides, false);
                End(way[^1], first + (way.Length - 1) * sides, sides, true);
            }

            void End(Vector3 middle, int ring, int sides, bool far)
            {
                int centre = Point(middle);
                for (int k = 0; k < sides; k++)
                {
                    int a = ring + k;
                    int b = ring + (k + 1) % sides;
                    _parts[^1].AddRange(far ? new[] { centre, a, b } : new[] { centre, b, a });
                }
            }

            public Mesh Done(string name)
            {
                var mesh = new Mesh
                {
                    name = name,
                    hideFlags = HideFlags.HideAndDontSave,
                    vertices = _points.ToArray(),
                    uv = _points.ConvertAll(p => new Vector2(p.x, p.z)).ToArray(),
                    subMeshCount = _parts.Count,
                };
                for (int i = 0; i < _parts.Count; i++)
                {
                    mesh.SetTriangles(_parts[i], i);
                }

                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
