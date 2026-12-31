using Idukki.Rules.Dress;
using NUnit.Framework;

namespace Idukki.Tests
{
    /// <summary>The rules of what a man has on (Idukki.Rules.Dress), tried without the engine.</summary>
    public sealed class WearingRulesTests
    {
        [Test]
        public void TwoLooksAreTheSameWhenEveryPieceIs()
        {
            var looks = new System.Collections.Generic.List<Shown>();
            for (int k = 0; k < 16; k++) looks.Add(new Shown((k & 1) > 0, (k & 2) > 0, (k & 4) > 0, (k & 8) > 0));
            foreach (Shown one in looks)
            {
                foreach (Shown other in looks) Assert.AreEqual(Pieces(one) == Pieces(other), one.Equals(other));
            }
        }

        static string Pieces(Shown shown)
        {
            var text = new System.Text.StringBuilder();
            foreach (System.Reflection.FieldInfo field in typeof(Shown).GetFields())
            {
                if (!field.IsStatic) text.Append(field.GetValue(shown)).Append(' ');
            }

            return text.ToString();
        }

        [Test]
        public void HeGoesAboutWithTheMunduLetDownAndTheShirtOutside()
        {
            Shown shown = new Wearing(true, true, false).Shown;
            Assert.IsTrue(shown.MunduDown);
            Assert.IsFalse(shown.MunduDownBare, "under a shirt the mundu's top is not seen");
            Assert.IsTrue(shown.ShirtOut);
            Assert.IsFalse(shown.MunduUp);
            Assert.IsFalse(shown.ShirtTucked);
            Assert.AreEqual(UnderCloth.MunduAndShirt, shown.Under, "his body is whole and lies pressed under both");
        }

        [Test]
        public void FoldedUpItLiesOverTheShirtAndHisLegsShow()
        {
            Shown shown = new Wearing(true, true, true).Shown;
            Assert.IsTrue(shown.MunduUpOverShirt);
            Assert.IsTrue(shown.ShirtTucked, "the shirt under the fold");
            Assert.IsFalse(shown.ShirtOut);
            Assert.AreEqual(UnderCloth.ShirtAndMunduUp, shown.Under);
        }

        [Test]
        public void ClothesComeOffAndTheBodyUnderThemIsThere()
        {
            var wearing = new Wearing(true, true, false);
            wearing.Have(true, false);
            Assert.AreEqual(UnderCloth.Mundu, wearing.Shown.Under, "shirt off: his chest as it is");
            Assert.IsFalse(wearing.Shown.ShirtOut);
            Assert.IsTrue(wearing.Shown.MunduDownBare, "and the mundu whole, tied at his waist: nothing is missing between chest and cloth");
            Assert.IsFalse(wearing.Shown.MunduDown);

            wearing.Have(false, true);
            Assert.AreEqual(UnderCloth.Shirt, wearing.Shown.Under, "mundu off: his legs and the boxer as they are, his chest under the shirt");
            Assert.IsTrue(wearing.Shown.ShirtOut, "without a mundu the shirt hangs out");
            Assert.IsFalse(wearing.Shown.MunduDown);
            Assert.IsFalse(wearing.Shown.MunduUp);

            wearing.Have(false, false);
            Assert.AreEqual(UnderCloth.Nothing, wearing.Shown.Under, "in his boxer alone nothing presses on him");
        }

        [Test]
        public void SittingWhatLiesOnHisLapLiesOnTopOfIt()
        {
            var wearing = new Wearing(true, true, true);
            wearing.Sit(true);
            Assert.IsTrue(wearing.Shown.MunduUpSitting, "the lifted front of the folded mundu lies on his lap");
            Assert.IsFalse(wearing.Shown.MunduUp);
            Assert.IsTrue(wearing.Shown.ShirtTucked);

            wearing.Fold(false);
            Assert.IsTrue(wearing.Shown.ShirtOutSitting, "let down, it is the shirt's tail that lies on his lap");
            Assert.IsFalse(wearing.Shown.ShirtOut);
            Assert.IsTrue(wearing.Shown.MunduDown);

            wearing.Sit(false);
            Assert.IsTrue(wearing.Shown.ShirtOut, "he gets up and it hangs again");
        }

        [Test]
        public void HoweverHeIsDressedNothingIsDrawnTwiceAndNothingIsMissing()
        {
            for (int state = 0; state < 16; state++)
            {
                bool mundu = (state & 1) != 0;
                bool shirt = (state & 2) != 0;
                bool folded = (state & 4) != 0;
                bool sitting = (state & 8) != 0;
                var wearing = new Wearing(mundu, shirt, folded);
                wearing.Sit(sitting);
                Shown shown = wearing.Shown;
                string dressed = "mundu " + mundu + ", shirt " + shirt + ", folded " + folded + ", sitting " + sitting;

                int mundus = One(shown.MunduUp) + One(shown.MunduUpOverShirt) + One(shown.MunduUpSitting) + One(shown.MunduDown) + One(shown.MunduDownBare);
                int shirts = One(shown.ShirtOut) + One(shown.ShirtOutSitting) + One(shown.ShirtTucked);
                Assert.AreEqual(One(mundu), mundus, "one mundu when he wears one, none when he does not: " + dressed);
                Assert.AreEqual(One(shirt), shirts, "one shirt when he wears one, none when he does not: " + dressed);
                Assert.AreEqual(!mundu && !shirt, shown.Under == UnderCloth.Nothing, "his body is pressed in only under clothes: " + dressed);
            }
        }

        static int One(bool drawn)
        {
            return drawn ? 1 : 0;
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
        public void BeforeHeRunsHeFoldsItWithHisHandsQuicklyAndStandsUntilItIsDone()
        {
            var wearing = new Wearing(true, true, false);
            wearing.Step(true, true, default);
            Assert.IsTrue(wearing.HoldsHim);
            Assert.IsTrue(wearing.Shown.MunduMoving, "the movement is seen");
            wearing.Pass(0.1f, 1.4f);
            Assert.IsTrue(wearing.HoldsHim, "he is still coming to a stand");
            for (float t = 0f; t < Folding.QuicklySeconds; t += 0.05f)
            {
                wearing.Step(true, true, default);
                wearing.Pass(0.05f, 0f);
            }

            Assert.IsFalse(wearing.HoldsHim, "and off he goes");
            Assert.IsTrue(wearing.Shown.MunduUpOverShirt);
            wearing.Step(true, true, default);
            Assert.IsFalse(wearing.HoldsHim, "once is enough");
        }

        [Test]
        public void WithSomebodyAfterHimOrInTheAirThereIsNoTimeForThat()
        {
            var hunted = new Wearing(true, true, false);
            hunted.Step(true, true, default, true);
            Assert.IsTrue(hunted.Folded);
            Assert.IsFalse(hunted.HoldsHim);

            var jumper = new Wearing(true, true, false);
            jumper.Step(true, true, default);
            jumper.Step(false, true, default);
            Assert.IsFalse(jumper.HoldsHim, "he jumps in the middle of it");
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
            Assert.AreEqual(UnderCloth.Mundu, wearing.Shown.Under, "his chest is seen as it is");

            wearing.Step(true, false, new DressKeys(false, false, true));
            Assert.IsFalse(wearing.HasMundu, "mundu off");
            Assert.AreEqual(UnderCloth.Nothing, wearing.Shown.Under, "the boxer and the whole leg are seen as they are");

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

        [Test]
        public void WhileHisHandsAreAtItOnlyTheMovingClothIsDrawn()
        {
            var wearing = new Wearing(true, true, false);
            wearing.Step(true, false, true);
            Assert.IsTrue(wearing.Folded, "it is as good as folded");
            Shown shown = wearing.Shown;
            Assert.IsTrue(shown.MunduMoving);
            Assert.IsFalse(shown.MunduUp || shown.MunduUpOverShirt || shown.MunduDown || shown.MunduDownBare);
            Assert.IsTrue(shown.ShirtOut, "his shirt still hangs outside");
            wearing.Pass(Folding.UpSeconds * 0.8f, 0f);
            Assert.IsTrue(wearing.Shown.ShirtTucked, "now the fold lies over it");
            wearing.Pass(Folding.UpSeconds, 0f);
            Assert.IsFalse(wearing.Shown.MunduMoving);
            Assert.IsTrue(wearing.Shown.MunduUpOverShirt);
        }

        [Test]
        public void AStepEndsItAndTheMunduIsFolded()
        {
            var wearing = new Wearing(true, false, false);
            wearing.Step(true, false, true);
            wearing.Pass(0.5f, 0f);
            Assert.IsTrue(wearing.Shown.MunduMoving);
            wearing.Pass(0.02f, 1.3f);
            Assert.IsFalse(wearing.Shown.MunduMoving);
            Assert.IsTrue(wearing.Shown.MunduUp);
        }
    }
}
