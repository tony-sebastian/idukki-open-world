using Idukki.Rules.Dress;
using NUnit.Framework;

namespace Idukki.Tests
{
    /// <summary>He is never seen with a hole in him (P-0134). Code tests, no engine.</summary>
    public sealed class NeverHalfTests
    {
        [Test]
        public void WithoutHisShirtOnThePictureHisSkinIsWhole()
        {
            var he = new NeverHalf();
            Assert.IsFalse(he.Step(true, false, 0.1f), "a shirt just put on comes a picture late");
            Assert.IsTrue(he.Step(true, false, 0.1f));
            Assert.IsFalse(he.Step(true, true, 0.1f), "there it is");
            Assert.IsFalse(he.Step(false, false, 5f), "nobody looks");
        }

        [Test]
        public void WhileHisHandsMoveTheMunduNoChestComesThroughHisShirt()
        {
            foreach (bool up in new[] { true, false })
            {
                var movement = new Folding();
                movement.Begin(up);
                movement.Step(0.2f, true);
                Assert.IsTrue(movement.Going);
                Assert.AreEqual(UnderCloth.SeatedInShirtAndMundu, new Shown(true, !up, true, false, movement).Skin);
                Assert.AreEqual(
                    UnderCloth.SeatedInMundu,
                    new Shown(true, !up, false, false, movement).Skin,
                    "without a shirt his chest is seen"
                );
                Assert.AreEqual(UnderCloth.Shirt, new Shown(true, !up, true, false, movement, false, true).Skin, "from below he is whole");
            }
        }

        [Test]
        public void SkinUnderClothIsNotDrawnAndWhileTheMunduMovesHisLegsAreThere()
        {
            var wearing = new Wearing(true, true, false);
            Assert.IsTrue(wearing.Shown.CoveredSkinLeftOut && wearing.Shown.BoxerLeftOut);
            wearing.BeginToFold(true);
            Assert.AreEqual(
                UnderCloth.SeatedInShirtAndMundu,
                wearing.Shown.Skin,
                "his legs are seen as he lifts it, his hips are not (P-0134)"
            );
            Assert.IsTrue(wearing.Shown.BoxerLeftOut, "it came through the moving cloth");
            wearing.SeenFrom(0.4f);
            Assert.IsFalse(wearing.Shown.BoxerLeftOut, "looked at from below it is there");
            wearing.SeenFrom(1.6f);
            wearing.Pass(Folding.UpSeconds);
            Assert.IsTrue(wearing.Shown.CoveredSkinLeftOut);
            Assert.IsTrue(wearing.Shown.BoxerLeftOut, "folded, and the eye as high as it always is: nobody sees it");
            wearing.Sit(true);
            Assert.AreEqual(UnderCloth.SeatedInShirtAndMundu, wearing.Shown.Skin);
            Assert.IsTrue(wearing.Shown.BoxerLeftOut);
        }

        [Test]
        public void UnderTheShirtTheMovingMunduLiesCloserButNotWhatHeHoldsOut()
        {
            Assert.AreEqual(UnderTheShirt.Closer, UnderTheShirt.In(0.95f, 0.16f), 1e-5f);
            Assert.AreEqual(0f, UnderTheShirt.In(0.80f, 0.16f), "below the shirt it is seen, and stays as it was filmed");
            Assert.AreEqual(0f, UnderTheShirt.In(0.95f, 0.40f), "in his hands");
        }
    }
}
