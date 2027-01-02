using OpenWorld.Core;
using OpenWorld.Rules.Combat;
using UnityEngine;

namespace Idukki.Combat
{
    /// <summary>
    /// Draws the blade: a strip with two bevels, bright where it catches the sun, and behind a fast stroke the sheet of light a blade leaves in the eye
    /// (<see cref="BladeSheen"/>).
    /// </summary>
    public sealed class BladeLook
    {
        const int Across = 4;
        const int Last = SteelRibbon.Nodes - 1;

        readonly Mesh _mesh = new Mesh { name = "Urumi blade" };
        readonly Vector3[] _points = new Vector3[SteelRibbon.Nodes * Across];
        readonly Vector3[] _normals = new Vector3[SteelRibbon.Nodes * Across];
        readonly GameObject _blade;
        readonly BladeSheen _sheen;

        public BladeLook(Material steel, Material sheen)
        {
            _mesh.MarkDynamic();
            _mesh.vertices = _points;
            _mesh.uv = new Vector2[_points.Length];
            _mesh.SetTriangles(Triangles(), 0);
            _blade = Thing("Urumi", _mesh, steel);
            _sheen = new BladeSheen(sheen);
        }

        public static GameObject Thing(string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        public void Show(bool on)
        {
            _blade.SetActive(on);
            _sheen.Show(on);
        }

        /// <summary>Remembers where the blade is, <paramref name="before"/> seconds before the picture that comes next.</summary>
        public void Remember(SteelRibbon blade, float now, float before) => _sheen.Remember(blade, now, before);

        public void Draw(SteelRibbon blade, Vector3 eye, Color light)
        {
            for (int i = 0; i < SteelRibbon.Nodes; i++)
            {
                Lay(blade, i, eye);
            }

            _mesh.vertices = _points;
            _mesh.normals = _normals;
            _mesh.RecalculateBounds();
            _sheen.Draw(blade, light);
        }

        public void Destroy()
        {
            if (_blade)
            {
                Object.Destroy(_blade);
            }

            _sheen.Destroy();
        }

        static int[] Triangles()
        {
            var t = new int[Last * Across * 6];
            int n = 0;
            for (int i = 0; i < Last; i++)
            {
                for (int k = 0; k < Across; k++)
                {
                    int a = i * Across + k;
                    int b = i * Across + (k + 1) % Across;
                    foreach (int corner in new[] { a, b, a + Across, b, b + Across, a + Across })
                    {
                        t[n++] = corner;
                    }
                }
            }

            return t;
        }

        // Four points round a node; narrower and thinner towards the tip, and never thinner than a pixel can show.
        void Lay(SteelRibbon blade, int i, Vector3 eye)
        {
            Vector3 p = blade.At[i].ToEngine();
            Vector3 along = (blade.At[Mathf.Min(i + 1, Last)] - blade.At[Mathf.Max(i - 1, 0)]).ToEngine().normalized;
            Vector3 edge = blade.Edge[i].ToEngine();
            Vector3 flat = Vector3.Cross(edge, along).normalized;
            float left = (Last - i) / 3f;
            float wide = SteelRibbon.Width * 0.5f * Mathf.Clamp01(left + 0.12f);
            float thick = Mathf.Max(0.0008f, (p - eye).magnitude * 0.0005f) * Mathf.Clamp01(left + 0.2f);
            Put(i, 0, p, -edge, wide);
            Put(i, 1, p, flat, thick);
            Put(i, 2, p, edge, wide);
            Put(i, 3, p, -flat, thick);
        }

        void Put(int node, int corner, Vector3 middle, Vector3 way, float far)
        {
            _points[node * Across + corner] = middle + way * far;
            _normals[node * Across + corner] = way;
        }
    }
}
