using System.Linq;
using System.Numerics;
using NUnit.Framework;
using OpenWorld.Rules.World;

namespace OpenWorld.Tests
{
    /// <summary>Posts and wires along the roads. Code tests, no engine.</summary>
    public sealed class ElectricPostTests
    {
        [Test]
        public void TwoSquaresAgreeWhereThePostsStand()
        {
            bool Village(float at) => at > 400f && at < 700f;
            int[] whole = ElectricPost.Slots(0f, 2000f, Village).ToArray();
            int[] first = ElectricPost.Slots(0f, 900f, Village).ToArray();
            int[] second = ElectricPost.Slots(800f, 2000f, Village).ToArray();
            CollectionAssert.AreEqual(whole, first.Union(second).ToArray());
        }

        [Test]
        public void TheyStandCloserInAVillageAndNeverTooFarApart()
        {
            float[] at = ElectricPost.Slots(0f, 3000f, x => x > 1000f && x < 1300f).Select(s => s * ElectricPost.Slot).ToArray();
            float[] spans = at.Zip(at.Skip(1), (a, b) => b - a).ToArray();
            Assert.LessOrEqual(spans.Max(), 48f);
            Assert.GreaterOrEqual(spans.Min(), 16f);
            Assert.AreEqual(32f, spans[at.ToList().IndexOf(1120f)]);
        }

        [Test]
        public void AWireHangsLowestInItsMiddleAndReachesBothEnds()
        {
            var from = new Vector3(0f, 6f, 0f);
            var to = new Vector3(0f, 7f, 32f);
            Assert.AreEqual(from, ElectricPost.Hangs(from, to, 0f));
            Assert.AreEqual(to, ElectricPost.Hangs(from, to, 1f));
            Assert.AreEqual(6.5f - ElectricPost.Sag(32f), ElectricPost.Hangs(from, to, 0.5f).Y, 0.001f);
            Assert.That(ElectricPost.Sag(32f), Is.InRange(0.3f, 0.6f));
        }

        [Test]
        public void ABusGoesUnderTheLowestWire()
        {
            for (int wire = 0; wire < ElectricPost.LowWires; wire++)
            {
                Assert.Greater(ElectricPost.Low(true, wire).Y - ElectricPost.Sag(48f), 3.6f, "a bus is 3.3 metres high");
            }

            Assert.Greater(ElectricPost.High.Min(w => w.Y) - ElectricPost.Low(true, 0).Y, 1.2f, "11,000 volts stay well above");
        }

        [Test]
        public void TheModelsHaveTheirWiresThere()
        {
            string code = System.IO.File.ReadAllText("../Tools/threejs/models/electric_post.js");
            StringAssert.Contains("const LOW_STEP = 0.3;", code, "change both together: Rules/World/ElectricPost and the model");
            StringAssert.Contains("const arm = new THREE.Vector2(0.53, 0.46);", code);
            StringAssert.Contains("high - 1.9 : high - 0.25", code);
        }
    }
}
