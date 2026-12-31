using System.Collections.Generic;
using System.Linq;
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
    public sealed class CharacterTests
    {
        const string Dir = "Assets/_Project/Art/Characters/Human_A/";
        private static readonly string[] searchInFolders = new[] { "Assets/_Project/Generated/Characters" };

        static (Bounds bounds, float farthest, string farthestPart) SkinUnder(string clipName, string notWorn = null)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "SM_Character_Human_A.fbx");
            Assert.IsNotNull(model, "character model");
            Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(Dir + "SM_Character_Human_A.fbx").OfType<Avatar>().FirstOrDefault();
            Assert.IsTrue(avatar && avatar.isValid && avatar.isHuman, "a valid Humanoid avatar");
            AnimationClip clip = AssetDatabase
                .LoadAllAssetsAtPath(Dir + "Animations/ANIM_Human_" + clipName + ".fbx")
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
                    if (part.name == notWorn)
                    {
                        continue;
                    }
                    // What is shaped for his lap is worn, and measured, only while he sits; standing in it, it would stick out before him.
                    if (part.name.EndsWith("Sits", StringComparison.Ordinal) && clipName != "Drive")
                    {
                        continue;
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
                return (all, farthest, where);
            }
            finally
            {
                AnimationMode.StopAnimationMode();
                Object.DestroyImmediate(person);
            }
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
        public void TheMunduIsLetDownUnderTheShirtOrFoldedUpOverItAndClothesComeOff()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                Idukki.Editor.World.WorldBuild.Gen + "/Characters/PF_Character_Human_A.prefab"
            );
            if (!prefab)
            {
                Assert.Ignore("the world has not been imported");
            }

            var person = Object.Instantiate(prefab);
            try
            {
                var mundu = person.GetComponent<Idukki.People.Mundu>();
                Assert.IsNotNull(mundu, "the character wears a mundu");
                SkinnedMeshRenderer Part(string name) =>
                    person.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == name);
                SkinnedMeshRenderer up = Part("Mundu");
                SkinnedMeshRenderer down = Part("MunduDown");
                SkinnedMeshRenderer shirt = Part("Clothes");
                SkinnedMeshRenderer tucked = Part("ClothesTucked");
                bool Drawn(string name) => Part(name).gameObject.activeSelf;
                // His body is always drawn, without the faces that cloth covers (P-0070); his boxer too, but for a mundu to the ankle, which covers it whole.
                // Both take the shape pressed in by his clothes.
                mundu.Have(false, false);
                int whole = Part("Body").sharedMesh.triangles.Length;
                mundu.Have(true, true);
                void WholeAndPressedBy(string way)
                {
                    foreach (string name in new[] { "Body", "Head", "Boxer" })
                    {
                        SkinnedMeshRenderer part = Part(name);
                        Mesh mesh = part.sharedMesh;
                        Assert.AreEqual(
                            name != "Boxer" || way is not ("Mundu" or "MunduAndShirt"),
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
                Assert.IsTrue(!mundu.Folded && !Drawn("Mundu") && Drawn("MunduDown"), "he goes about with it let down");
                Assert.IsTrue(Drawn("Clothes") && !Drawn("ClothesTucked"), "let down, the shirt's tail is outside");
                WholeAndPressedBy("MunduAndShirt");
                mundu.Sit(true);
                Assert.IsTrue(Drawn("ClothesSits") && !Drawn("Clothes") && Drawn("MunduDown"), "sitting, the shirt's tail lies on his lap");
                mundu.Wear(true);
                Assert.IsTrue(
                    Drawn("MunduSits") && !Drawn("Mundu") && Drawn("ClothesTucked"),
                    "sitting with it folded, its front lies on his lap"
                );
                mundu.Sit(false);
                Assert.IsTrue(Drawn("MunduOverShirt") && !Drawn("Mundu") && !Drawn("MunduSits") && !Drawn("MunduDown"), "folded up");
                Assert.IsTrue(Drawn("ClothesTucked") && !Drawn("Clothes"), "folded up, the mundu is over the shirt");
                WholeAndPressedBy("ShirtAndMunduUp");
                mundu.Have(true, false);
                Assert.IsTrue(
                    Drawn("Mundu") && !Drawn("MunduOverShirt") && !Drawn("MunduBare") && !Drawn("Clothes") && !Drawn("ClothesTucked"),
                    "shirt off, the mundu still folded up"
                );
                WholeAndPressedBy("MunduUp");
                mundu.Wear(false);
                Assert.IsTrue(
                    Drawn("MunduBare") && !Drawn("MunduDown") && !Drawn("Mundu"),
                    "shirt off, let down: the mundu whole, tied at his waist"
                );
                WholeAndPressedBy("Mundu");
                mundu.Have(false, true);
                Assert.IsTrue(
                    !Drawn("Mundu") && !Drawn("MunduDown") && !Drawn("MunduBare") && Drawn("Clothes"),
                    "mundu off: the shirt hanging out over his boxer"
                );
                WholeAndPressedBy("Shirt");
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
                WholeAndPressedBy(null);
                Assert.Less(High(Part("Boxer")), High(up) - 0.01f, "the boxer lies below the mundu's waist and is not seen over it");
                mundu.Have(true, true);
                mundu.Wear(false);
                float High(SkinnedMeshRenderer r)
                {
                    var m = new Mesh();
                    r.BakeMesh(m, true);
                    float high = m.vertices.Max(v => r.transform.TransformPoint(v).y);
                    Object.DestroyImmediate(m);
                    return high;
                }
                float hem(SkinnedMeshRenderer r)
                {
                    var m = new Mesh();
                    r.BakeMesh(m, true);
                    float low = m.vertices.Min(v => r.transform.TransformPoint(v).y);
                    Object.DestroyImmediate(m);
                    return low;
                }
                Assert.Less(hem(down), 0.20f, "let down it reaches the ankle");
                mundu.Wear(true);
                Assert.Greater(hem(Part("MunduOverShirt")), 0.40f, "folded up it ends at the knee");
                mundu.Wear(false);
            }
            finally
            {
                Object.DestroyImmediate(person);
            }
        }

        [Test]
        public void StandingStillTheArmsHangAtTheSides()
        {
            // The clip is of a man standing with his arms down. If the game shows anything else, the movement is being carried over to the body wrongly.
            string path = AssetDatabase.FindAssets("PF_Character_Human_A t:Prefab").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault();
            Assert.IsNotNull(path, "the generated character prefab");
            var person = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            var animator = person.GetComponent<Animator>();
            AnimationClip clip = AssetDatabase
                .LoadAllAssetsAtPath(Dir + "Animations/ANIM_Human_Idle.fbx")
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

        static AnimationClip Clip(string name) =>
            AssetDatabase
                .LoadAllAssetsAtPath(Dir + "Animations/ANIM_Human_" + name + ".fbx")
                .OfType<AnimationClip>()
                .First(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal));

        [Test]
        public void EveryClipIsMeasuredAgainstTheCharactersOwnBody()
        {
            foreach (string name in new[] { "Idle", "Walk", "Jog", "Run", "Drive" })
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath(Dir + "Animations/ANIM_Human_" + name + ".fbx");
                Assert.AreEqual(
                    ModelImporterAvatarSetup.CopyFromOther,
                    importer.avatarSetup,
                    name + ": Unity guessed a body for this clip, which turns feet on their side and lifts them off the ground"
                );
            }
        }

        [Test]
        public void FeetStayInOnePieceInEveryClip()
        {
            // Unity's own measure of a joint: 1 is as far as it goes in a person. The run once had a foot at 3.3.
            foreach (string name in new[] { "Idle", "Walk", "Jog", "Run" })
            {
                foreach (EditorCurveBinding b in AnimationUtility.GetCurveBindings(Clip(name)))
                {
                    if (
                        b.propertyName.EndsWith("Foot Twist In-Out", StringComparison.Ordinal)
                        || b.propertyName.EndsWith("Lower Leg Twist In-Out", StringComparison.Ordinal)
                        || b.propertyName.EndsWith("Foot Up-Down", StringComparison.Ordinal)
                    )
                    {
                        foreach (Keyframe k in AnimationUtility.GetEditorCurve(Clip(name), b).keys)
                        {
                            Assert.Less(Mathf.Abs(k.value), 1.35f, $"{name}: {b.propertyName} at {k.time:0.00} s");
                        }
                    }
                }
            }
        }

        [Test]
        public void MovingFeetTouchTheGround()
        {
            string path = AssetDatabase.FindAssets("PF_Character_Human_A t:Prefab").Select(AssetDatabase.GUIDToAssetPath).First();
            var person = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            var animator = person.GetComponent<Animator>();
            float Toe() =>
                Mathf.Min(
                    animator.GetBoneTransform(HumanBodyBones.LeftToes).position.y,
                    animator.GetBoneTransform(HumanBodyBones.RightToes).position.y
                );
            try
            {
                float rest = Toe();
                foreach (string name in new[] { "Idle", "Walk", "Jog", "Run" })
                {
                    AnimationClip clip = Clip(name);
                    float lowest = 9f;
                    AnimationMode.StartAnimationMode();
                    for (int i = 0; i < 40; i++)
                    {
                        AnimationMode.BeginSampling();
                        AnimationMode.SampleAnimationClip(person, clip, clip.length * i / 40f);
                        AnimationMode.EndSampling();
                        lowest = Mathf.Min(lowest, Toe());
                    }
                    AnimationMode.StopAnimationMode();
                    Assert.That(
                        lowest - rest,
                        Is.InRange(-0.035f, 0.025f),
                        $"{name}: the lower foot never comes nearer the floor than this many metres from where it rests"
                    );
                }
            }
            finally
            {
                AnimationMode.StopAnimationMode();
                Object.DestroyImmediate(person);
            }
        }

        [Test]
        public void InEveryClipThePersonFacesTheWayTheGameSaysTheyFace()
        {
            // The actor faced whichever way the studio allowed; the clips are turned so the hips face forward. Otherwise the player walks north looking
            // north-east.
            string path = AssetDatabase.FindAssets("PF_Character_Human_A t:Prefab").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault();
            Assert.IsNotNull(path, "the generated character prefab");
            var person = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            var animator = person.GetComponent<Animator>();
            try
            {
                foreach (string clipName in new[] { "Idle", "Walk", "Run", "Drive" })
                {
                    AnimationClip clip = AssetDatabase
                        .LoadAllAssetsAtPath(Dir + "Animations/ANIM_Human_" + clipName + ".fbx")
                        .OfType<AnimationClip>()
                        .First(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal));
                    Vector3 across = Vector3.zero;
                    for (int i = 0; i < 8; i++)
                    {
                        AnimationMode.StartAnimationMode();
                        AnimationMode.BeginSampling();
                        AnimationMode.SampleAnimationClip(person, clip, clip.length * (i + 0.5f) / 8f);
                        AnimationMode.EndSampling();
                        Vector3 v = person.transform.InverseTransformVector(
                            animator.GetBoneTransform(HumanBodyBones.RightUpperLeg).position
                                - animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position
                        );
                        v.y = 0f;
                        across += v.normalized;
                        AnimationMode.StopAnimationMode();
                    }
                    Assert.Less(
                        Vector3.Angle(across, Vector3.right),
                        15f,
                        $"{clipName}: the hips face {Vector3.SignedAngle(Vector3.right, across, Vector3.up):0} degrees away from straight ahead"
                    );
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
        public void EveryPartOfThePersonInTheGameIsInsideItsCullingBox()
        {
            // A part outside its box disappears when the camera stops looking at the box: the driver's arms did, seen from the driver's seat.
            string path = AssetDatabase.FindAssets("PF_Character_Human_A t:Prefab").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault();
            Assert.IsNotNull(path, "the generated character prefab");
            var person = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            try
            {
                foreach (string clipName in new[] { "Idle", "Walk", "Run", "Drive" })
                {
                    AnimationClip clip = AssetDatabase
                        .LoadAllAssetsAtPath(Dir + "Animations/ANIM_Human_" + clipName + ".fbx")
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
        public void HandsHoldTheWheelAtNineAndThreeAndGoRoundWithItOnlySoFar()
        {
            Vector3 left = Idukki.Player.PlayerBody.Grip(true, 0f, 55f, 0.2f, 0.045f);
            Vector3 right = Idukki.Player.PlayerBody.Grip(false, 0f, 55f, 0.2f, 0.045f);
            Assert.AreEqual(-0.2f, left.x, 1e-4f);
            Assert.AreEqual(0.2f, right.x, 1e-4f);
            Assert.AreEqual(0f, left.y, 1e-4f);
            Assert.Less(left.z, 0f, "wrist on the driver's side of the rim");
            // A small turn to the right (clockwise for the driver): the left hand rises, the right hand drops.
            Vector3 l = Idukki.Player.PlayerBody.Grip(true, 30f, 55f, 0.2f, 0.045f),
                r = Idukki.Player.PlayerBody.Grip(false, 30f, 55f, 0.2f, 0.045f);
            Assert.Greater(l.y, 0.05f);
            Assert.Less(r.y, -0.05f);
            // A full lock: the hands stop where arms comfortably reach and never cross.
            Vector3 lockLeft = Idukki.Player.PlayerBody.Grip(true, 480f, 55f, 0.2f, 0.045f),
                lockRight = Idukki.Player.PlayerBody.Grip(false, 480f, 55f, 0.2f, 0.045f);
            Assert.Less(lockLeft.x, -0.1f);
            Assert.Greater(lockRight.x, 0.1f);
            Assert.AreEqual(lockLeft.y, Idukki.Player.PlayerBody.Grip(true, 55f, 55f, 0.2f, 0.045f).y, 1e-4f);
        }

        [Test]
        public void WalkingAndSittingTheSkinStillFollowsTheSkeleton()
        {
            foreach (string clip in new[] { "Walk", "Run", "Drive" })
            {
                // Nobody runs in a mundu let down to the ankle: the cloth between two legs a stride apart is far from both. He folds it up
                // first (People.Mundu), so at a run it is the folded mundu that is measured.
                (Bounds bounds, float farthest, string part) = SkinUnder(clip, clip == "Run" ? "MunduDown" : null);
                Assert.Less(farthest, 0.22f, $"{clip}: some of the skin ({part}) is {farthest:0.00} m from the nearest bone");
                Assert.Less(bounds.size.y, 1.9f, clip + ": height");
            }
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

        [Test]
        public void TheShapesABladeMeetsLieOnThePersonFromHeadToFoot()
        {
            int people = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", searchInFolders))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (
                    !prefab.TryGetComponent(out Idukki.People.Person _)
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
                    var posts = new List<Idukki.Rules.Combat.BladePost>();
                    new Idukki.People.BodyShape(he.GetComponent<Animator>()).AddTo(posts, 0, false);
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
