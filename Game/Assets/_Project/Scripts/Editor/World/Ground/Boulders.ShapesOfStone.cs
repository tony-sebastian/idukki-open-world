using System.Collections.Generic;
using OpenWorld.World;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class Boulders
    {
        sealed class ShapesOfStone
        {
            string _path;
            bool _first;

            public StoneField.Shape[] Run()
            {
                return MakeShapes();
            }

            StoneField.Shape[] MakeShapes()
            {
                _path = WorldBuild.Gen + "/Boulder_Shapes.asset";
                if (_shared != null && _shared[0].Near && AssetDatabase.LoadAssetAtPath<Object>(_path))
                {
                    return _shared;
                }

                Shapes();
                _shared = new StoneField.Shape[Kinds * Classes.Length];
                _first = true;
                for (int k = 0; k < Kinds; k++)
                {
                    Mesh body = Keep(Plain(_coarse[k]), "Body_" + k);
                    for (int c = 0; c < Classes.Length; c++)
                    {
                        bool little = c == 0;
                        _shared[c * Kinds + k] = new StoneField.Shape
                        {
                            Near = Keep(Sized(little ? _pebble[k] : _fine[k], Classes[c]), $"Near_{k}_{c}"),
                            Far = Keep(Sized(little ? _pebble[k] : _coarse[k], Classes[c]), $"Far_{k}_{c}"),
                            Body = body,
                        };
                    }
                }
                AssetDatabase.SaveAssets();
                return _shared;
            }

            Mesh Keep(Mesh m, string name)
            {
                m.name = name;
                if (_first)
                {
                    AssetDatabase.DeleteAsset(_path);
                    AssetDatabase.CreateAsset(m, _path);
                    _first = false;
                }
                else
                {
                    AssetDatabase.AddObjectToAsset(m, _path);
                }

                return m;
            }

            static Mesh Sized(Mesh from, float size)
            {
                Vector3[] v = from.vertices;
                Vector3[] n = from.normals;
                var uv = new Vector2[v.Length];
                for (int i = 0; i < v.Length; i++)
                {
                    Vector3 l = v[i] * size;
                    Vector3 a = new Vector3(Mathf.Abs(n[i].x), Mathf.Abs(n[i].y), Mathf.Abs(n[i].z));
                    uv[i] =
                        a.y > a.x && a.y > a.z ? new Vector2(l.x, l.z)
                        : a.x > a.z ? new Vector2(l.z, l.y)
                        : new Vector2(l.x, l.y);
                }
                var m = new Mesh
                {
                    vertices = v,
                    normals = n,
                    uv = uv,
                    triangles = from.triangles,
                };
                m.RecalculateTangents();
                m.RecalculateBounds();
                return m;
            }

            // The body needs no seams and no pattern: every corner once.
            static Mesh Plain(Mesh from)
            {
                var at = new Dictionary<Vector3Int, int>();
                var v = new List<Vector3>();
                Vector3[] old = from.vertices;
                var to = new int[old.Length];
                for (int i = 0; i < old.Length; i++)
                {
                    Vector3Int k = Vector3Int.RoundToInt(old[i] * 2000f);
                    if (!at.TryGetValue(k, out to[i]))
                    {
                        at[k] = to[i] = v.Count;
                        v.Add(old[i]);
                    }
                }
                int[] t = from.triangles;
                for (int i = 0; i < t.Length; i++)
                {
                    t[i] = to[t[i]];
                }

                var m = new Mesh();
                m.SetVertices(v);
                m.SetTriangles(t, 0);
                m.RecalculateBounds();
                return m;
            }
        }
    }
}
