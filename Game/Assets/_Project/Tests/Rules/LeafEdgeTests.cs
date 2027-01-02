using System.IO;
using NUnit.Framework;

namespace Idukki.Tests
{
    /// <summary>On a phone the edge of a leaf is as smooth as that of a wall (IdukkiLeafEdge.hlsl).</summary>
    public sealed class LeafEdgeTests
    {
        [TestCase("IdukkiFoliage")]
        [TestCase("IdukkiFarTree")]
        [TestCase("IdukkiFarForest")]
        [TestCase("IdukkiGrass")]
        public void WhatIsCutOutOfAPictureGivesItsEdgeToTheSamples(string shader)
        {
            string text = File.ReadAllText($"Assets/_Project/Art/Shaders/{shader}.shader");
            StringAssert.Contains("\"LightMode\" = \"UniversalForward\" } AlphaToMask On", text);
            StringAssert.Contains("LeafEdge(", text);
        }

        // P-0109: grass that shrank towards the end of its range was seen to grow as one rode; trees changed shape in one step.
        [Test]
        public void GrassThinsOutAndNeverShrinksAndATreeGoesSoftlyFromShapeToShape()
        {
            string grass = File.ReadAllText("Assets/_Project/Art/Shaders/IdukkiGrass.shader");
            StringAssert.Contains("Thinned(", grass);
            StringAssert.DoesNotContain("p *= smoothstep", grass);
            foreach (string tree in new[] { "IdukkiFoliage", "IdukkiFarTree" })
            {
                StringAssert.Contains("SwapCover(i.clip)", File.ReadAllText($"Assets/_Project/Art/Shaders/{tree}.shader"));
            }
        }
    }
}
