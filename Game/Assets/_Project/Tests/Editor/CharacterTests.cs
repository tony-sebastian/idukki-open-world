using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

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

        static (Bounds bounds, float farthest, string farthestPart) SkinUnder(string clipName, string notWorn = null)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "SM_Character_Human_A.fbx"); Assert.IsNotNull(model, "character model");
            Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(Dir + "SM_Character_Human_A.fbx").OfType<Avatar>().FirstOrDefault(); Assert.IsTrue(avatar && avatar.isValid && avatar.isHuman, "a valid Humanoid avatar");
            AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(Dir + "Animations/ANIM_Human_" + clipName + ".fbx").OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));
            var person = Object.Instantiate(model); var animator = person.GetComponent<Animator>(); if (!animator) animator = person.AddComponent<Animator>(); animator.avatar = avatar;
            try
            {
                AnimationMode.StartAnimationMode(); AnimationMode.BeginSampling(); AnimationMode.SampleAnimationClip(person, clip, clip.length * 0.4f); AnimationMode.EndSampling();
                var bones = new List<(Vector3 a, Vector3 b)>();
                foreach (SkinnedMeshRenderer part in person.GetComponentsInChildren<SkinnedMeshRenderer>()) foreach (Transform bone in part.bones) if (bone && bone.parent) bones.Add((bone.parent.position, bone.position));
                var all = new Bounds(); bool first = true; float farthest = 0f; string where = "";
                foreach (SkinnedMeshRenderer part in person.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if (part.name == notWorn) continue;
                    var baked = new Mesh(); part.BakeMesh(baked, true); Vector3[] vertices = baked.vertices; Matrix4x4 toWorld = part.transform.localToWorldMatrix;
                    for (int i = 0; i < vertices.Length; i += 9)
                    {
                        Vector3 p = toWorld.MultiplyPoint3x4(vertices[i]); if (first) { all = new Bounds(p, Vector3.zero); first = false; } else all.Encapsulate(p);
                        float nearest = float.MaxValue;
                        foreach ((Vector3 a, Vector3 b) in bones) { Vector3 ab = b - a; float t = ab.sqrMagnitude < 1e-8f ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude); nearest = Mathf.Min(nearest, (p - (a + ab * t)).sqrMagnitude); }
                        nearest = Mathf.Sqrt(nearest); if (nearest > farthest) { farthest = nearest; where = part.name; }
                    }
                    Object.DestroyImmediate(baked);
                }
                return (all, farthest, where);
            }
            finally { AnimationMode.StopAnimationMode(); Object.DestroyImmediate(person); }
        }

        [Test] public void StandingTheSkinFollowsTheSkeletonAndIsAPersonsSize()
        {
            (Bounds bounds, float farthest, string part) = SkinUnder("Idle");
            Assert.Less(farthest, 0.22f, $"some of the skin ({part}) is {farthest:0.00} m from the nearest bone: the model's skin is not bound to its skeleton as exported");
            Assert.That(bounds.size.y, Is.InRange(1.5f, 1.85f), "height"); Assert.Less(bounds.size.x, 1.0f, "width with the arms down"); Assert.Less(bounds.size.z, 0.8f, "depth");
        }

        [Test] public void TheMunduIsLetDownUnderTheShirtOrFoldedUpOverItAndClothesComeOff()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Idukki.Editor.World.WorldBuild.Gen + "/Characters/PF_Character_Human_A.prefab"); if (!prefab) Assert.Ignore("the world has not been imported");
            var person = Object.Instantiate(prefab);
            try
            {
                var mundu = person.GetComponent<Idukki.People.Mundu>(); Assert.IsNotNull(mundu, "the character wears a mundu");
                SkinnedMeshRenderer Part(string name) => person.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == name);
                SkinnedMeshRenderer up = Part("Mundu"), down = Part("MunduDown"), shirt = Part("Clothes"), tucked = Part("ClothesTucked");
                bool On(string start) => person.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.name.StartsWith(start)).All(r => r.gameObject.activeSelf);
                bool Off(string start) => person.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.name.StartsWith(start)).All(r => !r.gameObject.activeSelf);
                Assert.IsTrue(!mundu.Folded && !up.gameObject.activeSelf && down.gameObject.activeSelf, "he goes about with it let down"); Assert.IsFalse(Part("Legs").gameObject.activeSelf, "his legs are not drawn under it"); Assert.IsTrue(shirt.gameObject.activeSelf && !tucked.gameObject.activeSelf, "let down, the shirt's tail is outside");
                Assert.IsTrue(Off("Boxer") && Off("Chest"), "skin that cloth covers is not drawn");
                mundu.Wear(true); Assert.IsTrue(up.gameObject.activeSelf && !down.gameObject.activeSelf, "folded up"); Assert.IsTrue(tucked.gameObject.activeSelf && !shirt.gameObject.activeSelf, "folded up, the mundu is over the shirt"); Assert.IsTrue(Part("Legs").gameObject.activeSelf && Off("Boxer"), "knees and shins show, the rest does not");
                // Taken off, each shows what was under it: a chest, a boxer and whole legs.
                mundu.Have(true, false); Assert.IsTrue(On("Chest") && !shirt.gameObject.activeSelf && !tucked.gameObject.activeSelf, "shirt off: his chest");
                Assert.IsTrue(up.gameObject.activeSelf && !Part("MunduBare").gameObject.activeSelf, "shirt off, the mundu still folded up");
                mundu.Wear(false); Assert.IsTrue(Part("MunduBare").gameObject.activeSelf && !down.gameObject.activeSelf && !up.gameObject.activeSelf, "shirt off, let down: the mundu whole, tied at his waist");
                mundu.Have(false, true); Assert.IsTrue(Part("Boxer").gameObject.activeSelf && Part("Legs").gameObject.activeSelf && !up.gameObject.activeSelf && !down.gameObject.activeSelf && shirt.gameObject.activeSelf, "mundu off: boxer and legs, the shirt hanging out");
                Assert.IsFalse(Part("BoxerTop").gameObject.activeSelf, "the top of the boxer stays under the shirt's tail");
                mundu.Have(false, false); Assert.IsTrue(On("Boxer") && On("Chest") && Off("Mundu") && Off("Clothes"), "in his boxer alone");
                {
                    // Nothing of him is missing between the chest and the cloth at his waist (seen through in the first film of 2026-12-30).
                    mundu.Have(true, false); mundu.Wear(false);
                    float Top(SkinnedMeshRenderer r) { var m = new Mesh(); r.BakeMesh(m, true); float high = m.vertices.Max(v => r.transform.TransformPoint(v).y); Object.DestroyImmediate(m); return high; }
                    float Bottom(SkinnedMeshRenderer r) { var m = new Mesh(); r.BakeMesh(m, true); float low = m.vertices.Min(v => r.transform.TransformPoint(v).y); Object.DestroyImmediate(m); return low; }
                    Assert.Greater(Top(Part("MunduBare")), Bottom(Part("Chest")) + 0.01f, "the mundu reaches up over the lower edge of his bare chest");
                }
                mundu.Have(true, true); mundu.Wear(false);
                float hem(SkinnedMeshRenderer r) { var m = new Mesh(); r.BakeMesh(m, true); float low = m.vertices.Min(v => r.transform.TransformPoint(v).y); Object.DestroyImmediate(m); return low; }
                Assert.Less(hem(down), 0.20f, "let down it reaches the ankle"); mundu.Wear(true); Assert.Greater(hem(up), 0.40f, "folded up it ends at the knee"); mundu.Wear(false);
            }
            finally { Object.DestroyImmediate(person); }
        }

        [Test] public void StandingStillTheArmsHangAtTheSides()
        {
            // The clip is of a man standing with his arms down. If the game shows anything else, the movement is being carried over to the body wrongly.
            string path = AssetDatabase.FindAssets("PF_Character_Human_A t:Prefab").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(); Assert.IsNotNull(path, "the generated character prefab");
            var person = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path)); var animator = person.GetComponent<Animator>();
            AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(Dir + "Animations/ANIM_Human_Idle.fbx").OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));
            try
            {
                AnimationMode.StartAnimationMode(); AnimationMode.BeginSampling(); AnimationMode.SampleAnimationClip(person, clip, clip.length * 0.5f); AnimationMode.EndSampling();
                Vector3 hips = animator.GetBoneTransform(HumanBodyBones.Hips).position;
                foreach (HumanBodyBones hand in new[] { HumanBodyBones.LeftHand, HumanBodyBones.RightHand })
                {
                    Vector3 p = person.transform.InverseTransformPoint(animator.GetBoneTransform(hand).position) - person.transform.InverseTransformPoint(hips);
                    Assert.Less(p.y, 0.1f, $"{hand} is raised above the hips: {p}"); Assert.Less(Mathf.Abs(p.z), 0.22f, $"{hand} is held out in front or behind: {p}"); Assert.That(Mathf.Abs(p.x), Is.InRange(0.12f, 0.45f), $"{hand} is not at the side: {p}");
                }
            }
            finally { AnimationMode.StopAnimationMode(); Object.DestroyImmediate(person); }
        }

        static AnimationClip Clip(string name) => AssetDatabase.LoadAllAssetsAtPath(Dir + "Animations/ANIM_Human_" + name + ".fbx").OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));

        [Test] public void EveryClipIsMeasuredAgainstTheCharactersOwnBody()
        {
            foreach (string name in new[] { "Idle", "Walk", "Jog", "Run", "Drive" })
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath(Dir + "Animations/ANIM_Human_" + name + ".fbx");
                Assert.AreEqual(ModelImporterAvatarSetup.CopyFromOther, importer.avatarSetup, name + ": Unity guessed a body for this clip, which turns feet on their side and lifts them off the ground");
            }
        }

        [Test] public void FeetStayInOnePieceInEveryClip()
        {
            // Unity's own measure of a joint: 1 is as far as it goes in a person. The run once had a foot at 3.3.
            foreach (string name in new[] { "Idle", "Walk", "Jog", "Run" })
                foreach (EditorCurveBinding b in AnimationUtility.GetCurveBindings(Clip(name)))
                    if (b.propertyName.EndsWith("Foot Twist In-Out") || b.propertyName.EndsWith("Lower Leg Twist In-Out") || b.propertyName.EndsWith("Foot Up-Down"))
                        foreach (Keyframe k in AnimationUtility.GetEditorCurve(Clip(name), b).keys) Assert.Less(Mathf.Abs(k.value), 1.35f, $"{name}: {b.propertyName} at {k.time:0.00} s");
        }

        [Test] public void MovingFeetTouchTheGround()
        {
            string path = AssetDatabase.FindAssets("PF_Character_Human_A t:Prefab").Select(AssetDatabase.GUIDToAssetPath).First(); var person = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path)); var animator = person.GetComponent<Animator>();
            float Toe() => Mathf.Min(animator.GetBoneTransform(HumanBodyBones.LeftToes).position.y, animator.GetBoneTransform(HumanBodyBones.RightToes).position.y);
            try
            {
                float rest = Toe();
                foreach (string name in new[] { "Idle", "Walk", "Jog", "Run" })
                {
                    AnimationClip clip = Clip(name); float lowest = 9f; AnimationMode.StartAnimationMode();
                    for (int i = 0; i < 40; i++) { AnimationMode.BeginSampling(); AnimationMode.SampleAnimationClip(person, clip, clip.length * i / 40f); AnimationMode.EndSampling(); lowest = Mathf.Min(lowest, Toe()); }
                    AnimationMode.StopAnimationMode(); Assert.That(lowest - rest, Is.InRange(-0.035f, 0.025f), $"{name}: the lower foot never comes nearer the floor than this many metres from where it rests");
                }
            }
            finally { AnimationMode.StopAnimationMode(); Object.DestroyImmediate(person); }
        }

        [Test] public void InEveryClipThePersonFacesTheWayTheGameSaysTheyFace()
        {
            // The actor faced whichever way the studio allowed; the clips are turned so the hips face forward. Otherwise the player walks north looking north-east.
            string path = AssetDatabase.FindAssets("PF_Character_Human_A t:Prefab").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(); Assert.IsNotNull(path, "the generated character prefab");
            var person = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path)); var animator = person.GetComponent<Animator>();
            try
            {
                foreach (string clipName in new[] { "Idle", "Walk", "Run", "Drive" })
                {
                    AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(Dir + "Animations/ANIM_Human_" + clipName + ".fbx").OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));
                    Vector3 across = Vector3.zero;
                    for (int i = 0; i < 8; i++)
                    {
                        AnimationMode.StartAnimationMode(); AnimationMode.BeginSampling(); AnimationMode.SampleAnimationClip(person, clip, clip.length * (i + 0.5f) / 8f); AnimationMode.EndSampling();
                        Vector3 v = person.transform.InverseTransformVector(animator.GetBoneTransform(HumanBodyBones.RightUpperLeg).position - animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position); v.y = 0f; across += v.normalized;
                        AnimationMode.StopAnimationMode();
                    }
                    Assert.Less(Vector3.Angle(across, Vector3.right), 15f, $"{clipName}: the hips face {Vector3.SignedAngle(Vector3.right, across, Vector3.up):0} degrees away from straight ahead");
                }
            }
            finally { if (AnimationMode.InAnimationMode()) AnimationMode.StopAnimationMode(); Object.DestroyImmediate(person); }
        }

        [Test] public void EveryPartOfThePersonInTheGameIsInsideItsCullingBox()
        {
            // A part outside its box disappears when the camera stops looking at the box: the driver's arms did, seen from the driver's seat.
            string path = AssetDatabase.FindAssets("PF_Character_Human_A t:Prefab").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(); Assert.IsNotNull(path, "the generated character prefab");
            var person = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            try
            {
                foreach (string clipName in new[] { "Idle", "Walk", "Run", "Drive" })
                {
                    AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(Dir + "Animations/ANIM_Human_" + clipName + ".fbx").OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));
                    AnimationMode.StartAnimationMode(); AnimationMode.BeginSampling(); AnimationMode.SampleAnimationClip(person, clip, clip.length * 0.4f); AnimationMode.EndSampling();
                    foreach (SkinnedMeshRenderer part in person.GetComponentsInChildren<SkinnedMeshRenderer>())
                    {
                        var baked = new Mesh(); part.BakeMesh(baked, true); Bounds box = part.bounds; box.Expand(0.02f); Matrix4x4 toWorld = part.transform.localToWorldMatrix; Vector3[] vertices = baked.vertices;
                        for (int i = 0; i < vertices.Length; i += 7) { Vector3 p = toWorld.MultiplyPoint3x4(vertices[i]); if (!box.Contains(p)) Assert.Fail($"{clipName}: part of {part.name} at {p} is outside its culling box {box}"); }
                        Object.DestroyImmediate(baked);
                    }
                    AnimationMode.StopAnimationMode();
                }
            }
            finally { if (AnimationMode.InAnimationMode()) AnimationMode.StopAnimationMode(); Object.DestroyImmediate(person); }
        }

        [Test] public void HandsHoldTheWheelAtNineAndThreeAndGoRoundWithItOnlySoFar()
        {
            Vector3 left = Idukki.Player.PlayerBody.Grip(true, 0f, 55f, 0.2f, 0.045f), right = Idukki.Player.PlayerBody.Grip(false, 0f, 55f, 0.2f, 0.045f);
            Assert.AreEqual(-0.2f, left.x, 1e-4f); Assert.AreEqual(0.2f, right.x, 1e-4f); Assert.AreEqual(0f, left.y, 1e-4f); Assert.Less(left.z, 0f, "wrist on the driver's side of the rim");
            // A small turn to the right (clockwise for the driver): the left hand rises, the right hand drops.
            Vector3 l = Idukki.Player.PlayerBody.Grip(true, 30f, 55f, 0.2f, 0.045f), r = Idukki.Player.PlayerBody.Grip(false, 30f, 55f, 0.2f, 0.045f);
            Assert.Greater(l.y, 0.05f); Assert.Less(r.y, -0.05f);
            // A full lock: the hands stop where arms comfortably reach and never cross.
            Vector3 lockLeft = Idukki.Player.PlayerBody.Grip(true, 480f, 55f, 0.2f, 0.045f), lockRight = Idukki.Player.PlayerBody.Grip(false, 480f, 55f, 0.2f, 0.045f);
            Assert.Less(lockLeft.x, -0.1f); Assert.Greater(lockRight.x, 0.1f); Assert.AreEqual(lockLeft.y, Idukki.Player.PlayerBody.Grip(true, 55f, 55f, 0.2f, 0.045f).y, 1e-4f);
        }

        [Test] public void WalkingAndSittingTheSkinStillFollowsTheSkeleton()
        {
            foreach (string clip in new[] { "Walk", "Run", "Drive" })
            {
                // Nobody runs in a mundu let down to the ankle: the cloth between two legs a stride apart is far from both. He folds it up
                // first (People.Mundu), so at a run it is the folded mundu that is measured.
                (Bounds bounds, float farthest, string part) = SkinUnder(clip, clip == "Run" ? "MunduDown" : null);
                Assert.Less(farthest, 0.22f, $"{clip}: some of the skin ({part}) is {farthest:0.00} m from the nearest bone"); Assert.Less(bounds.size.y, 1.9f, clip + ": height");
            }
        }
    }
}
