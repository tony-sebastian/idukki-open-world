using System.Numerics;
using NUnit.Framework;
using OpenWorld.Rules.OnFoot;

namespace Idukki.Tests
{
    /// <summary>He walks out of his door by himself, and is the player's again the moment the player wants him.</summary>
    public sealed class ByHimselfTests
    {
        static readonly Vector3 Door = Vector3.Zero;
        static readonly Vector3 Yard = new Vector3(0f, -0.5f, 3f);

        [Test]
        public void HeGoesNowhereUntilHeIsSent()
        {
            var he = new ByHimself();
            Assert.IsFalse(he.Goes);
            Assert.IsNull(he.Way(Door, false, 0.1f));
        }

        [Test]
        public void HeGoesAlongTheGroundInNoHurry()
        {
            var he = new ByHimself();
            he.To(Yard);
            Vector3 way = he.Way(Door, false, 0.1f).Value;
            Assert.AreEqual(0f, way.Y, 1e-5f);
            Assert.AreEqual(ByHimself.Pace, way.Z, 1e-5f);
        }

        [Test]
        public void HeStopsWhenHeIsThere()
        {
            var he = new ByHimself();
            he.To(Yard);
            Assert.IsNull(he.Way(Yard + new Vector3(0.1f, 1f, 0f), false, 0.1f));
            Assert.IsFalse(he.Goes);
        }

        [Test]
        public void ThePlayerTakesHimBackAtOnce()
        {
            var he = new ByHimself();
            he.To(Yard);
            Assert.IsNull(he.Way(Door, true, 0.1f));
            Assert.IsFalse(he.Goes, "and he does not go on when the key is let go");
        }

        [Test]
        public void HeGivesUpBeforeSomethingHeDoesNotGetPast()
        {
            var he = new ByHimself();
            he.To(Yard);
            float went = 0f;
            for (; he.Goes && went < 60f; went += 0.1f)
            {
                he.Way(Door, false, 0.1f);
            }

            Assert.AreEqual(8f, went, 0.3f);
        }
    }
}
