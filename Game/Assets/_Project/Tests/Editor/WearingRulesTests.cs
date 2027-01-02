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
            for (int k = 0; k < 16; k++)
            {
                looks.Add(new Shown((k & 1) > 0, (k & 2) > 0, (k & 4) > 0, (k & 8) > 0));
            }

            foreach (Shown one in looks)
            {
                foreach (Shown other in looks)
                {
                    Assert.AreEqual(Pieces(one) == Pieces(other), one.Equals(other));
                }
            }
        }

        static string Pieces(Shown shown)
        {
            var text = new System.Text.StringBuilder();
            foreach (System.Reflection.FieldInfo field in typeof(Shown).GetFields())
            {
                if (!field.IsStatic)
                {
                    text.Append(field.GetValue(shown)).Append(' ');
                }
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
            Assert.IsTrue(
                wearing.Shown.MunduDownBare,
                "and the mundu whole, tied at his waist: nothing is missing between chest and cloth"
            );
            Assert.IsFalse(wearing.Shown.MunduDown);

            wearing.Have(false, true);
            Assert.AreEqual(
                UnderCloth.Shirt,
                wearing.Shown.Under,
                "mundu off: his legs and the boxer as they are, his chest under the shirt"
            );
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
            wearing.Sit(true, astride: true);
            Assert.IsTrue(
                wearing.Shown.MunduAstride && wearing.Folded && !wearing.Shown.MunduDown,
                "one cloth round both legs: astride it is pushed up"
            );
            wearing.Sit(true);
            Assert.IsFalse(wearing.Shown.MunduAstride);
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

                int mundus =
                    One(shown.MunduUp)
                    + One(shown.MunduUpOverShirt)
                    + One(shown.MunduUpSitting)
                    + One(shown.MunduDown)
                    + One(shown.MunduDownBare);
                int shirts = One(shown.ShirtOut) + One(shown.ShirtOutSitting) + One(shown.ShirtTucked);
                Assert.AreEqual(One(mundu), mundus, "one mundu when he wears one, none when he does not: " + dressed);
                Assert.AreEqual(One(shirt), shirts, "one shirt when he wears one, none when he does not: " + dressed);
                Assert.AreEqual(
                    !mundu && !shirt,
                    shown.Under == UnderCloth.Nothing,
                    "his body is pressed in only under clothes: " + dressed
                );
            }
        }

        static int One(bool drawn)
        {
            return drawn ? 1 : 0;
        }

        static readonly OnFootNow Stands = new OnFootNow(true, false, false, false);
        static readonly OnFootNow Walks = new OnFootNow(true, false, true, false);
        static readonly OnFootNow Runs = new OnFootNow(true, false, true, true);
        static readonly OnFootNow Jumps = new OnFootNow(false, false, true, true);
        static readonly OnFootNow Swims = new OnFootNow(false, true, true, false);
        static readonly DressKeys FoldKey = new DressKeys(true, false, false);

        [Test]
        public void NothingButHisKeyFoldsIt()
        {
            var wearing = new Wearing(true, true, false);
            foreach (OnFootNow does in new[] { Stands, Walks, Runs, Jumps })
            {
                wearing.Step(does, default);
                Assert.IsFalse(wearing.Folded, "it stays down");
                Assert.IsFalse(wearing.HoldsHim);
            }

            wearing.Step(Stands, FoldKey);
            wearing.Pass(Folding.UpSeconds);
            foreach (OnFootNow does in new[] { Runs, Jumps, Swims, Walks, Stands })
            {
                wearing.Step(does, default);
                Assert.IsTrue(wearing.Folded, "and up it stays until he lets it down");
            }
        }

        [Test]
        public void HeRunsSlowerInItAtTheAnkle()
        {
            var wearing = new Wearing(true, true, false);
            Assert.AreEqual(Wearing.RunsAtTheAnkle, wearing.Pace(true));
            Assert.AreEqual(1f, wearing.Pace(false), "walking it is no hindrance");
            wearing.Fold(true);
            Assert.AreEqual(1f, wearing.Pace(true), "folded he runs as fast as he can");
            wearing.Have(false, true);
            wearing.Fold(false);
            Assert.AreEqual(1f, wearing.Pace(true), "and without one too");
        }

        [Test]
        public void WhileHeClimbsOrSwimsItIsUpAndThenAsItWas()
        {
            var wearing = new Wearing(true, true, false);
            wearing.Step(Swims, default);
            Assert.IsTrue(wearing.Shown.MunduUpOverShirt);
            wearing.Step(Walks, default);
            Assert.IsTrue(wearing.Shown.MunduDown);
        }

        [Test]
        public void BothWaysAreSeenAlsoWhenHeWantsToGoOn([Values(true, false)] bool up, [Values(true, false)] bool running)
        {
            var wearing = new Wearing(true, true, !up);
            OnFootNow goes = running ? Runs : Walks;
            wearing.Step(goes, FoldKey);
            Assert.AreEqual(up, wearing.Folded);
            float seen = 0f;
            for (; seen < 10f && wearing.HoldsHim; seen += 0.02f)
            {
                Assert.IsTrue(wearing.Shown.MunduMoving, "the movement is seen");
                Assert.AreEqual(0f, wearing.Pace(running), "he stands for it");
                wearing.Pass(0.02f);
                wearing.Step(goes, default);
            }

            Assert.That(seen, Is.InRange(1f, 1.6f), "quicker, for he wants to go on, but to be seen");
            Assert.IsFalse(wearing.Shown.MunduMoving);
        }

        [Test]
        public void ToldToGoInTheMiddleOfItHeDoesTheRestQuickerWithoutAJump()
        {
            var wearing = new Wearing(true, true, false);
            wearing.Step(Stands, FoldKey);
            wearing.Pass(Folding.UpSeconds * 0.5f);
            wearing.Step(Walks, default);
            Assert.AreEqual(0.5f, wearing.Movement.Part, 1e-4f);
            wearing.Pass(Folding.QuicklySeconds * 0.5f + 0.01f);
            Assert.IsFalse(wearing.HoldsHim);
        }

        [Test]
        public void InTheAirOrInWaterThereAreNoHandsForIt()
        {
            var wearing = new Wearing(true, true, false);
            wearing.Step(Jumps, FoldKey);
            Assert.IsFalse(wearing.Folded);
            wearing.Step(Stands, FoldKey);
            wearing.Step(Jumps, default);
            Assert.IsFalse(wearing.HoldsHim, "he jumps in the middle of it");
            Assert.IsTrue(wearing.Folded, "and it is as it was going to be");
        }

        [Test]
        public void HisKeysTakeTheShirtAndTheMunduOffAndPutThemOn()
        {
            var wearing = new Wearing(true, true, false);
            wearing.Step(Stands, new DressKeys(false, true, false));
            Assert.IsFalse(wearing.HasShirt, "shirt off");
            Assert.AreEqual(UnderCloth.Mundu, wearing.Shown.Under, "his chest is seen as it is");

            wearing.Step(Stands, new DressKeys(false, false, true));
            Assert.IsFalse(wearing.HasMundu, "mundu off");
            Assert.AreEqual(UnderCloth.Nothing, wearing.Shown.Under, "the boxer and the whole leg are seen as they are");

            wearing.Step(Stands, new DressKeys(false, true, true));
            Assert.IsTrue(wearing.HasShirt);
            Assert.IsTrue(wearing.HasMundu, "both on again");
        }

        [Test]
        public void ClothesAreChangedStandingOrAtAWalkNeverAtARunOrInTheAir()
        {
            var wearing = new Wearing(true, true, false);
            wearing.Step(Runs, new DressKeys(false, true, true));
            Assert.IsTrue(wearing.HasShirt, "not at a run");
            Assert.IsTrue(wearing.HasMundu);

            wearing.Step(Jumps, new DressKeys(false, true, true));
            Assert.IsTrue(wearing.HasShirt, "not in the air");
            Assert.IsTrue(wearing.HasMundu);
        }

        [Test]
        public void AMunduPutOnAgainIsLetDown()
        {
            var wearing = new Wearing(true, true, true);
            wearing.Step(Stands, new DressKeys(false, false, true));
            Assert.IsFalse(wearing.HasMundu);

            wearing.Step(Stands, new DressKeys(false, false, true));
            Assert.IsTrue(wearing.HasMundu);
            Assert.IsFalse(wearing.Folded, "he puts it on the way he goes about");
            Assert.IsTrue(wearing.Shown.MunduDown);
        }

        [Test]
        public void WithNoMunduOnNothingIsFolded()
        {
            var wearing = new Wearing(false, true, false);
            wearing.Step(Runs, FoldKey);
            Assert.IsFalse(wearing.Folded);
            Assert.IsFalse(wearing.Shown.MunduUp);
        }

        [Test]
        public void WhileHisHandsAreAtItOnlyTheMovingClothIsDrawn()
        {
            var wearing = new Wearing(true, true, false);
            wearing.Step(Stands, FoldKey);
            Assert.IsTrue(wearing.Folded, "it is as good as folded");
            Shown shown = wearing.Shown;
            Assert.IsTrue(shown.MunduMoving);
            Assert.IsFalse(shown.MunduUp || shown.MunduUpOverShirt || shown.MunduDown || shown.MunduDownBare);
            Assert.IsTrue(shown.ShirtOut, "his shirt still hangs outside");
            wearing.Pass(Folding.UpSeconds * 0.8f);
            Assert.IsTrue(wearing.Shown.ShirtTucked, "now the fold lies over it");
            wearing.Pass(Folding.UpSeconds);
            Assert.IsFalse(wearing.Shown.MunduMoving);
            Assert.IsTrue(wearing.Shown.MunduUpOverShirt);
        }

        [Test]
        public void SkinUnderClothIsNotDrawnButWhileTheMunduMovesHeIsWhole()
        {
            var wearing = new Wearing(true, true, false);
            Assert.IsTrue(wearing.Shown.CoveredSkinLeftOut && wearing.Shown.BoxerLeftOut);
            wearing.BeginToFold(true);
            Assert.IsFalse(wearing.Shown.CoveredSkinLeftOut || wearing.Shown.BoxerLeftOut, "his legs are seen as he lifts it");
            wearing.Pass(Folding.UpSeconds);
            Assert.IsTrue(wearing.Shown.CoveredSkinLeftOut);
            Assert.IsTrue(wearing.Shown.BoxerLeftOut, "folded, and the eye as high as it always is: nobody sees it");
            wearing.Sit(true);
            Assert.AreEqual(UnderCloth.SeatedInShirtAndMundu, wearing.Shown.Skin);
            Assert.IsTrue(wearing.Shown.BoxerLeftOut);
        }

        [Test]
        public void HeFoldsHisMunduBeforeHeGetsOnAMotorcycle()
        {
            var wearing = new Wearing(true, true, false);
            var first = new FoldsFirst();
            Assert.IsTrue(first.MayGetOn(false, wearing.ReadyToRide), "into the jeep as he is");
            Assert.IsFalse(first.MayGetOn(true, wearing.ReadyToRide));
            wearing.FoldToRide();
            Assert.IsTrue(wearing.HoldsHim);
            wearing.Pass(Folding.QuicklySeconds * 0.5f);
            Assert.IsFalse(first.Step(true, wearing.ReadyToRide), "his hands are still at it");
            wearing.Pass(Folding.QuicklySeconds * 0.6f);
            Assert.IsTrue(first.Step(true, wearing.ReadyToRide), "now he gets on");
            Assert.IsFalse(first.Step(true, wearing.ReadyToRide), "once");
            wearing.Sit(true, true);
            wearing.Sit(false);
            Assert.IsTrue(wearing.Folded, "and getting off he wears it as he folded it");
        }

        [Test]
        public void HeDoesNotGetOnWhenTheMachineIsGoneOrHeNeedNotFold()
        {
            var first = new FoldsFirst();
            Assert.IsTrue(first.MayGetOn(true, new Wearing(false, true, false).ReadyToRide), "without a mundu");
            Assert.IsTrue(first.MayGetOn(true, new Wearing(true, true, true).ReadyToRide), "folded already");
            Assert.IsFalse(first.MayGetOn(true, false));
            Assert.IsFalse(first.Step(false, false));
            Assert.IsFalse(first.Step(true, true), "he had gone away");
        }

        [Test]
        public void LookedAtFromBelowHisLegsAndHisBoxerAreThere()
        {
            var wearing = new Wearing(true, true, true);
            wearing.SeenFrom(1.6f);
            Assert.IsTrue(wearing.Shown.BoxerLeftOut);
            wearing.SeenFrom(0.3f);
            Assert.IsFalse(wearing.Shown.BoxerLeftOut);
            Assert.AreEqual(UnderCloth.Shirt, wearing.Shown.Skin, "his legs whole, and still no skin under his shirt");
            wearing.SeenFrom(0.8f);
            Assert.IsFalse(wearing.Shown.BoxerLeftOut, "not to and fro at the border");
            wearing.SeenFrom(0.9f);
            Assert.IsTrue(wearing.Shown.BoxerLeftOut);
        }

        [Test]
        public void WhileHeSwimsHisLegsAndHisBoxerAreThere()
        {
            var wearing = new Wearing(true, true, false);
            wearing.Step(new OnFootNow(false, true, false, false), default);
            Assert.IsTrue(wearing.Folded && !wearing.Shown.BoxerLeftOut);
            Assert.AreEqual(UnderCloth.Shirt, wearing.Shown.Skin);
        }

        [Test]
        public void OnNoSeatIsSkinDrawnUnderAShirtOrABoxerUnderAMundu([Values] bool mundu, [Values] bool folded, [Values] bool astride)
        {
            var shown = new Shown(mundu, folded, true, true, null, astride);
            Assert.AreEqual(mundu ? UnderCloth.SeatedInShirtAndMundu : UnderCloth.Shirt, shown.Skin);
            Assert.AreEqual(mundu, shown.BoxerLeftOut);
            Assert.AreEqual(
                mundu ? UnderCloth.SeatedInMundu : UnderCloth.Nothing,
                new Shown(mundu, folded, false, true, null, astride).Skin
            );
        }
    }
}
