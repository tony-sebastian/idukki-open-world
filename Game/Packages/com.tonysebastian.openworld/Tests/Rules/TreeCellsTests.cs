using System.Globalization;
using System.IO;
using NUnit.Framework;
using OpenWorld.Rules.World;

namespace OpenWorld.Tests
{
    public class TreeCellsTests
    {
        [Test]
        public void TheCellHeStandsInIsNearAndSoIsAnyWhoseEdgeIs()
        {
            Assert.IsTrue(TreeCells.Near(200f, 200f, 1, 1, 1f), "his own");
            Assert.IsTrue(TreeCells.Near(200f, 200f, 0, 1, 73f), "its edge is 72 metres off");
            Assert.IsFalse(TreeCells.Near(200f, 200f, 0, 1, 71f));
            Assert.IsFalse(TreeCells.Near(200f, 200f, 0, 0, 100f), "over the corner it is 102");
            Assert.IsTrue(TreeCells.Near(200f, 200f, 0, 0, 103f));
            Assert.IsTrue(TreeCells.Near(-50f, 64f, 0, 0, 51f), "from the square beside it as well");
        }

        [Test]
        public void ATreeNearerThanAskedIsAlwaysInANearCell()
        {
            var random = new System.Random(7);
            for (int i = 0; i < 2000; i++)
            {
                float x = (float)random.NextDouble() * 2048f;
                float z = (float)random.NextDouble() * 2048f;
                double turn = random.NextDouble() * 6.283;
                double far = random.NextDouble() * 109.9;
                float heX = x + (float)(System.Math.Cos(turn) * far);
                float heZ = z + (float)(System.Math.Sin(turn) * far);
                Assert.IsTrue(TreeCells.Near(heX, heZ, TreeCells.At(x), TreeCells.At(z), 110f), $"tree {x}, {z} seen from {heX}, {heZ}");
            }
        }

        [Test]
        public void ASquareIsCutIntoWholeCells()
        {
            Assert.AreEqual(16, TreeCells.Across(2048f));
            Assert.AreEqual(9, TreeCells.Across(1025f));
        }

        [Test]
        public void ATreeGoesOverToItsCardByItselfAndSoftly()
        {
            const float reach = 110f;
            Assert.Zero(TreeCells.CardShare(50f, reach), "near him it is a tree");
            Assert.Zero(TreeCells.CardShare(reach - TreeCells.Softly, reach));
            Assert.AreEqual(0.5f, TreeCells.CardShare(reach - TreeCells.Softly * 0.5f, reach), 0.001f);
            Assert.AreEqual(
                1f,
                TreeCells.CardShare(reach, reach),
                "beyond its reach there is the card alone: its cell may not be near any more"
            );
            Assert.GreaterOrEqual(TreeCells.Softly, 2f * 8f, "at 60 km/h (17 m/s) it takes a second at least, or it is a jump again");
        }

        /// <summary>The trees and the forest ask one and the same, or trees would be missing or be there twice.</summary>
        [Test]
        public void TheShadersAskTheSame()
        {
            string both = File.ReadAllText("Packages/com.tonysebastian.openworld/Shaders/Swap.hlsl");
            StringAssert.Contains(
                $"saturate((distance(root, _WorldTreesEye.xz) - _WorldTreesEye.w) / {TreeCells.Softly.ToString("0.0", CultureInfo.InvariantCulture)} + 1.0)",
                both
            );
            foreach (string shader in new[] { "FarForest", "FarTree", "Foliage", "Bark" })
            {
                string code = File.ReadAllText($"Packages/com.tonysebastian.openworld/Shaders/{shader}.shader");
                StringAssert.Contains("Swap.hlsl", code);
                StringAssert.Contains("handed", code, shader);
            }
        }
    }
}
