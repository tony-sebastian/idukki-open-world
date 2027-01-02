using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Idukki.Combat;
using Idukki.Player;
using NUnit.Framework;
using OpenWorld.People;
using OpenWorld.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Idukki.Tests.Play
{
    public sealed partial class DrivingPlayTests
    {
        /// <summary>The people round him on the platform: a man and a child before him, and whom a stroke has cut so far.</summary>
        sealed class Round
        {
            readonly Person _model;
            readonly List<Person> _all = new List<Person>();

            public Round(Vector3 high)
            {
                High = high;
                // the player's own model in khaki; the ten others go through the same code
                _model = Person.All.First(p => !p.IsChild && p.Is == Person.Role.AutoDriver);
                Man = Stand("Man", new Vector3(0.2f, 0f, 1.7f), false);
                Boy = Stand("Child", new Vector3(-0.6f, 0f, 1.5f), true);
            }

            public Vector3 High { get; }
            public Person Man { get; }
            public Person Boy { get; }
            public HashSet<Person> Cut { get; } = new HashSet<Person>();

            public void Note(Person who, bool _) => Cut.Add(who);

            public Person Stand(string name, Vector3 at, bool child)
            {
                Person p = Object.Instantiate(_model, High + at, Quaternion.Euler(0f, 180f, 0f));
                p.name = name;
                p.GetComponent<Animator>().enabled = true;
                foreach (Renderer r in p.GetComponentsInChildren<Renderer>())
                {
                    r.enabled = true;
                }

                p.Configure(Person.Role.Bystander, 0, false, Vector3.zero, 1.5f);
                if (child)
                {
                    p.SetChild();
                }

                _all.Add(p);
                return p;
            }

            public void Gone()
            {
                foreach (Person p in _all.Where(p => p))
                {
                    Object.Destroy(p.gameObject);
                }

                foreach (Transform t in Object.FindObjectsByType<Transform>().Where(t => t.name is "Severed Head" or "Blood Stain"))
                {
                    Object.Destroy(t.gameObject);
                }
            }
        }

        [UnityTest]
        public IEnumerator TheUrumiCutsMenAndTakesAHeadButNeverHarmsAChild()
        {
            yield return OnFoot();
            // the test's own camera shows nothing, and an unseen body is not posed
            Object.FindAnyObjectByType<PlayerBody>().GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var walker = _player.GetComponent<PlayerWalker>();
            Assert.IsNotNull(Urumi.Instance);
            Vector3 high = _startPosition + Vector3.up * 60f;
            GameObject floor = Platform(high, new Vector3(30f, 1f, 30f));
            walker.Teleport(high + Vector3.up * 0.1f, 0f);
            yield return Seconds(0.4f);
            var round = new Round(high);
            yield return Seconds(0.3f);
            Physics.SyncTransforms();
            yield return PutAwayItDoesNothing(high);
            Urumi.Cut += round.Note;
            yield return TheFirstStrokeWoundsTheManBeforeHim(round);
            yield return TheSecondDoesNotReachBehindAndTheThirdTakesAHead(round);
            Assert.IsFalse(round.Boy.Dead, "the child is not touched");
            Assert.IsTrue(Person.All.Contains(round.Boy));
            yield return TheWhirlStaysOpenAndSlidesOffTheChild(round);
            Urumi.Cut -= round.Note;
            Assert.IsFalse(round.Cut.Contains(round.Boy));
            yield return PicturesOfTheBlade(high);
            yield return Tap(Key.Q);
            Assert.IsFalse(Urumi.Instance.Drawn, "put away");
            round.Gone();
            Object.Destroy(floor);
            walker.Teleport(_startPosition + Vector3.up * 0.3f, 0f);
        }

        static IEnumerator Strike()
        {
            StrikeButton(true);
            yield return Frame();
            yield return Frame();
            StrikeButton(false);
            yield return Frame();
        }

        static IEnumerator TheStrokeIsOver()
        {
            while (Urumi.Instance.Striking >= 0)
            {
                yield return Frame();
            }
        }

        IEnumerator PutAwayItDoesNothing(Vector3 high)
        {
            Assert.IsFalse(Urumi.Instance.Drawn);
            yield return Seconds(0.6f);
            Assert.IsNull(GameObject.Find("Urumi Belt"), "put away, it is not seen on him");
            Look("urumi_away", high + new Vector3(0.9f, 1.35f, -1.1f), high + new Vector3(0f, 1.0f, 0f));
            yield return Strike();
            Assert.AreEqual(-1, Urumi.Instance.Striking, "nothing to strike with");
            yield return Tap(Key.Q);
            Assert.IsTrue(Urumi.Instance.Drawn, "drawn");
            yield return Seconds(0.5f);
        }

        static IEnumerator TheFirstStrokeWoundsTheManBeforeHim(Round round)
        {
            yield return Strike();
            Assert.AreEqual(0, Urumi.Instance.Striking, "the first stroke");
            float reach = 0f;
            for (int i = 0; i < 30; i++)
            {
                yield return Frame();
                reach = Mathf.Max(reach, Urumi.Instance.FurthestTip);
            }

            Assert.That(reach, Is.InRange(1.3f, 1.85f), "the blade flies out to its length and no further");
            Assert.IsTrue(round.Cut.Contains(round.Man), "the steel reaches him");
            Assert.IsFalse(round.Man.Dead, "wounded, not dead");
        }

        static IEnumerator TheSecondDoesNotReachBehindAndTheThirdTakesAHead(Round round)
        {
            Person second = round.Stand("Second", new Vector3(0.1f, 0f, 1.6f), false);
            Person behind = round.Stand("Behind", new Vector3(0f, 0f, -1.6f), false);
            yield return Frame();
            yield return TheStrokeIsOver();
            yield return Strike();
            Assert.AreEqual(1, Urumi.Instance.Striking, "the second follows on");
            yield return TheStrokeIsOver();
            Assert.IsFalse(behind.Dead, "the second does not reach behind him");
            // A fresh man, because the first ran for his life as soon as he saw somebody cut.
            Object.Destroy(behind.gameObject);
            Object.Destroy(second.gameObject);
            Object.Destroy(round.Man.gameObject);
            yield return Frame(); // cut once more, either would frighten the one behind, who then ran out of reach on one run in some
            behind = round.Stand("Fresh", new Vector3(0f, 0f, -1.6f), false);
            yield return Frame();
            Physics.SyncTransforms();
            yield return Strike();
            Assert.AreEqual(2, Urumi.Instance.Striking, "the third turns all the way round");
            yield return TheStrokeIsOver();
            yield return Frame();
            Assert.IsTrue(behind.Dead, "it reaches behind him");
            GameObject head = GameObject.Find("Severed Head");
            Assert.IsNotNull(head, "and takes the head");
            int corners = head.GetComponentsInChildren<MeshFilter>().Where(m => m.name != "Cut").Sum(m => m.sharedMesh.vertexCount);
            Assert.Greater(corners, 500, "a whole head");
        }

        // Held down, it is kept going in a figure of eight, open and clear of his own body, until the button is let go.
        static IEnumerator TheWhirlStaysOpenAndSlidesOffTheChild(Round round)
        {
            yield return Seconds(1.6f);
            var whirl = new Whirl();
            yield return Held(whirl, 150, 90);
            Assert.Greater(whirl.Seen, 30, "held, it whirls");
            Assert.Greater(whirl.Mean, 1.05f, "and the blade stays open, though the child stands in its way and it slides off him");
            Look("urumi_whirl", round.High + new Vector3(1.6f, 1.7f, 3.6f), round.High + new Vector3(0f, 1.1f, 0f));
            StrikeButton(false);
            yield return Frame();
            yield return Frame();
            Assert.AreEqual(-1, Urumi.Instance.Striking, "let go");
            Assert.IsFalse(round.Boy.Dead, "nor by the whirl");
        }

        IEnumerator PicturesOfTheBlade(Vector3 high)
        {
            yield return Seconds(1.2f);
            Animator body = Object.FindAnyObjectByType<PlayerBody>().GetComponent<Animator>();
            Vector3 hand = body.GetBoneTransform(HumanBodyBones.RightHand).position;
            Transform he = _player.transform;
            yield return ShowMe("urumi_hand", hand + he.right * 0.55f + he.forward * 0.35f + Vector3.up * 0.1f, hand);
            Look("urumi", high + new Vector3(3.2f, 1.9f, 1.2f), high + new Vector3(0f, 0.7f, -0.6f));
            yield return Strike();
            yield return Seconds(0.2f);
            Look("urumi_stroke", high + new Vector3(1.4f, 1.8f, 3.4f), high + new Vector3(0f, 1f, 0f));
            yield return TheStrokeIsOver();
        }
    }
}
