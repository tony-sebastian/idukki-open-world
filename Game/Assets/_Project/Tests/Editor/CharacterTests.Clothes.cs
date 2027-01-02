using System.Linq;
using Idukki.Editor.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using StringComparison = System.StringComparison;

namespace Idukki.Tests
{
    public sealed partial class CharacterTests
    {
        static SkinnedMeshRenderer Part(GameObject person, string name) =>
            person.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == name);

        static bool Drawn(GameObject person, string name) => Part(person, name).gameObject.activeSelf;

        static void WholeAndPressedBy(GameObject person, int whole, string way)
        {
            foreach (string name in new[] { "Body", "Head", "Boxer" })
            {
                SkinnedMeshRenderer part = Part(person, name);
                Mesh mesh = part.sharedMesh;
                Assert.AreEqual(
                    name != "Boxer" || !(way ?? "").Contains("Mundu"),
                    part.gameObject.activeSelf,
                    $"{name}, dressed in {way ?? "his boxer"}: drawn or not"
                );
                int shapes = 0;
                if (name == "Body" && way != null)
                {
                    Assert.Less(mesh.triangles.Length, whole, "under cloth there is no skin that could come through it");
                }

                for (int i = 0; i < mesh.blendShapeCount; i++)
                {
                    string shape = mesh.GetBlendShapeName(i);
                    if (!shape.Contains("Worn_"))
                    {
                        continue;
                    }

                    shapes++;
                    Assert.AreEqual(
                        way != null && shape.EndsWith("Worn_" + way, StringComparison.Ordinal) ? 100f : 0f,
                        part.GetBlendShapeWeight(i),
                        0.01f,
                        $"{name}, dressed in {way ?? "his boxer"}: {shape}"
                    );
                }
                Assert.AreEqual(5, shapes, name + " has a shape for each of the five ways he can be dressed");
            }
        }

        static float High(SkinnedMeshRenderer r)
        {
            var m = new Mesh();
            r.BakeMesh(m, true);
            float high = m.vertices.Max(v => r.transform.TransformPoint(v).y);
            Object.DestroyImmediate(m);
            return high;
        }

        static float Hem(SkinnedMeshRenderer r)
        {
            var m = new Mesh();
            r.BakeMesh(m, true);
            float low = m.vertices.Min(v => r.transform.TransformPoint(v).y);
            Object.DestroyImmediate(m);
            return low;
        }

        [Test]
        public void TheMunduIsLetDownUnderTheShirtOrFoldedUpOverItAndClothesComeOff()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Cast.Prefab(WorldBuild.Gen, Who));
            if (!prefab)
            {
                Assert.Ignore("the world has not been imported");
            }

            var person = Object.Instantiate(prefab);
            try
            {
                var mundu = person.GetComponent<Idukki.People.Mundu>();
                Assert.IsNotNull(mundu, "the character wears a mundu");
                SkinnedMeshRenderer up = Part(person, "Mundu");
                SkinnedMeshRenderer down = Part(person, "MunduDown");
                SkinnedMeshRenderer shirt = Part(person, "Clothes");
                SkinnedMeshRenderer tucked = Part(person, "ClothesTucked");
                // His body is always drawn, without the faces that cloth covers (P-0070); his boxer too, but for a mundu to the ankle, which covers it whole.
                // Both take the shape pressed in by his clothes.
                mundu.Have(false, false);
                int whole = Part(person, "Body").sharedMesh.triangles.Length;
                mundu.Have(true, true);
                BothOnHim(person, mundu, whole);
                OnePieceAfterAnother(person, mundu, whole);
                Assert.Less(
                    High(Part(person, "Boxer")),
                    High(up) - 0.01f,
                    "the boxer lies below the mundu's waist and is not seen over it"
                );
                mundu.Have(true, true);
                mundu.Wear(false);
                Assert.Less(Hem(down), 0.20f, "let down it reaches the ankle");
                mundu.Wear(true);
                Assert.Greater(Hem(Part(person, "MunduOverShirt")), 0.40f, "folded up it ends at the knee");
                mundu.Wear(false);
            }
            finally
            {
                Object.DestroyImmediate(person);
            }
        }

        static void OnePieceAfterAnother(GameObject person, People.Mundu mundu, int whole)
        {
            mundu.Have(true, false);
            Assert.IsTrue(
                Drawn(person, "Mundu")
                    && !Drawn(person, "MunduOverShirt")
                    && !Drawn(person, "MunduBare")
                    && !Drawn(person, "Clothes")
                    && !Drawn(person, "ClothesTucked"),
                "shirt off, the mundu still folded up"
            );
            WholeAndPressedBy(person, whole, "MunduUp");
            mundu.Wear(false);
            Assert.IsTrue(
                Drawn(person, "MunduBare") && !Drawn(person, "MunduDown") && !Drawn(person, "Mundu"),
                "shirt off, let down: the mundu whole, tied at his waist"
            );
            WholeAndPressedBy(person, whole, "Mundu");
            mundu.Have(false, true);
            Assert.IsTrue(
                !Drawn(person, "Mundu") && !Drawn(person, "MunduDown") && !Drawn(person, "MunduBare") && Drawn(person, "Clothes"),
                "mundu off: the shirt hanging out over his boxer"
            );
            WholeAndPressedBy(person, whole, "Shirt");
            mundu.Have(false, false);
            Assert.IsFalse(
                person
                    .GetComponentsInChildren<SkinnedMeshRenderer>(true)
                    .Any(r =>
                        (r.name.StartsWith("Mundu", StringComparison.Ordinal) || r.name.StartsWith("Clothes", StringComparison.Ordinal))
                        && r.gameObject.activeSelf
                    ),
                "in his boxer alone"
            );
            WholeAndPressedBy(person, whole, null);
        }

        static void BothOnHim(GameObject person, People.Mundu mundu, int whole)
        {
            Assert.IsTrue(!mundu.Folded && !Drawn(person, "Mundu") && Drawn(person, "MunduDown"), "he goes about with it let down");
            Assert.IsTrue(Drawn(person, "Clothes") && !Drawn(person, "ClothesTucked"), "let down, the shirt's tail is outside");
            WholeAndPressedBy(person, whole, "MunduAndShirt");
            mundu.Sit(true);
            Assert.IsTrue(
                Drawn(person, "ClothesSits") && !Drawn(person, "Clothes") && Drawn(person, "MunduDown"),
                "sitting, the shirt's tail lies on his lap"
            );
            mundu.Wear(true);
            Assert.IsTrue(
                Drawn(person, "MunduSits") && !Drawn(person, "Mundu") && Drawn(person, "ClothesTucked"),
                "sitting with it folded, its front lies on his lap"
            );
            mundu.Wear(false);
            mundu.Sit(true, astride: true);
            Assert.IsTrue(
                Drawn(person, "MunduAstride")
                    && !Drawn(person, "MunduSits")
                    && !Drawn(person, "MunduDown")
                    && Drawn(person, "ClothesTucked"),
                "astride, tank and seat have pushed it up over his thighs, though he wore it long"
            );
            mundu.Wear(true);
            mundu.Sit(false);
            Assert.IsTrue(
                Drawn(person, "MunduOverShirt") && !Drawn(person, "Mundu") && !Drawn(person, "MunduSits") && !Drawn(person, "MunduDown"),
                "folded up"
            );
            Assert.IsTrue(Drawn(person, "ClothesTucked") && !Drawn(person, "Clothes"), "folded up, the mundu is over the shirt");
            WholeAndPressedBy(person, whole, "ShirtAndMunduUp");
        }

        [Test]
        public void ClothThatMovesByItselfHasLegsToLieOn()
        {
            int found = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", searchInFolders))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                foreach (
                    Cloth cloth in prefab
                        .GetComponentsInChildren<Cloth>(true)
                        .Where(c => c.name.StartsWith("Mundu", StringComparison.Ordinal))
                )
                {
                    found++;
                    Assert.AreEqual(
                        4,
                        cloth.capsuleColliders.Count(c => c),
                        $"{prefab.name}, {cloth.name}: a capsule for each thigh and calf, or his legs come through (P-0070)"
                    );
                    Assert.GreaterOrEqual(
                        cloth.sphereColliders.Count(p => p.first && p.second),
                        3,
                        $"{prefab.name}, {cloth.name}: something from leg to leg"
                    );
                }
            }

            if (found == 0)
            {
                Assert.Ignore("no person has been made here");
            }
        }
    }
}
