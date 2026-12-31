using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.Art
{
    public static partial class MeshPacker
    {
        sealed class Packing
        {
            readonly Mesh _m;
            readonly int _n;
            NativeArray<uint> _all;
            int _k;

            public Packing(Mesh m, int n)
            {
                _m = m;
                _n = n;
            }

            public Mesh Run()
            {
                return Pack();
            }

            static bool AreColours(Color[] colour) =>
                System.Array.TrueForAll(colour, c => Mathf.Min(c.r, c.g, c.b, c.a) >= 0f && Mathf.Max(c.r, c.g, c.b, c.a) <= 1f);

            /// <summary>The texture positions, or no: sets with gaps, or not of two numbers, are left as they are.</summary>
            bool ReadUvs(System.Collections.Generic.List<Vector2>[] uvs, out int sets)
            {
                sets = 0;
                for (int i = 0; i < 4; i++)
                {
                    if (!_m.HasVertexAttribute(VertexAttribute.TexCoord0 + i))
                    {
                        continue;
                    }

                    if (_m.GetVertexAttributeDimension(VertexAttribute.TexCoord0 + i) != 2 || i != sets)
                    {
                        return false;
                    }

                    _m.GetUVs(i, uvs[i] = new System.Collections.Generic.List<Vector2>());
                    sets++;
                }
                return true;
            }

            void Fill(
                Vector3[] at,
                Vector3[] facing,
                Vector4[] along,
                Color[] colour,
                System.Collections.Generic.List<Vector2>[] uvs,
                int sets
            )
            {
                for (int v = 0; v < _n; v++)
                {
                    Put(at[v].x);
                    Put(at[v].y);
                    Put(at[v].z);
                    if (facing != null)
                    {
                        _all[_k++] = Signed(facing[v].x, facing[v].y, facing[v].z, 0f);
                    }

                    if (along != null)
                    {
                        _all[_k++] = Signed(along[v].x, along[v].y, along[v].z, along[v].w);
                    }

                    if (colour != null)
                    {
                        Color32 c = colour[v];
                        _all[_k++] = (uint)(c.r | c.g << 8 | c.b << 16 | c.a << 24);
                    }
                    for (int i = 0; i < sets; i++)
                    {
                        Put(uvs[i][v].x);
                        Put(uvs[i][v].y);
                    }
                }
            }

            Mesh Pack()
            {
                Vector3[] at = _m.vertices;
                Vector3[] facing = _m.normals;
                Vector4[] along = _m.tangents;
                Color[] colour = _m.colors;
                bool hasFacing = facing.Length == _n;
                bool hasAlong = along.Length == _n;
                bool hasColour = colour.Length == _n;
                if (!hasFacing && !hasColour)
                {
                    return _m;
                }

                if (hasColour && !AreColours(colour))
                {
                    return _m; // not colours but numbers of some other kind: left as they are
                }

                var uvs = new System.Collections.Generic.List<Vector2>[4];
                Bounds b = _m.bounds;
                if (!ReadUvs(uvs, out int sets))
                {
                    return _m;
                }

                Layout(
                    hasFacing,
                    hasAlong,
                    hasColour,
                    sets,
                    out System.Collections.Generic.List<VertexAttributeDescriptor> how,
                    out int stride
                );
                _all = new NativeArray<uint>(_n * stride / 4, Allocator.Temp);
                _k = 0;
                Fill(at, hasFacing ? facing : null, hasAlong ? along : null, hasColour ? colour : null, uvs, sets);
                _m.SetVertexBufferParams(_n, how.ToArray());
                _m.SetVertexBufferData(_all, 0, 0, _all.Length, 0, MeshUpdateFlags.DontRecalculateBounds);
                _m.bounds = b;
                _all.Dispose();
                return _m;
            }

            void Put(float f) => _all[_k++] = (uint)System.BitConverter.SingleToInt32Bits(f);
        }
    }
}
