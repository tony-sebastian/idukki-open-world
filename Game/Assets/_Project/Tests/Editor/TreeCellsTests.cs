using System.IO;
using Idukki.Rules.World;
using NUnit.Framework;

namespace Idukki.Tests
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

        /// <summary>The shader leaves out what is drawn one by one: were its cells others, trees would be missing or be there twice.</summary>
        [Test]
        public void TheShaderHasTheSameCells()
        {
            string shader = File.ReadAllText("Assets/_Project/Art/Shaders/IdukkiFarForest.shader");
            StringAssert.Contains($"#define CELL {TreeCells.Side:0.0}\n", shader);
        }
    }
}
