using System.Globalization;
using System.IO;
using NUnit.Framework;
using OpenWorld.Rules.World;

namespace OpenWorld.Tests
{
    /// <summary>In which shapes a tree is drawn. Code tests, no engine.</summary>
    public sealed class ShapeStepsTests
    {
        static readonly ShapeSteps s_tree = new ShapeSteps(new[] { 0.3f, 0.1f, 0.004f });

        [Test]
        public void NearItIsTheFinestAndFarOffTheCard()
        {
            Assert.AreEqual(0, s_tree.Of(0.9f, out bool near));
            Assert.AreEqual(1, s_tree.Of(0.25f, out bool between));
            Assert.AreEqual(2, s_tree.Of(0.05f, out bool far));
            Assert.IsFalse(near || between || far, "none of them is on its way");
            Assert.AreEqual(SeenShape.None, s_tree.Of(0.003f, out _));
        }

        [Test]
        public void OnItsWayItIsDrawnInBoth()
        {
            Assert.AreEqual(0, s_tree.Of(0.4f, out bool first));
            Assert.AreEqual(1, s_tree.Of(0.12f, out bool second));
            Assert.IsTrue(first && second);
        }

        [Test]
        public void ThereIsNoHeightAtWhichATreeIsMissing()
        {
            // The share the shader gives each shape: of the one that goes, and the rest to the one that comes.
            for (float height = 0.005f; height < 1f; height += 0.0005f)
            {
                int shape = s_tree.Of(height, out bool goesOver);
                Assert.AreNotEqual(SeenShape.None, shape);
                bool whole = height >= s_tree.Begins(shape);
                Assert.IsTrue(whole || goesOver, $"at {height} the shader thins it out, and the next one is not drawn");
                Assert.IsTrue(height >= s_tree.Ends(shape) * 0.989f);
            }
        }

        [Test]
        public void TheShaderGivesEachItsShareByTheSameNumbers()
        {
            string code = File.ReadAllText("Packages/com.tonysebastian.openworld/Shaders/Swap.hlsl");
            StringAssert.Contains("(high - _ShapeSteps.x) / (_ShapeSteps.y - _ShapeSteps.x)", code);
            StringAssert.Contains("(high - _ShapeSteps.z) / (_ShapeSteps.w - _ShapeSteps.z)", code);
            Assert.AreEqual("0.3", ShapeSteps.Softly.ToString(CultureInfo.InvariantCulture), "as it was: nobody is to see a change");
        }
    }
}
