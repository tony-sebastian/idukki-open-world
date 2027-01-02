using NUnit.Framework;
using OpenWorld.Rules.Diagnostics;
using OpenWorld.Rules.Display;
using OpenWorld.Rules.Touch;
using OpenWorld.Rules.World;

namespace OpenWorld.Tests
{
    /// <summary>The window with the view from above: where it lies, whose the fingers are, and which shape a tree is said to have.</summary>
    public sealed class TopViewRulesTests
    {
        const float Phone = 20f / 9f;

        [Test]
        public void ItNeverLeavesTheScreen([Values(Phone, 16f / 9f, 4f / 3f)] float wide)
        {
            var window = new FloatingWindow();
            window.Fit(wide);
            foreach ((float right, float down) in new[] { (9f, 9f), (-9f, 9f), (-9f, -9f), (9f, -9f) })
            {
                window.Move(right, down);
                window.Pull(right, down);
                Assert.GreaterOrEqual(window.Left, 0f);
                Assert.GreaterOrEqual(window.Top, 0f);
                Assert.LessOrEqual(window.Left + window.Size, wide);
                Assert.LessOrEqual(window.Top + FloatingWindow.Bar + window.Size + FloatingWindow.Foot, 1f);
                Assert.GreaterOrEqual(window.Size, FloatingWindow.Smallest);
            }
        }

        [Test]
        public void OnePressFillsItAndTheNextBringsItBack()
        {
            var window = new FloatingWindow();
            window.Fit(Phone);
            float before = window.Size;
            window.Fill();
            Assert.Greater(window.Size, 0.8f);
            window.Fill();
            Assert.AreEqual(before, window.Size, 0.001f);
        }

        [Test]
        public void ItIsKeptAsHeLeftIt()
        {
            var window = new FloatingWindow();
            window.Fit(Phone);
            window.Move(-0.4f, 0.2f);
            window.Pull(0.1f, 0.1f);
            window.Look(-2);
            FloatingWindow again = FloatingWindow.Read(window.Write());
            again.Fit(Phone);
            Assert.AreEqual(window.Left, again.Left, 0.002f);
            Assert.AreEqual(window.Top, again.Top, 0.002f);
            Assert.AreEqual(window.Size, again.Size, 0.002f);
            Assert.AreEqual(window.Across, again.Across);
            Assert.AreEqual(new FloatingWindow().Across, FloatingWindow.Read("nonsense").Across);
        }

        [Test]
        public void AFingerStaysWithWhatItWasPutDownOn()
        {
            var fingers = new FingersTaken();
            Assert.IsTrue(fingers.Takes(1, true));
            Assert.IsFalse(fingers.Takes(2, false));
            fingers.Done();
            Assert.IsTrue(fingers.Takes(1, false), "slid out of the window it is still the window's");
            Assert.IsFalse(fingers.Takes(2, true), "slid over the window it is still the game's");
            fingers.Done();
            fingers.Done();
            Assert.IsFalse(fingers.Takes(1, false), "lifted and put down again it is asked anew");
        }

        [Test]
        public void ATreeFarOffIsDrawnInASimplerShape()
        {
            float[] until = { 0.4f, 0.1f, 0.01f };
            Assert.AreEqual(0, SeenShape.Of(SeenShape.Height(10f, 10f, 60f, 1f), until));
            Assert.AreEqual(1, SeenShape.Of(SeenShape.Height(10f, 40f, 60f, 1f), until));
            Assert.AreEqual(2, SeenShape.Of(SeenShape.Height(10f, 200f, 60f, 1f), until));
            Assert.AreEqual(SeenShape.None, SeenShape.Of(SeenShape.Height(10f, 2000f, 60f, 1f), until));
            Assert.AreEqual(0, SeenShape.Of(SeenShape.Height(10f, 40f, 60f, 3f), until), "drawn finer, the fine shape reaches further");
        }

        [Test]
        public void TheRecordingSaysWhenManyTreesChangeAtOnce()
        {
            var watch = new TopWatch();
            int[] trees = { 5, 60, 200, 900 };
            watch.Look(350f, 2, 0);
            watch.Look(10f, 3, 140);
            string line = watch.Say(trees, 300f, 0.07f);
            StringAssert.Contains("turned 20;", line, "round the north the short way");
            StringAssert.Contains("changed shape 5, card to tree 140, most at once 140 JUMP", line);
            StringAssert.Contains("drawn outside his view 7 %", line);
            watch.Look(10f, 1, 0);
            StringAssert.DoesNotContain("JUMP", watch.Say(trees, 300f, 0f), "each second is told for itself");
        }
    }
}
