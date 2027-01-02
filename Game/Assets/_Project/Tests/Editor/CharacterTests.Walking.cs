using System.Collections.Generic;
using System.Linq;
using Idukki.Editor.World;
using NUnit.Framework;
using OpenWorld.People;
using OpenWorld.Rules.People;
using UnityEditor;
using UnityEngine;

namespace Idukki.Tests
{
    public sealed partial class CharacterTests
    {
        // The foot that stands goes back under him as fast as he goes forward: then it stays where it is on the road.
        static float FootGoesBackAt(Animator body, float clip, float rate)
        {
            const float Dt = 1f / 60f;
            body.Rebind();
            body.SetFloat("Speed", clip);
            body.speed = rate;
            body.Update(0.5f);
            Transform foot = body.GetBoneTransform(HumanBodyBones.LeftFoot);
            Vector3[] way = Enumerable
                .Range(0, 300)
                .Select(_ =>
                {
                    body.Update(Dt);
                    return body.transform.InverseTransformPoint(foot.position) * body.transform.localScale.y;
                })
                .ToArray();
            float low = way.Min(p => p.y) + 0.025f;
            float[] standing = Enumerable
                .Range(1, way.Length - 1)
                .Where(i => way[i].y < low)
                .Select(i => (way[i - 1].z - way[i].z) / Dt)
                .OrderBy(s => s)
                .ToArray();
            return standing[standing.Length / 2];
        }

        [Test]
        public void NobodysFeetSlideOverTheRoad()
        {
            var wrong = new List<string>();
            foreach (string id in AssetDatabase.FindAssets("PF_Person_ t:Prefab", new[] { WorldBuild.Gen + "/Characters" }))
            {
                GameObject kind = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(id));
                GameObject person = Object.Instantiate(kind);
                try
                {
                    var body = person.GetComponent<Animator>();
                    body.applyRootMotion = false;
                    body.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    float size = OpenWorld.People.LegLength.Of(body);
                    foreach (float speed in new[] { 0.5f, 0.8f, 1.1f, 1.45f })
                    {
                        (float clip, float rate) = WayOfWalking.Of(3, false).Legs(speed, 1.39f, 5.7f, size);
                        float back = FootGoesBackAt(body, clip, rate);
                        TestContext.Out.WriteLine($"{kind.name}: size {size:0.000}, goes {speed:0.00}, the foot {back:0.00} m/s");
                        if (Mathf.Abs(back - speed) > 0.18f * Mathf.Max(1f, speed))
                        {
                            wrong.Add($"{kind.name} at {speed:0.00}: {back:0.00}");
                        }
                    }
                }
                finally
                {
                    Object.DestroyImmediate(person);
                }
            }

            Assert.IsEmpty(wrong, "metres a second the standing foot goes back");
        }

        // P-0105: a fist that was half open, because past a right angle the next joint bent back out.
        [Test]
        public void AHandGoesRoundWhatItHolds(
            [Values("PF_Person_Man_Mundu", "PF_Person_Woman_Saree")] string who,
            [Values(true, false)] bool right
        )
        {
            const float Handle = 0.0125f;
            GameObject he = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"{WorldBuild.Gen}/Characters/{who}.prefab"));
            try
            {
                Animator body = he.GetComponentInChildren<Animator>();
                body.Rebind();
                body.Update(0.1f);
                var hand = new HandGrip(body, right);
                hand.HoldOnTo(Handle, 1f);
                Vector3 middle = hand.InTheFist;
                Vector3 along = hand.ThumbSide;
                HumanBodyBones first = right ? HumanBodyBones.RightIndexProximal : HumanBodyBones.LeftIndexProximal;
                for (int finger = 0; finger < 4; finger++)
                {
                    Vector3 From(int joint) =>
                        Vector3.ProjectOnPlane(body.GetBoneTransform(first + finger * 3 + joint).position - middle, along);
                    Assert.Greater(
                        Vector3.Angle(From(0), From(1)) + Vector3.Angle(From(1), From(2)),
                        90f,
                        $"finger {finger} goes round it"
                    );
                    Assert.That(From(2).magnitude, Is.InRange(Handle, 0.045f), $"finger {finger}: its end is at the handle");
                }
            }
            finally
            {
                Object.DestroyImmediate(he);
            }
        }
    }
}
