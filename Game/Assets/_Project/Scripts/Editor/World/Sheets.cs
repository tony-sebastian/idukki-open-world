using System.Linq;
using Idukki.Planning;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    /// <summary>Makes the engine's meshes of planned surfaces.</summary>
    public static class Sheets
    {
        const int MostForSmallNumbers = 65000;

        public static Mesh ToMesh(this Sheet sheet)
        {
            var mesh = new Mesh
            {
                indexFormat = sheet.Points.Count > MostForSmallNumbers ? IndexFormat.UInt32 : IndexFormat.UInt16,
                vertices = sheet.Points.ToArray(),
                uv = sheet.Picture.ToArray(),
                subMeshCount = sheet.Parts.Length,
            };
            for (int i = 0; i < sheet.Parts.Length; i++)
            {
                mesh.SetTriangles(sheet.Parts[i].ToArray(), i);
            }

            mesh.RecalculateNormals();
            if (sheet.Faces != null)
            {
                mesh.normals = mesh.normals.Select((n, i) => sheet.Faces[i] ?? n).ToArray();
            }

            if (sheet.Uneven)
            {
                mesh.RecalculateTangents();
            }

            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
