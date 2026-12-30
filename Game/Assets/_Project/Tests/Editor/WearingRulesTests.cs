using Idukki.Rules.Dress;
using NUnit.Framework;

namespace Idukki.Tests
{
    /// <summary>The rules of what a man has on (Idukki.Rules.Dress), tried without the engine.</summary>
    public sealed class WearingRulesTests
    {
        [Test]
        public void HeGoesAboutWithTheMunduLetDownAndTheShirtOutside()
        {
            Shown shown = new Wearing(true, true, false).Shown;
            Assert.IsTrue(shown.MunduDown);
            Assert.IsFalse(shown.MunduDownBare, "under a shirt the mundu's top is not seen");
            Assert.IsTrue(shown.ShirtOut);
            Assert.IsFalse(shown.MunduUp);
            Assert.IsFalse(shown.ShirtTucked);
            Assert.IsFalse(shown.Legs, "under a mundu at the ankle the legs are not drawn");
            Assert.IsFalse(shown.Hips);
            Assert.IsFalse(shown.Chest);
        }

        [Test]
        public void FoldedUpItLiesOverTheShirtAndHisLegsShow()
        {
            Shown shown = new Wearing(true, true, true).Shown;
            Assert.IsTrue(shown.MunduUp);
            Assert.IsTrue(shown.ShirtTucked, "the shirt under the fold");
            Assert.IsFalse(shown.ShirtOut);
            Assert.IsTrue(shown.Legs);
            Assert.IsFalse(shown.Hips, "the fold still covers the boxer");
        }

        [Test]
        public void ClothesComeOffAndTheBodyUnderThemIsThere()
        {
            var wearing = new Wearing(true, true, false);
            wearing.Have(true, false);
            Assert.IsTrue(wearing.Shown.Chest, "shirt off: his chest");
            Assert.IsFalse(wearing.Shown.ShirtOut);
            Assert.IsTrue(wearing.Shown.MunduDownBare, "and the mundu whole, tied at his waist: nothing is missing between chest and cloth");
            Assert.IsFalse(wearing.Shown.MunduDown);

            wearing.Have(false, true);
            Assert.IsTrue(wearing.Shown.Hips, "mundu off: the boxer");
            Assert.IsTrue(wearing.Shown.Legs, "and the whole leg");
            Assert.IsTrue(wearing.Shown.ShirtOut, "without a mundu the shirt hangs out");
            Assert.IsFalse(wearing.Shown.HipsUnderShirt, "the top of the boxer stays hidden under the shirt's tail, or it would come through the cloth");
            Assert.IsFalse(wearing.Shown.MunduDown);
            Assert.IsFalse(wearing.Shown.MunduUp);

            wearing.Have(false, false);
            Assert.IsTrue(wearing.Shown.Hips);
            Assert.IsTrue(wearing.Shown.HipsUnderShirt, "in his boxer alone, all of it is seen");
        }

        [Test]
        public void HoweverHeIsDressedNothingIsDrawnTwiceAndNothingIsMissing()
        {
            for (int state = 0; state < 8; state++)
            {
                bool mundu = (state & 1) != 0;
                bool shirt = (state & 2) != 0;
                bool folded = (state & 4) != 0;
                Shown shown = new Wearing(mundu, shirt, folded).Shown;
                string dressed = "mundu " + mundu + ", shirt " + shirt + ", folded " + folded;

                int mundus = (shown.MunduUp ? 1 : 0) + (shown.MunduDown ? 1 : 0) + (shown.MunduDownBare ? 1 : 0);
                Assert.AreEqual(mundu ? 1 : 0, mundus, "one mundu when he wears one, none when he does not: " + dressed);
                Assert.IsFalse(shown.ShirtOut && shown.ShirtTucked, "two shirts: " + dressed);
                Assert.AreEqual(!mundu && !shirt, shown.HipsUnderShirt, "the top of the boxer: " + dressed);
                Assert.AreEqual(shirt, shown.ShirtOut || shown.ShirtTucked, "the shirt: " + dressed);
                Assert.AreNotEqual(shirt, shown.Chest, "chest or shirt, never both, never neither: " + dressed);
                Assert.AreNotEqual(mundu, shown.Hips, "boxer or mundu over it: " + dressed);
                Assert.AreNotEqual(shown.MunduDown || shown.MunduDownBare, shown.Legs, "legs show unless the mundu is at the ankle: " + dressed);
            }
        }

        [Test]
        public void HeFoldsItToDoMoreThanWalkAndItIsNeverLetDownByItself()
        {
            var wearing = new Wearing(true, true, false);
            wearing.Step(true, false, false);
            Assert.IsFalse(wearing.Folded, "walking, it stays down");

            wearing.Step(true, true, false);
            Assert.IsTrue(wearing.Folded, "to run he folds it");

            wearing.Step(true, false, false);
            Assert.IsTrue(wearing.Folded, "walking again, it stays up until he lets it down");

            var jumper = new Wearing(true, true, false);
            jumper.Step(false, false, false);
            Assert.IsTrue(jumper.Folded, "jumping, climbing or swimming too");
        }

        [Test]
        public void HisKeyFoldsItAndLetsItDownOnlyWhileHeWalksOrStands()
        {
            var wearing = new Wearing(true, true, false);
            wearing.Step(true, false, true);
            Assert.IsTrue(wearing.Folded);

            wearing.Step(true, false, true);
            Assert.IsFalse(wearing.Folded);

            wearing.Fold(true);
            wearing.Step(true, true, true);
            Assert.IsTrue(wearing.Folded, "he cannot let it down at a run");

            wearing.Step(false, false, true);
            Assert.IsTrue(wearing.Folded, "nor in the air");
        }

        [Test]
        public void HisKeysTakeTheShirtAndTheMunduOffAndPutThemOn()
        {
            var wearing = new Wearing(true, true, false);
            wearing.Step(true, false, new DressKeys(false, true, false));
            Assert.IsFalse(wearing.HasShirt, "shirt off");
            Assert.IsTrue(wearing.Shown.Chest, "his chest is seen");

            wearing.Step(true, false, new DressKeys(false, false, true));
            Assert.IsFalse(wearing.HasMundu, "mundu off");
            Assert.IsTrue(wearing.Shown.Hips, "the boxer");
            Assert.IsTrue(wearing.Shown.Legs, "and the whole leg are seen");

            wearing.Step(true, false, new DressKeys(false, true, true));
            Assert.IsTrue(wearing.HasShirt);
            Assert.IsTrue(wearing.HasMundu, "both on again");
        }

        [Test]
        public void ClothesAreChangedStandingOrAtAWalkNeverAtARunOrInTheAir()
        {
            var wearing = new Wearing(true, true, false);
            wearing.Step(true, true, new DressKeys(false, true, true));
            Assert.IsTrue(wearing.HasShirt, "not at a run");
            Assert.IsTrue(wearing.HasMundu);

            wearing.Step(false, false, new DressKeys(false, true, true));
            Assert.IsTrue(wearing.HasShirt, "not in the air");
            Assert.IsTrue(wearing.HasMundu);
        }

        [Test]
        public void AMunduPutOnAgainIsLetDown()
        {
            var wearing = new Wearing(true, true, true);
            wearing.Step(true, false, new DressKeys(false, false, true));
            Assert.IsFalse(wearing.HasMundu);

            wearing.Step(true, false, new DressKeys(false, false, true));
            Assert.IsTrue(wearing.HasMundu);
            Assert.IsFalse(wearing.Folded, "he puts it on the way he goes about");
            Assert.IsTrue(wearing.Shown.MunduDown);
        }

        [Test]
        public void WithNoMunduOnNothingIsFolded()
        {
            var wearing = new Wearing(false, true, false);
            wearing.Step(true, true, true);
            Assert.IsFalse(wearing.Folded);
            Assert.IsFalse(wearing.Shown.MunduUp);
        }
    }
}
