using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using StringComparison = System.StringComparison;

namespace Idukki.Tests
{
    /// <summary>The outer garment of a child lies outside the inner one, all the way round (P-0088; Tools/blender/go_round.py).</summary>
    public sealed class SchoolClothesTests
    {
        const int Round = 48;

        static int Turn(Vector3 p, float middle) =>
            Mathf.FloorToInt(Mathf.Repeat(Mathf.Atan2(p.y - middle, p.x) / (2f * Mathf.PI), 1f) * Round) % Round;

        static Vector3[] PointsOf(Mesh mesh, int part)
        {
            Vector3[] all = mesh.vertices;
            return new HashSet<int>(mesh.GetIndices(part)).Select(i => all[i]).ToArray();
        }

        [TestCase("Boy_School", 0, TestName = "HisShirtHangsOverHisTrousers")]
        [TestCase("Girl_School", 1, TestName = "HerSkirtGoesRoundHerShirt")]
        public void TheOuterGarmentIsOutside(string who, int outer)
        {
            string path = $"Assets/_Project/Art/Characters/People/{who}/SM_Character_{who}.fbx";
            Mesh clothes = AssetDatabase
                .LoadAllAssetsAtPath(path)
                .OfType<Mesh>()
                .First(m => m.name.StartsWith("Clothes", StringComparison.Ordinal)); // standing along its own z
            Vector3[] outside = PointsOf(clothes, outer);
            Vector3[] inside = PointsOf(clothes, 1 - outer);
            float middle = outside.Select(p => p.y).OrderBy(y => y).ElementAt(outside.Length / 2);
            float low = Mathf.Max(outside.Min(p => p.z), inside.Min(p => p.z));
            float high = Mathf.Min(outside.Max(p => p.z), inside.Max(p => p.z));
            int looked = 0;
            int through = 0;
            foreach (Vector3 p in inside.Where(p => p.z > low && p.z < high))
            {
                int turn = Turn(p, middle);
                float[] over = outside
                    .Where(q => Mathf.Abs(q.z - p.z) < 0.03f && Turn(q, middle) == turn)
                    .Select(q => new Vector2(q.x, q.y - middle).magnitude)
                    .ToArray();
                if (over.Length == 0)
                {
                    continue;
                }

                looked++;
                through += new Vector2(p.x, p.y - middle).magnitude > over.Max() ? 1 : 0;
            }

            Assert.Greater(looked, 50, "the two lie over one another somewhere");
            Assert.LessOrEqual(through, looked / 50, $"{who}: {through} of {looked} points of the inner garment are outside the outer one");
        }
    }
}
