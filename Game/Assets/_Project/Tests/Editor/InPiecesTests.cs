using System.Collections.Generic;
using System.Linq;
using Idukki.Editor.World;
using NUnit.Framework;
using UnityEngine;

namespace Idukki.Tests
{
    /// <summary>A long road is drawn in pieces, and nobody can see where it was cut.</summary>
    public sealed class InPiecesTests
    {
        static Mesh Strip(int rows)
        {
            var points = new List<Vector3>();
            var pictures = new List<Vector2>();
            var triangles = new List<int>();
            for (int i = 0; i < rows; i++)
            {
                float y = Mathf.Sin(i * 0.1f) * 3f;
                points.Add(new Vector3(-3f, y, i * 4f));
                points.Add(new Vector3(3f, y, i * 4f));
                pictures.Add(new Vector2(0f, i * 4f));
                pictures.Add(new Vector2(6f, i * 4f));
                if (i > 0)
                {
                    int a = i * 2 - 2;
                    triangles.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 });
                }
            }

            var mesh = new Mesh();
            mesh.SetVertices(points);
            mesh.SetUVs(0, pictures);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        [Test]
        public void AShortOneStaysAsItIs()
        {
            Mesh whole = Strip(20);
            Assert.AreSame(whole, InPieces.Of(whole).Single());
        }

        [Test]
        public void TheLongRoadIsAllThereInShortPiecesAndTheLightRunsOnOverEveryCut()
        {
            Mesh whole = Strip(500);
            List<Mesh> pieces = InPieces.Of(whole);
            Assert.That(pieces.Count, Is.InRange(15, 18), "two kilometres");
            Assert.AreEqual(whole.triangles.Length, pieces.Sum(p => p.triangles.Length), "no hole and nothing twice");
            var light = new Dictionary<Vector3, Vector3>();
            for (int i = 0; i < whole.vertexCount; i++)
            {
                light[whole.vertices[i]] = whole.normals[i];
            }

            foreach (Mesh piece in pieces)
            {
                Assert.LessOrEqual(piece.bounds.size.z, InPieces.Longest);
                Vector3[] points = piece.vertices;
                Vector3[] normals = piece.normals;
                Vector2[] pictures = piece.uv;
                Assert.AreEqual(points[0].z, points[1].z, "left and right lie beside each other as before");
                for (int i = 0; i < points.Length; i++)
                {
                    Assert.AreEqual(light[points[i]], normals[i], "the light at a cut");
                    Assert.AreEqual(points[i].z, pictures[i].y, 0.001f, "the picture at a cut");
                }
            }
        }
    }
}
