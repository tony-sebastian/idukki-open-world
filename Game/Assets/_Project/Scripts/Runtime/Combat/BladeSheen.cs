using OpenWorld.Core;
using OpenWorld.Rules.Combat;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Combat
{
    /// <summary>
    /// The sheet of light a fast blade leaves in the eye: where it was in the last hundredths of a second, fading. A blade that crosses half a metre between
    /// two pictures would otherwise be seen jumping.
    /// </summary>
    sealed class BladeSheen
    {
        const int Trail = 24;
        const int Nodes = SteelRibbon.Nodes;
        const float Lingers = 0.024f;

        readonly Mesh _mesh = new Mesh { name = "Urumi sheen" };
        readonly Vector3[,] _past = new Vector3[Trail, Nodes];
        readonly float[,] _speed = new float[Trail, Nodes];
        readonly float[] _when = new float[Trail];
        readonly Vector3[] _points = new Vector3[Trail * Nodes];
        readonly Color[] _colours = new Color[Trail * Nodes];
        readonly GameObject _sheet;
        int _next;
        int _count;
        float _now;

        public BladeSheen(Material sheen)
        {
            var middle = new Vector2[_points.Length];
            System.Array.Fill(middle, new Vector2(0.5f, 0.5f));
            _mesh.MarkDynamic();
            _mesh.vertices = _points;
            _mesh.uv = middle;
            _mesh.colors = _colours;
            _mesh.SetTriangles(Triangles(), 0);
            _sheet = BladeLook.Thing("Urumi Sheen", _mesh, sheen);
            _sheet.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        public void Show(bool on)
        {
            _sheet.SetActive(on);
            _count = 0;
        }

        public void Remember(SteelRibbon blade, float now, float before)
        {
            _now = now;
            _when[_next] = now - before;
            for (int i = 0; i < Nodes; i++)
            {
                _past[_next, i] = blade.At[i].ToEngine();
                _speed[_next, i] = blade.Velocity[i].Length();
            }

            _next = (_next + 1) % Trail;
            _count = Mathf.Min(_count + 1, Trail);
        }

        public void Draw(SteelRibbon blade, Color light)
        {
            for (int s = 0; s < Trail; s++)
            {
                if (_count == 0)
                {
                    LieOn(blade, s);
                }
                else
                {
                    Lay(s, light);
                }
            }

            _mesh.vertices = _points;
            _mesh.colors = _colours;
            _mesh.RecalculateBounds();
        }

        public void Destroy()
        {
            if (_sheet)
            {
                Object.Destroy(_sheet);
            }
        }

        static int[] Triangles()
        {
            var t = new int[(Trail - 1) * (Nodes - 1) * 6];
            int n = 0;
            for (int s = 0; s + 1 < Trail; s++)
            {
                for (int i = 0; i + 1 < Nodes; i++)
                {
                    int a = s * Nodes + i;
                    foreach (int corner in new[] { a, a + 1, a + Nodes, a + 1, a + Nodes + 1, a + Nodes })
                    {
                        t[n++] = corner;
                    }
                }
            }

            return t;
        }

        // Nothing remembered yet: the sheet lies on the blade, unseen.
        void LieOn(SteelRibbon blade, int s)
        {
            for (int i = 0; i < Nodes; i++)
            {
                _points[s * Nodes + i] = blade.At[i].ToEngine();
                _colours[s * Nodes + i] = Color.clear;
            }
        }

        // The rows before the oldest one remembered all lie on it.
        void Lay(int s, Color light)
        {
            int k = (_next - 1 - Mathf.Min(s, _count - 1) + Trail) % Trail;
            float fresh = Mathf.Clamp01(1f - (_now - _when[k]) / Lingers);
            for (int i = 0; i < Nodes; i++)
            {
                float bright = fresh * Mathf.InverseLerp(5f, 22f, _speed[k, i]);
                _points[s * Nodes + i] = _past[k, i];
                _colours[s * Nodes + i] = new Color(light.r, light.g, light.b, bright * bright * 0.11f * (0.35f + 0.65f * i / Nodes));
            }
        }
    }
}
