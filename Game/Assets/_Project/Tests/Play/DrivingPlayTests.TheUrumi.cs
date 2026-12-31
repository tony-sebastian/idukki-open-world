using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Idukki.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Idukki.Tests.Play
{
    public sealed partial class DrivingPlayTests
    {
        /// <summary>Held, the whirl stays open whatever came before it: from rest, or out of a stroke broken into at any moment.</summary>
        [UnityTest]
        public IEnumerator TheWhirlOpensFromEveryStart()
        {
            yield return OnFoot();
            Object.FindAnyObjectByType<PlayerBody>().GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var walker = _player.GetComponent<PlayerWalker>();
            var urumi = Idukki.Combat.Urumi.Instance;
            Mouse mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
            Vector3 high = _startPosition + Vector3.up * 60f;
            GameObject floor = Platform(high, new Vector3(30f, 1f, 30f));
            void Button(bool down) =>
                InputSystem.QueueStateEvent(
                    mouse,
                    down ? new MouseState().WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left) : new MouseState()
                );
            string told = "";
            bool good = true;
            walker.Teleport(high + Vector3.up * 0.1f, 0f);
            yield return Seconds(0.6f);
            if (!urumi.Drawn)
            {
                yield return Tap(Key.Q);
            }

            for (int start = 0; start < 9; start++)
            {
                walker.Teleport(high + Vector3.up * 0.1f, start * 80f);
                yield return Seconds(0.15f + start * 0.13f);
                for (int k = 0; k < start % 3; k++)
                {
                    Button(true);
                    yield return Frame();
                    yield return Frame();
                    Button(false);
                    for (int i = 0; i < 6 + start * 2; i++)
                    {
                        yield return Frame();
                    }
                }
                Button(true);
                float open = 0f;
                int seen = 0;
                for (int i = 0; i < 260; i++)
                {
                    yield return Frame();
                    if (urumi.Striking == 3 && i > 110)
                    {
                        open += urumi.FurthestTip;
                        seen++;
                    }
                }
                Button(false);
                yield return Frame();
                yield return Frame();
                float mean = seen > 0 ? open / seen : 0f;
                told += $"{mean:0.00} ";
                good &= seen > 60 && mean > 1.12f;
            }
            Debug.Log("IDUKKI_WHIRLS " + told);
            yield return Tap(Key.Q);
            Object.Destroy(floor);
            walker.Teleport(_startPosition + Vector3.up * 0.3f, 0f);
            yield return Seconds(0.3f);
            Assert.IsTrue(good, "metres from the hand to the tip, on average, for each start: " + told);
        }

        [UnityTest]
        public IEnumerator TheUrumiCutsMenAndTakesAHeadButNeverHarmsAChild()
        {
            yield return OnFoot();
            // the test's own camera shows nothing, and an unseen body is not posed
            Object.FindAnyObjectByType<PlayerBody>().GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var walker = _player.GetComponent<PlayerWalker>();
            var urumi = Idukki.Combat.Urumi.Instance;
            Assert.IsNotNull(urumi);
            Mouse mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
            Vector3 high = _startPosition + Vector3.up * 60f;
            GameObject floor = Platform(high, new Vector3(30f, 1f, 30f));
            walker.Teleport(high + Vector3.up * 0.1f, 0f);
            yield return Seconds(0.4f);
            // the player's own model in khaki; the ten others go through the same code
            Idukki.People.Person model = Idukki.People.Person.All.First(p => !p.IsChild && p.Is == Idukki.People.Person.Role.AutoDriver);
            Idukki.People.Person Stand(string name, Vector3 at, bool child)
            {
                var p = Object.Instantiate(model, high + at, Quaternion.Euler(0f, 180f, 0f));
                p.name = name;
                p.GetComponent<Animator>().enabled = true;
                foreach (Renderer r in p.GetComponentsInChildren<Renderer>())
                {
                    r.enabled = true;
                }

                p.Configure(Idukki.People.Person.Role.Bystander, 0, false, Vector3.zero, 1.5f);
                if (child)
                {
                    p.SetChild();
                }

                return p;
            }
            var man = Stand("Man", new Vector3(0.2f, 0f, 1.7f), false);
            var boy = Stand("Child", new Vector3(-0.6f, 0f, 1.5f), true);
            yield return Seconds(0.3f);
            Physics.SyncTransforms();
            IEnumerator Strike()
            {
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left));
                yield return Frame();
                yield return Frame();
                InputSystem.QueueStateEvent(mouse, new MouseState());
                yield return Frame();
            }
            Assert.IsFalse(urumi.Drawn);
            yield return Seconds(0.6f);
            Assert.IsNull(GameObject.Find("Urumi Belt"), "put away, it is not seen on him");
            Look("urumi_away", high + new Vector3(0.9f, 1.35f, -1.1f), high + new Vector3(0f, 1.0f, 0f));
            yield return Strike();
            Assert.AreEqual(-1, urumi.Striking, "nothing to strike with");
            yield return Tap(Key.Q);
            Assert.IsTrue(urumi.Drawn, "drawn");
            yield return Seconds(0.5f);
            var cut = new HashSet<Idukki.People.Person>();
            System.Action<Idukki.People.Person, bool> note = (p, _) => cut.Add(p);
            Idukki.Combat.Urumi.Cut += note;
            yield return Strike();
            Assert.AreEqual(0, urumi.Striking, "the first stroke");
            float reach = 0f;
            for (int i = 0; i < 30; i++)
            {
                yield return Frame();
                reach = Mathf.Max(reach, urumi.FurthestTip);
            }
            Assert.That(reach, Is.InRange(1.3f, 1.85f), "the blade flies out to its length and no further");
            Assert.IsTrue(cut.Contains(man), "the steel reaches him");
            Assert.IsFalse(man.Dead, "wounded, not dead");
            var second = Stand("Second", new Vector3(0.1f, 0f, 1.6f), false);
            var behind = Stand("Behind", new Vector3(0f, 0f, -1.6f), false);
            yield return Frame();
            while (urumi.Striking >= 0)
            {
                yield return Frame();
            }

            yield return Strike();
            Assert.AreEqual(1, urumi.Striking, "the second follows on");
            while (urumi.Striking >= 0)
            {
                yield return Frame();
            }

            Assert.IsFalse(behind.Dead, "the second does not reach behind him");
            Object.Destroy(behind.gameObject);
            // A fresh man, because the first ran for his life as soon as he saw somebody cut.
            Object.Destroy(second.gameObject);
            yield return Frame(); // cut once more he would frighten the one behind, who then ran out of reach on one run in some
            behind = Stand("Fresh", new Vector3(0f, 0f, -1.6f), false);
            yield return Frame();
            Physics.SyncTransforms();
            yield return Strike();
            Assert.AreEqual(2, urumi.Striking, "the third turns all the way round");
            while (urumi.Striking >= 0)
            {
                yield return Frame();
            }

            yield return Frame();
            Assert.IsTrue(behind.Dead, "it reaches behind him");
            Assert.IsNotNull(GameObject.Find("Severed Head"), "and takes the head");
            Assert.Greater(
                GameObject
                    .Find("Severed Head")
                    .GetComponentsInChildren<MeshFilter>()
                    .Where(m => m.name != "Cut")
                    .Sum(m => m.sharedMesh.vertexCount),
                500,
                "a whole head"
            );
            Assert.IsFalse(boy.Dead, "the child is not touched");
            Assert.IsTrue(Idukki.People.Person.All.Contains(boy));
            // Held down, it is kept going in a figure of eight, open and clear of his own body, until the button is let go.
            yield return Seconds(1.6f);
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left));
            float open = 0f;
            int seen = 0;
            for (int i = 0; i < 150; i++)
            {
                yield return Frame();
                if (urumi.Striking == 3 && i > 90)
                {
                    open += urumi.FurthestTip;
                    seen++;
                }
            }
            Assert.Greater(seen, 30, "held, it whirls");
            Assert.Greater(open / seen, 1.05f, "and the blade stays open, though the child stands in its way and it slides off him");
            Look("urumi_whirl", high + new Vector3(1.6f, 1.7f, 3.6f), high + new Vector3(0f, 1.1f, 0f));
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return Frame();
            yield return Frame();
            Assert.AreEqual(-1, urumi.Striking, "let go");
            Assert.IsFalse(boy.Dead, "nor by the whirl");
            Idukki.Combat.Urumi.Cut -= note;
            Assert.IsFalse(cut.Contains(boy));
            yield return Seconds(1.2f);
            {
                Transform hand = Object
                    .FindAnyObjectByType<PlayerBody>()
                    .GetComponent<Animator>()
                    .GetBoneTransform(HumanBodyBones.RightHand);
                yield return ShowMe(
                    "urumi_hand",
                    hand.position + _player.transform.right * 0.55f + _player.transform.forward * 0.35f + Vector3.up * 0.1f,
                    hand.position
                );
            }
            Look("urumi", high + new Vector3(3.2f, 1.9f, 1.2f), high + new Vector3(0f, 0.7f, -0.6f));
            yield return Strike();
            yield return Seconds(0.2f);
            Look("urumi_stroke", high + new Vector3(1.4f, 1.8f, 3.4f), high + new Vector3(0f, 1f, 0f));
            while (urumi.Striking >= 0)
            {
                yield return Frame();
            }

            yield return Tap(Key.Q);
            Assert.IsFalse(urumi.Drawn, "put away");
            foreach (var p in new[] { man, boy, second, behind })
            {
                if (p)
                {
                    Object.Destroy(p.gameObject);
                }
            }

            foreach (
                GameObject g in Object
                    .FindObjectsByType<Transform>()
                    .Where(t => t.name is "Severed Head" or "Blood Stain")
                    .Select(t => t.gameObject)
                    .ToArray()
            )
            {
                Object.Destroy(g);
            }

            Object.Destroy(floor);
            walker.Teleport(_startPosition + Vector3.up * 0.3f, 0f);
        }
    }
}
