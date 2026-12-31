using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.Art
{
    /// <summary>
    /// Makes a finished mesh of the world lighter without a difference one could see: directions and colours in 8 bits instead of 32 (a direction is off by
    /// less than half a degree), positions and picture coordinates as they are.
    /// The importer calls it for everything it stores; what is packed is no longer kept a second time in ordinary memory while the game runs. Weigh it with
    /// Build/WorldWeight.
    /// </summary>
    public static class MeshPacker
    {
        public static Mesh Pack(Mesh m)
        {
            if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android)
            {
                return m; // on the owner's phone the roads shone in patches, their directions spoilt (P-0068)
            }

            int n = m.vertexCount;
            if (n == 0 || m.boneWeights.Length > 0 || m.blendShapeCount > 0)
            {
                return m;
            }

            Vector3[] at = m.vertices;
            Vector3[] facing = m.normals;
            Vector4[] along = m.tangents;
            Color[] colour = m.colors;
            bool hasFacing = facing.Length == n;
            bool hasAlong = along.Length == n;
            bool hasColour = colour.Length == n;
            if (!hasFacing && !hasColour)
            {
                return m;
            }

            if (hasColour)
            {
                foreach (Color c in colour)
                {
                    if (c.r < 0f || c.g < 0f || c.b < 0f || c.a < 0f || c.r > 1f || c.g > 1f || c.b > 1f || c.a > 1f)
                    {
                        hasColour = false;
                        break;
                    } // not a colour but numbers of some other kind: left as they are
                }
            }

            if (colour.Length == n && !hasColour)
            {
                return m;
            }

            var uvs = new System.Collections.Generic.List<Vector2>[4];
            Bounds b = m.bounds;
            int sets = 0;
            for (int i = 0; i < 4; i++)
            {
                if (!m.HasVertexAttribute(VertexAttribute.TexCoord0 + i))
                {
                    continue;
                }

                if (m.GetVertexAttributeDimension(VertexAttribute.TexCoord0 + i) != 2 || i != sets)
                {
                    return m;
                }

                m.GetUVs(i, uvs[i] = new System.Collections.Generic.List<Vector2>());
                sets++;
            }
            var how = new System.Collections.Generic.List<VertexAttributeDescriptor>
            {
                new(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            };
            int stride = 12;
            if (hasFacing)
            {
                how.Add(new(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4));
                stride += 4;
            }
            if (hasAlong)
            {
                how.Add(new(VertexAttribute.Tangent, VertexAttributeFormat.SNorm8, 4));
                stride += 4;
            }
            if (hasColour)
            {
                how.Add(new(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4));
                stride += 4;
            }
            for (int i = 0; i < sets; i++)
            {
                how.Add(new(VertexAttribute.TexCoord0 + i, VertexAttributeFormat.Float32, 2));
                stride += 8;
            }
            var all = new NativeArray<uint>(n * stride / 4, Allocator.Temp);
            int k = 0;
            for (int v = 0; v < n; v++)
            {
                Put(at[v].x);
                Put(at[v].y);
                Put(at[v].z);
                if (hasFacing)
                {
                    all[k++] = Signed(facing[v].x, facing[v].y, facing[v].z, 0f);
                }

                if (hasAlong)
                {
                    all[k++] = Signed(along[v].x, along[v].y, along[v].z, along[v].w);
                }

                if (hasColour)
                {
                    Color32 c = colour[v];
                    all[k++] = (uint)(c.r | c.g << 8 | c.b << 16 | c.a << 24);
                }
                for (int i = 0; i < sets; i++)
                {
                    Put(uvs[i][v].x);
                    Put(uvs[i][v].y);
                }
            }
            m.SetVertexBufferParams(n, how.ToArray());
            m.SetVertexBufferData(all, 0, 0, all.Length, 0, MeshUpdateFlags.DontRecalculateBounds);
            m.bounds = b;
            all.Dispose();
            return m;
            void Put(float f) => all[k++] = (uint)System.BitConverter.SingleToInt32Bits(f);
        }

        /// <summary>Meshes of a finished square that nothing collides with are kept only on the graphics card while the game runs, not a second time in
        /// ordinary memory.</summary>
        public static void Release(GameObject square)
        {
            var solid = new System.Collections.Generic.HashSet<Mesh>();
            foreach (MeshCollider c in square.GetComponentsInChildren<MeshCollider>(true))
            {
                if (c.sharedMesh)
                {
                    solid.Add(c.sharedMesh);
                }
            }

            foreach (MeshFilter f in square.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh m = f.sharedMesh;
                if (!m || solid.Contains(m) || !AssetDatabase.GetAssetPath(m).Contains("/Tiles/") || !solid.Add(m))
                {
                    continue;
                }

                var s = new SerializedObject(m);
                s.FindProperty("m_IsReadable").boolValue = false;
                s.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static uint Signed(float x, float y, float z, float w)
        {
            static uint One(float f) => (uint)(byte)(sbyte)Mathf.RoundToInt(Mathf.Clamp(f, -1f, 1f) * 127f);
            return One(x) | One(y) << 8 | One(z) << 16 | One(w) << 24;
        }
    }
}
