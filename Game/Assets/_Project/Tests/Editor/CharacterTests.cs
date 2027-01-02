using System.Collections.Generic;
using System.Linq;
using Idukki.Editor.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using StringComparison = System.StringComparison;

namespace Idukki.Tests
{
    /// <summary>
    /// A person must look like a person when animated. Bones can be perfectly placed while the skin drawn over them is torn to
    /// ribbons (a model exported with the wrong settings does exactly that), so this measures the skin itself: posed by a real clip,
    /// every part of it must lie close to the skeleton, and the whole must be the size and shape of a standing adult.
    /// </summary>
    public sealed partial class CharacterTests
    {
        static string Who => Cast.Player;
        private static readonly string[] searchInFolders = new[] { "Assets/_Project/Generated/Characters" };

        static (Bounds bounds, float farthest, string farthestPart) SkinUnder(string clipName, params string[] notWorn)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Cast.Model(Who));
            Assert.IsNotNull(model, "character model");
            Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(Cast.Model(Who)).OfType<Avatar>().FirstOrDefault();
            Assert.IsTrue(avatar && avatar.isValid && avatar.isHuman, "a valid Humanoid avatar");
            AnimationClip clip = AssetDatabase
                .LoadAllAssetsAtPath(Cast.Movements + "ANIM_Human_" + clipName + ".fbx")
                .OfType<AnimationClip>()
                .First(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal));
            var person = Object.Instantiate(model);
            var animator = person.GetComponent<Animator>();
            if (!animator)
            {
                animator = person.AddComponent<Animator>();
            }

            animator.avatar = avatar;
            try
            {
                AnimationMode.StartAnimationMode();
                AnimationMode.BeginSampling();
                AnimationMode.SampleAnimationClip(person, clip, clip.length * 0.4f);
                AnimationMode.EndSampling();
                var bones = new List<(Vector3 a, Vector3 b)>();
                foreach (SkinnedMeshRenderer part in person.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    foreach (Transform bone in part.bones)
                    {
                        if (bone && bone.parent)
                        {
                            bones.Add((bone.parent.position, bone.position));
                        }
                    }
                }

                var all = new Bounds();
                bool first = true;
                float farthest = 0f;
                string where = "";
                foreach (SkinnedMeshRenderer part in person.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    MeasurePart(part, notWorn, clipName, ref first, ref all, bones, ref farthest, ref where);
                }
                return (all, farthest, where);
            }
            finally
            {
                AnimationMode.StopAnimationMode();
                Object.DestroyImmediate(person);
            }
        }

        static void MeasurePart(
            SkinnedMeshRenderer part,
            string[] notWorn,
            string clipName,
            ref bool first,
            ref Bounds all,
            List<(Vector3 a, Vector3 b)> bones,
            ref float farthest,
            ref string where
        )
        {
            if (notWorn.Contains(part.name))
            {
                return;
            }
            // What is shaped for his lap is worn, and measured, only while he sits; standing in it, it would stick out before him.
            if (part.name.EndsWith("Sits", StringComparison.Ordinal) && clipName != "Drive")
            {
                return;
            }

            var baked = new Mesh();
            part.BakeMesh(baked, true);
            Vector3[] vertices = baked.vertices;
            Matrix4x4 toWorld = part.transform.localToWorldMatrix;
            for (int i = 0; i < vertices.Length; i += 9)
            {
                Vector3 p = toWorld.MultiplyPoint3x4(vertices[i]);
                if (first)
                {
                    all = new Bounds(p, Vector3.zero);
                    first = false;
                }
                else
                {
                    all.Encapsulate(p);
                }

                float nearest = float.MaxValue;
                foreach ((Vector3 a, Vector3 b) in bones)
                {
                    Vector3 ab = b - a;
                    float t = ab.sqrMagnitude < 1e-8f ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
                    nearest = Mathf.Min(nearest, (p - (a + ab * t)).sqrMagnitude);
                }
                nearest = Mathf.Sqrt(nearest);
                if (nearest > farthest)
                {
                    farthest = nearest;
                    where = part.name;
                }
            }
            Object.DestroyImmediate(baked);
        }

        [Test]
        public void StandingTheSkinFollowsTheSkeletonAndIsAPersonsSize()
        {
            (Bounds bounds, float farthest, string part) = SkinUnder("Idle");
            Assert.Less(
                farthest,
                0.22f,
                $"some of the skin ({part}) is {farthest:0.00} m from the nearest bone: the model's skin is not bound to its skeleton as exported"
            );
            Assert.That(bounds.size.y, Is.InRange(1.5f, 1.85f), "height");
            Assert.Less(bounds.size.x, 1.0f, "width with the arms down");
            Assert.Less(bounds.size.z, 0.8f, "depth");
        }

        [Test]
        public void StandingStillTheArmsHangAtTheSides()
        {
            // The clip is of a man standing with his arms down. If the game shows anything else, the movement is being carried over to the body wrongly.
            string path = AssetDatabase.FindAssets($"PF_Character_{Who} t:Prefab").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault();
            Assert.IsNotNull(path, "the generated character prefab");
            var person = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            var animator = person.GetComponent<Animator>();
            AnimationClip clip = AssetDatabase
                .LoadAllAssetsAtPath(Cast.Movements + "ANIM_Human_Idle.fbx")
                .OfType<AnimationClip>()
                .First(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal));
            try
            {
                AnimationMode.StartAnimationMode();
                AnimationMode.BeginSampling();
                AnimationMode.SampleAnimationClip(person, clip, clip.length * 0.5f);
                AnimationMode.EndSampling();
                Vector3 hips = animator.GetBoneTransform(HumanBodyBones.Hips).position;
                foreach (HumanBodyBones hand in new[] { HumanBodyBones.LeftHand, HumanBodyBones.RightHand })
                {
                    Vector3 p =
                        person.transform.InverseTransformPoint(animator.GetBoneTransform(hand).position)
                        - person.transform.InverseTransformPoint(hips);
                    Assert.Less(p.y, 0.1f, $"{hand} is raised above the hips: {p}");
                    Assert.Less(Mathf.Abs(p.z), 0.22f, $"{hand} is held out in front or behind: {p}");
                    Assert.That(Mathf.Abs(p.x), Is.InRange(0.12f, 0.45f), $"{hand} is not at the side: {p}");
                }
            }
            finally
            {
                AnimationMode.StopAnimationMode();
                Object.DestroyImmediate(person);
            }
        }

        [Test]
        public void EveryPartOfThePersonInTheGameIsInsideItsCullingBox()
        {
            // A part outside its box disappears when the camera stops looking at the box: the driver's arms did, seen from the driver's seat.
            string path = AssetDatabase.FindAssets($"PF_Character_{Who} t:Prefab").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault();
            Assert.IsNotNull(path, "the generated character prefab");
            var person = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            try
            {
                foreach (string clipName in new[] { "Idle", "Walk", "Run", "Drive" })
                {
                    AnimationClip clip = AssetDatabase
                        .LoadAllAssetsAtPath(Cast.Movements + "ANIM_Human_" + clipName + ".fbx")
                        .OfType<AnimationClip>()
                        .First(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal));
                    AnimationMode.StartAnimationMode();
                    AnimationMode.BeginSampling();
                    AnimationMode.SampleAnimationClip(person, clip, clip.length * 0.4f);
                    AnimationMode.EndSampling();
                    foreach (SkinnedMeshRenderer part in person.GetComponentsInChildren<SkinnedMeshRenderer>())
                    {
                        var baked = new Mesh();
                        part.BakeMesh(baked, true);
                        Bounds box = part.bounds;
                        box.Expand(0.02f);
                        Matrix4x4 toWorld = part.transform.localToWorldMatrix;
                        Vector3[] vertices = baked.vertices;
                        for (int i = 0; i < vertices.Length; i += 7)
                        {
                            Vector3 p = toWorld.MultiplyPoint3x4(vertices[i]);
                            if (!box.Contains(p))
                            {
                                Assert.Fail($"{clipName}: part of {part.name} at {p} is outside its culling box {box}");
                            }
                        }
                        Object.DestroyImmediate(baked);
                    }
                    AnimationMode.StopAnimationMode();
                }
            }
            finally
            {
                if (AnimationMode.InAnimationMode())
                {
                    AnimationMode.StopAnimationMode();
                }

                Object.DestroyImmediate(person);
            }
        }

        [Test]
        public void WalkingAndSittingTheSkinStillFollowsTheSkeleton()
        {
            foreach (string clip in new[] { "Walk", "Run", "Drive" })
            {
                // Nobody runs in a mundu let down to the ankle: the cloth between two legs a stride apart is far from both. He folds it up
                // first (People.Mundu), so at a run it is the folded mundu that is measured. Nor does he run in the one that tank and seat have pushed up.
                (Bounds bounds, float farthest, string part) = SkinUnder(
                    clip,
                    clip == "Run" ? new[] { "MunduDown", "MunduAstride" } : System.Array.Empty<string>()
                );
                Assert.Less(farthest, 0.22f, $"{clip}: some of the skin ({part}) is {farthest:0.00} m from the nearest bone");
                Assert.Less(bounds.size.y, 1.9f, clip + ": height");
            }
        }

        [Test]
        public void TheShapesABladeMeetsLieOnThePersonFromHeadToFoot()
        {
            int people = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", searchInFolders))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (
                    !prefab.TryGetComponent(out OpenWorld.People.Person _)
                    || !prefab.TryGetComponent(out Animator animator)
                    || !animator.isHuman
                )
                {
                    continue;
                }

                GameObject he = Object.Instantiate(prefab);
                try
                {
                    people++;
                    var posts = new List<OpenWorld.Rules.Combat.BladePost>();
                    new OpenWorld.People.BodyShape(he.GetComponent<Animator>()).AddTo(posts, 0, false);
                    float top = posts.Max(p => Mathf.Max(p.A.Y, p.B.Y) + p.Radius) - he.transform.position.y;
                    float low = posts.Min(p => Mathf.Min(p.A.Y, p.B.Y) - p.Radius) - he.transform.position.y;
                    float tall = he.GetComponentsInChildren<SkinnedMeshRenderer>().Max(High) - he.transform.position.y;
                    Assert.AreEqual(12, posts.Count, prefab.name);
                    Assert.That(top, Is.InRange(tall - 0.05f, tall + 0.05f), prefab.name + ": the crown of the head");
                    Assert.Less(low, 0.12f, prefab.name + ": down to the ankles");
                    Assert.IsTrue(
                        posts.All(p => (p.A - p.B).Length() is > 0.03f and < 0.8f),
                        prefab.name + ": no piece is missing or lies across him"
                    );
                }
                finally
                {
                    Object.DestroyImmediate(he);
                }
            }

            if (people == 0)
            {
                Assert.Ignore("nobody has been made here");
            }

            float High(SkinnedMeshRenderer part)
            {
                var now = new Mesh();
                part.BakeMesh(now, true);
                float high = now.vertices.Length == 0 ? 0f : now.vertices.Max(v => part.transform.TransformPoint(v).y);
                Object.DestroyImmediate(now);
                return high;
            }
        }
    }
}
