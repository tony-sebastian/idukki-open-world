using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Idukki.Tests
{
    /// <summary>Every tree carries in its points which limb they belong to and where that limb joins the trunk (Art/Shaders/IdukkiTreeShape.hlsl).</summary>
    public sealed class TreeShapeTests
    {
        const string Models = "Assets/_Project/Art/Vegetation/Models";

        static IEnumerable<string> Trees() => Directory.GetFiles(Models, "SM_Tree_*.fbx").Select(p => p.Replace('\\', '/')).OrderBy(p => p);

        static float FromEdge(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 along = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, along) / Mathf.Max(along.sqrMagnitude, 1e-8f));
            return Vector3.Distance(p, a + along * t);
        }

        [TestCaseSource(nameof(Trees))]
        public void ItsLimbsTurnWhereTheyGrow(string path)
        {
            Mesh tree = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentInChildren<MeshFilter>().sharedMesh;
            Vector3[] points = tree.vertices;
            Vector2[] flat = tree.uv2;
            Vector2[] rest = tree.uv3;
            Assert.AreEqual(points.Length, flat.Length, "no joints: made with an old Tools/blender/make_trees.py");
            Assert.AreEqual(points.Length, rest.Length, "no numbers of limbs");
            List<IGrouping<int, int>> limbs = Enumerable.Range(0, points.Length).GroupBy(i => Mathf.RoundToInt(rest[i].y)).ToList();
            Assert.IsTrue(limbs.All(l => l.Key >= 1), "a point belongs to no part");
            Assert.Greater(limbs.Count(l => l.Key >= 2), 5, "so few limbs make no difference");
            int[] corners = tree.triangles;

            // To an edge and not to a point: the foot of a leaf or a frond is the middle of its lowest edge.
            float FromTheNearestEdge(Vector3 joint, int number) =>
                Enumerable
                    .Range(0, corners.Length)
                    .Where(k => Mathf.RoundToInt(rest[corners[k]].y) == number)
                    .Min(k => FromEdge(joint, points[corners[k]], points[corners[k % 3 == 2 ? k - 2 : k + 1]]));

            foreach (IGrouping<int, int> limb in limbs.Where(l => l.Key >= 2))
            {
                Vector3 Joint(int i) => new Vector3(flat[i].x, rest[i].x, flat[i].y);
                Vector3 joint = Joint(limb.First());
                Assert.IsTrue(limb.All(i => (Joint(i) - joint).sqrMagnitude < 1e-4f), $"limb {limb.Key} has one joint");
                Assert.Less(FromTheNearestEdge(joint, limb.Key), 0.6f, $"limb {limb.Key} begins at its joint");
            }
        }
    }
}
