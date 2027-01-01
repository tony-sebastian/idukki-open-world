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

        // P-0111: at the seams the two halves of his shirt ran over one another and folded back: a dark slit and a step in the hem.
        [Test]
        public void NoPieceOfHisHemIsFoldedOver()
        {
            Mesh clothes = AssetDatabase
                .LoadAllAssetsAtPath("Assets/_Project/Art/Characters/People/Boy_School/SM_Character_Boy_School.fbx")
                .OfType<Mesh>()
                .First(m => m.name.StartsWith("Clothes", StringComparison.Ordinal));
            Vector3[] at = clothes.vertices;
            int[] faces = clothes.GetTriangles(0);
            float middle = PointsOf(clothes, 0).Select(p => p.y).OrderBy(y => y).ElementAt(PointsOf(clothes, 0).Length / 2);
            float hem = PointsOf(clothes, 0).Min(p => p.z);
            int inwards = 0;
            int looked = 0;
            for (int i = 0; i < faces.Length; i += 3)
            {
                (Vector3 a, Vector3 b, Vector3 c) = (at[faces[i]], at[faces[i + 1]], at[faces[i + 2]]);
                Vector3 centre = (a + b + c) / 3f;
                Vector3 facing = Vector3.Cross(b - a, c - a);
                if (centre.z > hem + 0.04f || facing.sqrMagnitude < 1e-14f)
                {
                    continue;
                }

                looked++;
                inwards += Vector3.Dot(facing, new Vector3(centre.x, centre.y - middle, 0f)) < 0f ? 1 : 0;
            }

            Assert.Greater(looked, 50);
            Assert.That(Mathf.Min(inwards, looked - inwards), Is.LessThanOrEqualTo(1), $"{inwards} of {looked} face the other way");
        }
    }
}
