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
    public static partial class MeshPacker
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

            return Smaller(m, n);
        }

        static Mesh Smaller(Mesh m, int n) => new Packing(m, n).Run();

        static void Layout(
            bool hasFacing,
            bool hasAlong,
            bool hasColour,
            int sets,
            out System.Collections.Generic.List<VertexAttributeDescriptor> how,
            out int stride
        )
        {
            how = new System.Collections.Generic.List<VertexAttributeDescriptor>
            {
                new(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            };
            stride = 12;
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
