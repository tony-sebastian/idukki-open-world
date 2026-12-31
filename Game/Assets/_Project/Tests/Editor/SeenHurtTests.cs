using Idukki.Rules.Body;
using Idukki.Rules.People;
using NUnit.Framework;

namespace Idukki.Tests
{
    /// <summary>The player's own hurts are seen on him.</summary>
    public sealed class SeenHurtTests
    {
        [Test]
        public void ABlowIsSeenForAMomentWhereItMetHim()
        {
            var he = new SeenHurt();
            Assert.IsNull(he.Step(0.1f, false));
            he.Struck(BodyPart.Head, CameFrom.Left);
            Assert.AreEqual("HitHeadLeft", he.Step(0.1f, false));
            for (int i = 0; i < 10; i++)
            {
                he.Step(0.1f, false);
            }

            Assert.IsNull(he.Step(0.1f, false));
        }

        [Test]
        public void HeGoesDownAwayFromWhatBroughtHimDownAndStaysThere()
        {
            var he = new SeenHurt();
            he.Struck(BodyPart.Chest, CameFrom.Back);
            for (int i = 0; i < 30; i++)
            {
                Assert.AreEqual("FallForward", he.Step(0.1f, true));
            }

            Assert.IsNull(he.Step(0.1f, false), "he comes to, and stands");
        }

        [Test]
        public void BadlyHurtHeLimpsUnlessHeRuns()
        {
            Assert.IsNull(SeenHurt.Walks(1f, false));
            Assert.AreEqual("Limps", SeenHurt.Walks(0.2f, false));
            Assert.IsNull(SeenHurt.Walks(0.2f, true));
        }
    }
}
