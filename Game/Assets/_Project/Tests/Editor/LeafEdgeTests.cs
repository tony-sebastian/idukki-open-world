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
    }
}
