using System.IO;
using NUnit.Framework;

namespace OpenWorld.Tests
{
    /// <summary>On a phone the edge of a leaf is as smooth as that of a wall (LeafEdge.hlsl).</summary>
    public sealed class LeafEdgeTests
    {
        [TestCase("Foliage")]
        [TestCase("FarTree")]
        [TestCase("FarForest")]
        [TestCase("Grass")]
        public void WhatIsCutOutOfAPictureGivesItsEdgeToTheSamples(string shader)
        {
            string text = File.ReadAllText($"Packages/com.tonysebastian.openworld/Shaders/{shader}.shader");
            StringAssert.Contains("\"LightMode\" = \"UniversalForward\" } AlphaToMask On", text);
            StringAssert.Contains("LeafEdge(", text);
        }

        // P-0109: grass that shrank towards the end of its range was seen to grow as one rode; trees changed shape in one step.
        [Test]
        public void GrassThinsOutAndNeverShrinksAndATreeGoesSoftlyFromShapeToShape()
        {
            string grass = File.ReadAllText("Packages/com.tonysebastian.openworld/Shaders/Grass.shader");
            StringAssert.Contains("Thinned(", grass);
            StringAssert.DoesNotContain("p *= smoothstep", grass);
            foreach (string tree in new[] { "Foliage", "FarTree" })
            {
                StringAssert.Contains("SwapCover(i.clip)", File.ReadAllText($"Packages/com.tonysebastian.openworld/Shaders/{tree}.shader"));
            }
        }
    }
}
