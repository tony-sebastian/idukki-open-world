using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.Art
{
    /// <summary>Small helper for procedural meshes with several materials. UVs are in metres so textures tile at real scale.</summary>
    public sealed class MeshBuilder
    {
        readonly List<Vector3> _v = new();
        readonly List<Vector2> _uv = new();
        readonly List<int>[] _tris;

        public MeshBuilder(int subMeshes)
        {
            _tris = new List<int>[subMeshes];
            for (int i = 0; i < subMeshes; i++)
            {
                _tris[i] = new List<int>();
            }
        }

        /// <summary>Quad seen from outside: a bottom-left, b bottom-right, c top-right, d top-left (the face points along up x right).</summary>
        public void Quad(int sub, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int i = _v.Count;
            _v.Add(a);
            _v.Add(b);
            _v.Add(c);
            _v.Add(d);
            float w = Vector3.Distance(a, b);
            float h = Vector3.Distance(a, d);
            _uv.Add(new Vector2(0, 0));
            _uv.Add(new Vector2(w, 0));
            _uv.Add(new Vector2(w, h));
            _uv.Add(new Vector2(0, h));
            _tris[sub].AddRange(new[] { i, i + 3, i + 2, i, i + 2, i + 1 });
        }

        /// <summary>A quad that shows one part of a picture (0 to 1 each way) instead of a tiling surface.</summary>
        public void Picture(int sub, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Rect part)
        {
            Quad(sub, a, b, c, d);
            int i = _uv.Count - 4;
            _uv[i] = new Vector2(part.xMin, part.yMin);
            _uv[i + 1] = new Vector2(part.xMax, part.yMin);
            _uv[i + 2] = new Vector2(part.xMax, part.yMax);
            _uv[i + 3] = new Vector2(part.xMin, part.yMax);
        }

        public void Tri(int sub, Vector3 a, Vector3 b, Vector3 c)
        {
            int i = _v.Count;
            _v.Add(a);
            _v.Add(b);
            _v.Add(c);
            _uv.Add(Vector2.zero);
            _uv.Add(new Vector2(Vector3.Distance(a, b), 0));
            _uv.Add(new Vector2(Vector3.Distance(a, b) * 0.5f, Vector3.Distance(a, c)));
            _tris[sub].AddRange(new[] { i, i + 2, i + 1 });
        }

        public void Box(int sub, Vector3 centre, Vector3 size)
        {
            Vector3 e = size * 0.5f;
            Vector3 c = centre;
            Vector3 P(float x, float y, float z) => c + new Vector3(x * e.x, y * e.y, z * e.z);
            Quad(sub, P(1, -1, 1), P(-1, -1, 1), P(-1, 1, 1), P(1, 1, 1)); // +Z
            Quad(sub, P(-1, -1, -1), P(1, -1, -1), P(1, 1, -1), P(-1, 1, -1)); // -Z
            Quad(sub, P(1, -1, -1), P(1, -1, 1), P(1, 1, 1), P(1, 1, -1)); // +X
            Quad(sub, P(-1, -1, 1), P(-1, -1, -1), P(-1, 1, -1), P(-1, 1, 1)); // -X
            Quad(sub, P(-1, 1, -1), P(1, 1, -1), P(1, 1, 1), P(-1, 1, 1)); // +Y
            Quad(sub, P(1, -1, -1), P(-1, -1, -1), P(-1, -1, 1), P(1, -1, 1)); // -Y
        }

        int _windows = -1;
        int _seed;

        /// <summary>Gives every box of a part a number of its own in the second texture coordinate, for the shader that lights windows at night. A cube (the
        /// water tank on the roof) gets 0: it is no window.</summary>
        public void Windows(int sub, int seed)
        {
            _windows = sub;
            _seed = seed;
        }

        void Number(Mesh m)
        {
            if (_windows < 0 || _tris[_windows].Count == 0)
            {
                return;
            }

            var own = new Vector2[_v.Count];
            List<int> t = _tris[_windows];
            var rnd = new System.Random(_seed);
            for (int i = 0; i + 35 < t.Count; i += 36)
            {
                var b = new Bounds(_v[t[i]], Vector3.zero);
                for (int k = 0; k < 36; k++)
                {
                    b.Encapsulate(_v[t[i + k]]);
                }

                float n = Mathf.Min(b.size.x, b.size.z) > 0.5f ? 0f : 0.002f + 0.998f * (float)rnd.NextDouble();
                for (int k = 0; k < 36; k++)
                {
                    own[t[i + k]] = new Vector2(n, 0f);
                }
            }
            m.SetUVs(1, own);
        }

        // Where dirt gathers (shader OpenWorld/Weathered), in the third texture coordinate: metres over the ground, and metres under the top of its own piece,
        // from which the rain runs down. Every piece is four points or three, one after another.
        void Heights(Mesh m)
        {
            var own = new Vector2[_v.Count];
            foreach (List<int> part in _tris)
            {
                for (int i = 0; i + 2 < part.Count; i += 3)
                {
                    float top = Mathf.Max(_v[part[i]].y, Mathf.Max(_v[part[i + 1]].y, _v[part[i + 2]].y));
                    for (int k = i; k < i + 3; k++)
                    {
                        own[part[k]] = new Vector2(_v[part[k]].y, top - _v[part[k]].y);
                    }
                }
            }

            m.SetUVs(2, own);
        }

        /// <summary>Builds the mesh with only the parts that have something in them; <paramref name="used"/> says which.</summary>
        public Mesh Build(string name, out int[] used)
        {
            var keep = new List<int>();
            for (int i = 0; i < _tris.Length; i++)
            {
                if (_tris[i].Count > 0)
                {
                    keep.Add(i);
                }
            }

            used = keep.ToArray();
            Mesh m = Build(name);
            var parts = keep.ConvertAll(k => m.GetTriangles(k));
            m.subMeshCount = keep.Count;
            for (int i = 0; i < parts.Count; i++)
            {
                m.SetTriangles(parts[i], i);
            }

            return m;
        }

        public Mesh Build(string name)
        {
            var m = new Mesh { name = name, indexFormat = _v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(_v);
            m.SetUVs(0, _uv);
            m.subMeshCount = _tris.Length;
            for (int i = 0; i < _tris.Length; i++)
            {
                m.SetTriangles(_tris[i], i);
            }

            Number(m);
            Heights(m);
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }
    }
}
