using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Idukki.Player;
using NUnit.Framework;
using OpenWorld.Player;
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
            Vector3 high = _startPosition + Vector3.up * 60f;
            GameObject floor = Platform(high, new Vector3(30f, 1f, 30f));
            walker.Teleport(high + Vector3.up * 0.1f, 0f);
            yield return Seconds(0.6f);
            if (!Idukki.Combat.Urumi.Instance.Drawn)
            {
                yield return Tap(Key.Q);
            }

            var whirls = new List<Whirl>();
            for (int start = 0; start < 9; start++)
            {
                walker.Teleport(high + Vector3.up * 0.1f, start * 80f);
                yield return Seconds(0.15f + start * 0.13f);
                yield return StrokesBrokenInto(start % 3, 6 + start * 2);
                whirls.Add(new Whirl());
                yield return Held(whirls[start], 260, 110);
                StrikeButton(false);
                yield return Frame();
                yield return Frame();
            }

            string told = string.Join(" ", whirls.Select(w => w.Mean.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)));
            Debug.Log("IDUKKI_WHIRLS " + told);
            yield return Tap(Key.Q);
            Object.Destroy(floor);
            walker.Teleport(_startPosition + Vector3.up * 0.3f, 0f);
            yield return Seconds(0.3f);
            Assert.IsTrue(
                whirls.All(w => w.Seen > 60 && w.Mean > 1.12f),
                "metres from the hand to the tip, on average, for each start: " + told
            );
        }

        /// <summary>How open a held whirl was: metres from the hand to the tip, over the pictures in which it was seen.</summary>
        sealed class Whirl
        {
            float _open;

            public int Seen { get; private set; }
            public float Mean => Seen > 0 ? _open / Seen : 0f;

            public void See(float toTheTip)
            {
                _open += toTheTip;
                Seen++;
            }
        }

        static void StrikeButton(bool down)
        {
            Mouse mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
            InputSystem.QueueStateEvent(
                mouse,
                down ? new MouseState().WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left) : new MouseState()
            );
        }

        static IEnumerator StrokesBrokenInto(int times, int frames)
        {
            for (int k = 0; k < times; k++)
            {
                StrikeButton(true);
                yield return Frame();
                yield return Frame();
                StrikeButton(false);
                for (int i = 0; i < frames; i++)
                {
                    yield return Frame();
                }
            }
        }

        // The button stays down afterwards.
        static IEnumerator Held(Whirl whirl, int frames, int from)
        {
            StrikeButton(true);
            for (int i = 0; i < frames; i++)
            {
                yield return Frame();
                if (Idukki.Combat.Urumi.Instance.Striking == 3 && i > from)
                {
                    whirl.See(Idukki.Combat.Urumi.Instance.FurthestTip);
                }
            }
        }
    }
}
