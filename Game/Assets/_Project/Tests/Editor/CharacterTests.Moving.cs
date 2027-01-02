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
        static AnimationClip Clip(string name) =>
            AssetDatabase
                .LoadAllAssetsAtPath(Cast.Movements + "ANIM_Human_" + name + ".fbx")
                .OfType<AnimationClip>()
                .First(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal));

        [Test]
        public void NobodyOfTheVillageIsDrawnWholeFromFarAway()
        {
            string[] people = AssetDatabase
                .FindAssets("PF_Person_ t:Prefab", new[] { WorldBuild.Gen + "/Characters" })
                .Concat(AssetDatabase.FindAssets("PF_Traffic_ t:Prefab", new[] { WorldBuild.Gen + "/Traffic" }))
                .ToArray();
            Assert.IsNotEmpty(people);
            foreach (string id in people)
            {
                string path = AssetDatabase.GUIDToAssetPath(id);
                foreach (
                    SkinnedMeshRenderer r in AssetDatabase
                        .LoadAssetAtPath<GameObject>(path)
                        .GetComponentsInChildren<SkinnedMeshRenderer>(true)
                )
                {
                    Assert.AreEqual(-1, r.forceMeshLod, $"{path}, {r.name}: its simpler shapes are never used");
                }
            }
        }

        [Test]
        public void NoVehicleOfTheTrafficIsFineFromFarAway()
        {
            foreach (string id in AssetDatabase.FindAssets("PF_Traffic_ t:Prefab", new[] { WorldBuild.Gen + "/Traffic" }))
            {
                GameObject vehicle = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(id));
                foreach (MeshFilter part in vehicle.GetComponentsInChildren<MeshFilter>(true))
                {
                    Mesh mesh = part.sharedMesh;
                    Assert.IsTrue(
                        !mesh || mesh.lodCount <= (part.name.Contains("heel") || mesh.name.Contains("Wheel") ? 6 : 4),
                        $"{vehicle.name}, {part.name}: simpler than a vehicle can be and still be whole (P-0107)"
                    );
                    if (part.name == "Shadow")
                    {
                        continue; // has a test of its own
                    }

                    bool large = mesh && Enumerable.Range(0, mesh.subMeshCount).Sum(i => mesh.GetIndexCount(i)) > 3 * 1500;
                    bool hasFewer = mesh && (mesh.lodCount > 1 || part.TryGetComponent<LODGroup>(out _));
                    Assert.IsTrue(!large || hasFewer, $"{vehicle.name}, {part.name}: no simpler shape");
                }
            }
        }

        // P-0106: half of all triangles in the town were shadows.
        [Test]
        public void AVehicleOfTheTrafficCastsItsShadowInOnePlainShape()
        {
            foreach (string id in AssetDatabase.FindAssets("PF_Traffic_ t:Prefab", new[] { WorldBuild.Gen + "/Traffic" }))
            {
                GameObject vehicle = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(id));
                Renderer[] cast = vehicle
                    .GetComponentsInChildren<Renderer>(true)
                    .Where(r => r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off)
                    .ToArray();
                Assert.AreEqual("Shadow", string.Join(", ", cast.Select(r => r.name)), vehicle.name);
                Mesh shape = cast[0].GetComponent<MeshFilter>().sharedMesh;
                Assert.That(shape.GetIndexCount(0) / 3, Is.InRange(100, 3000), vehicle.name);
                Assert.Greater(shape.bounds.size.z, 2f, vehicle.name + ": as long as the vehicle");
            }
        }

        [Test]
        public void NoHeavyModelIsWithoutSimplerShapes()
        {
            string[] heavy = AssetDatabase
                .FindAssets("t:Mesh", new[] { "Assets/_Project/Art" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Distinct()
                // a movement brings a body that is not used; some have files of their own for it, as a tree with a vine has
                .Where(path =>
                    !path.EndsWith("_Close.fbx", StringComparison.Ordinal) || !System.IO.File.Exists(path.Replace("_Close", "_LOD0"))
                )
                .Where(path =>
                    !path.Contains("/Animations/") && !path.Contains("_LOD") && !System.IO.File.Exists(path.Replace(".fbx", "_Plain.fbx"))
                )
                .SelectMany(path => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().Select(mesh => (path, mesh)))
                .Where(m =>
                    m.mesh.lodCount < 2 && Enumerable.Range(0, m.mesh.subMeshCount).Sum(i => (long)m.mesh.GetIndexCount(i)) > 3 * 3000
                )
                .Select(m => $"{m.path}, {m.mesh.name}")
                .ToArray();
            Assert.IsEmpty(heavy, "docs/standards/ART.md, 'Every new model', line 2");
        }

        [Test]
        public void EveryClipIsMeasuredAgainstTheCharactersOwnBody()
        {
            foreach (string name in new[] { "Idle", "Walk", "Jog", "Run", "Drive" })
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath(Cast.Movements + "ANIM_Human_" + name + ".fbx");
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
            string path = AssetDatabase.FindAssets($"PF_Character_{Who} t:Prefab").Select(AssetDatabase.GUIDToAssetPath).First();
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
            string path = AssetDatabase.FindAssets($"PF_Character_{Who} t:Prefab").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault();
            Assert.IsNotNull(path, "the generated character prefab");
            var person = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            var animator = person.GetComponent<Animator>();
            try
            {
                foreach (string clipName in new[] { "Idle", "Walk", "Run", "Drive" })
                {
                    AnimationClip clip = AssetDatabase
                        .LoadAllAssetsAtPath(Cast.Movements + "ANIM_Human_" + clipName + ".fbx")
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
    }
}
