using System.Linq;
using Idukki.Editor.World;
using NUnit.Framework;
using OpenWorld.Rules.Water;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using StringComparison = System.StringComparison;

namespace Idukki.Tests
{
    public sealed partial class CharacterTests
    {
        /// <summary>
        /// P-0137 (the owner, 2027-01-02: "one leg points upwards"): all through the stroke both feet are equally high,
        /// neither stands out of the water, and his head is at the water line.
        /// </summary>
        [Test]
        public void SwimmingBothHisLegsDoTheSameAndHisHeadIsOut()
        {
            AnimationClip stroke = AssetDatabase
                .LoadAllAssetsAtPath(Cast.LicensedMovements + "ANIM_Human_Swim.fbx")
                .OfType<AnimationClip>()
                .FirstOrDefault(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal));
            if (!stroke)
            {
                Assert.Ignore("the licensed movements are not unlocked here");
            }

            string path = AssetDatabase.FindAssets($"PF_Character_{Who} t:Prefab").Select(AssetDatabase.GUIDToAssetPath).First();
            var person = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            var animator = person.GetComponent<Animator>();
            float High(HumanBodyBones bone) => animator.GetBoneTransform(bone).position.y;
            try
            {
                for (int i = 0; i < 24; i++)
                {
                    PlayedAsInTheGame(animator, stroke, stroke.length * i / 24f);
                    float left = High(HumanBodyBones.LeftFoot);
                    float right = High(HumanBodyBones.RightFoot);
                    string when = $"{i} of 24 through the stroke";
                    Assert.AreEqual(left, right, 0.16f, $"one foot is higher than the other, {when}");
                    Assert.Less(Mathf.Max(left, right), Swimming.FloatFlat + 0.06f, $"a foot stands out of the water, {when}");
                    Assert.That(
                        High(HumanBodyBones.Head),
                        Is.InRange(Swimming.FloatFlat - 0.08f, Swimming.FloatFlat + 0.1f),
                        $"his head, {when}"
                    );
                }
            }
            finally
            {
                Object.DestroyImmediate(person);
            }
        }

        // Through his animator, as the game does it: AnimationMode leaves a clip's lift out.
        static void PlayedAsInTheGame(Animator person, AnimationClip clip, float at)
        {
            var graph = PlayableGraph.Create("one moment");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var playing = AnimationClipPlayable.Create(graph, clip);
            AnimationPlayableOutput.Create(graph, "out", person).SetSourcePlayable(playing);
            playing.SetTime(at);
            graph.Evaluate(0f);
            person.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            graph.Destroy();
        }
    }
}
