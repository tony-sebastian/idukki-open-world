using System.Collections.Generic;
using Idukki.Rules.Home;
using NUnit.Framework;

namespace Idukki.Tests.Editor
{
    /// <summary>His houses, his bed, a counter and his vehicle in the yard: code tests, no engine.</summary>
    public sealed class HomeRulesTests
    {
        static HouseHere Among(params HouseNear[] houses)
        {
            return Doorstep.Among(new List<HouseNear>(houses));
        }

        [Test]
        public void AtHisOwnBedHeCanSleepAndAtADoorForSaleHeCanBuy()
        {
            var far = new HouseNear(true, 40f, 35f);
            Assert.AreEqual(HomeOffer.Nothing, Among(far).Offer);
            Assert.AreEqual(-1, Among(far).Index);
            Assert.AreEqual(-1, Among().Index, "no houses at all");

            HouseHere bed = Among(far, new HouseNear(true, Doorstep.AtBed - 0.1f, 6f));
            Assert.AreEqual(HomeOffer.Sleep, bed.Offer);
            Assert.AreEqual(1, bed.Index, "the house whose bed it is");
            Assert.AreEqual(
                HomeOffer.Nothing,
                Among(new HouseNear(true, Doorstep.AtBed + 0.1f, 0.5f)).Offer,
                "his own door offers nothing"
            );

            HouseHere door = Among(new HouseNear(false, 9f, Doorstep.AtDoor - 0.1f), far);
            Assert.AreEqual(HomeOffer.BuyHouse, door.Offer);
            Assert.AreEqual(0, door.Index);
            Assert.AreEqual(
                HomeOffer.Nothing,
                Among(new HouseNear(false, 0.5f, Doorstep.AtDoor + 0.1f)).Offer,
                "a bed that is not his is not his to sleep in"
            );
        }

        [Test]
        public void TheKeyDoesWhatIsOfferedAndNothingWhileAMenuIsOpen()
        {
            Assert.AreEqual(HomeDeed.Sleep, Doorstep.Deed(HomeOffer.Sleep, false, false, false, true));
            Assert.AreEqual(HomeDeed.BuyHouse, Doorstep.Deed(HomeOffer.BuyHouse, false, false, false, true));
            Assert.AreEqual(HomeDeed.BuyAtCounter, Doorstep.Deed(HomeOffer.Nothing, true, false, false, true));
            Assert.AreEqual(
                HomeDeed.OpenShop,
                Doorstep.Deed(HomeOffer.Nothing, true, true, false, true),
                "a shop that asks no price lets him try things on"
            );
            Assert.AreEqual(HomeDeed.Nothing, Doorstep.Deed(HomeOffer.Nothing, false, false, false, true), "nothing is here");
            foreach (HomeOffer offer in new[] { HomeOffer.Sleep, HomeOffer.BuyHouse, HomeOffer.Nothing })
            {
                Assert.AreEqual(HomeDeed.Nothing, Doorstep.Deed(offer, true, false, false, false), "no key, no deed");
                Assert.AreEqual(HomeDeed.Nothing, Doorstep.Deed(offer, true, true, true, true), "a menu is open: the key is the menu's");
            }
        }

        // The owner, 2027-01-01: "let me stay in the room, then I can open the door myself ... from outside also".
        [Test]
        public void HisOwnDoorHeOpensAndShutsHimselfAndNobodyElsesOpens()
        {
            var shut = new HouseNear(true, 5f, 1f, Doorstep.AtLeaf - 0.1f);
            Assert.AreEqual(HomeOffer.OpenDoor, Among(shut).Offer);
            Assert.AreEqual(HomeOffer.CloseDoor, Among(new HouseNear(true, 5f, 1f, 1f, true)).Offer);
            Assert.AreEqual(HomeOffer.Sleep, Among(new HouseNear(true, 1f, 1f, 1f)).Offer, "his bed comes first");
            Assert.AreEqual(HomeOffer.Nothing, Among(new HouseNear(true, 5f, 3f, Doorstep.AtLeaf + 0.1f)).Offer);
            Assert.AreEqual(HomeOffer.BuyHouse, Among(new HouseNear(false, 5f, 1f, 1f)).Offer, "not his");
            Assert.AreEqual(HomeDeed.TurnDoor, Doorstep.Deed(HomeOffer.OpenDoor, false, false, false, true));
            Assert.AreEqual(HomeDeed.TurnDoor, Doorstep.Deed(HomeOffer.CloseDoor, false, false, false, true));
            Assert.AreEqual(HomeDeed.Nothing, Doorstep.Deed(HomeOffer.OpenDoor, false, false, false, false));
            Assert.AreEqual("Open the door", HomeWords.Offer(HomeOffer.OpenDoor, "", ""));
            Assert.AreEqual("Close the door", HomeWords.Offer(HomeOffer.CloseDoor, "", ""));
        }

        [Test]
        public void WhatIsSaidAtABedADoorAndACounter()
        {
            Assert.AreEqual("Sleep and save", HomeWords.Offer(HomeOffer.Sleep, "The house by the club", "Rs 0"));
            Assert.AreEqual(
                "Buy The house by the club for Rs 4,50,000",
                HomeWords.Offer(HomeOffer.BuyHouse, "The house by the club", "Rs 4,50,000")
            );
            Assert.AreEqual("", HomeWords.Offer(HomeOffer.Nothing, "", ""));
            Assert.AreEqual("Tea, Rs 10", HomeWords.AtCounter("Tea", "Rs 10", false));
            Assert.AreEqual("Clothes", HomeWords.AtCounter("Clothes", "Rs 0", true));
            Assert.AreEqual("You have Rs 90 left", HomeWords.AfterTheCounter(true, "Rs 90"));
            Assert.AreEqual("You have Rs 5, not enough", HomeWords.AfterTheCounter(false, "Rs 5"));
            Assert.AreEqual("The house by the club is yours", HomeWords.AfterTheDoor(true, "The house by the club", "Rs 12"));
            Assert.AreEqual("You have Rs 12, not enough", HomeWords.AfterTheDoor(false, "The house by the club", "Rs 12"));
            Assert.AreEqual("Saved", HomeWords.AfterSleep(true));
            StringAssert.Contains("could not be saved", HomeWords.AfterSleep(false));
        }

        [Test]
        public void ANoticeGoesAwayByItselfAndANewOneTakesItsPlace()
        {
            var notice = new Notice();
            Assert.AreEqual("", notice.Words);
            notice.Step(10f);
            notice.Say("Saved");
            notice.Step(Notice.ShownFor - 0.5f);
            Assert.AreEqual("Saved", notice.Words, "still there");
            notice.Say("Tea, thank you");
            notice.Step(Notice.ShownFor - 0.5f);
            Assert.AreEqual("Tea, thank you", notice.Words, "the new one has its own time");
            notice.Step(1f);
            Assert.AreEqual("", notice.Words);
        }

        [Test]
        public void TheScreenGoesDarkFasterThanItLiftsAndStaysBetweenNothingAndAll()
        {
            float dark = Darkness.Begins;
            int falling = 0;
            for (; dark < 1f; falling++)
            {
                dark = Darkness.Darker(dark, 0.02f);
            }

            Assert.AreEqual(1f, dark, "never darker than dark");
            int lifting = 0;
            for (; dark > 0f; lifting++)
            {
                dark = Darkness.Lighter(dark, 0.02f);
            }

            Assert.AreEqual(0f, dark, "never lighter than light");
            Assert.Less(falling, lifting, "he falls asleep faster than he wakes");
            Assert.AreEqual(1f / Darkness.Falls, falling * 0.02f, 0.05f);
            Assert.AreEqual(1f / Darkness.Lifts, lifting * 0.02f, 0.05f);
        }

        [Test]
        public void HisVehicleIsBroughtHomeUnlessItStandsInTheYardWhole()
        {
            bool there = Yard.StandsThere(true, 12f, 0.99f);
            Assert.IsTrue(there);
            Assert.IsFalse(Yard.MustBeBrought(there, false), "it stands there whole: it is left alone");
            Assert.IsTrue(Yard.MustBeBrought(there, true), "dented: mended where it stands");
            Assert.IsTrue(Yard.MustBeBrought(Yard.StandsThere(true, Yard.Reach + 5f, 0.99f), false), "left down the road");
            Assert.IsTrue(Yard.MustBeBrought(Yard.StandsThere(true, 3f, 0.2f), false), "on its side in the yard");
            Assert.IsTrue(Yard.MustBeBrought(Yard.StandsThere(false, 3f, 0.99f), false), "cleared away after it burnt");
        }
    }
}
