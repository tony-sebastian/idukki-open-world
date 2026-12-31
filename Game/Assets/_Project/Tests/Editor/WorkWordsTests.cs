using System;
using Idukki.Rules.Work;
using NUnit.Framework;

namespace Idukki.Tests
{
    /// <summary>What is said and written about passengers and loads (Rules/Work: RideWords, Load).</summary>
    public sealed class WorkWordsTests
    {
        [Test]
        public void Every_news_of_a_ride_is_told_in_words_or_with_its_figures()
        {
            foreach (RideNews news in Enum.GetValues(typeof(RideNews)))
            {
                bool withFigures = news is RideNews.WhereTo or RideNews.Earned;
                Assert.AreEqual(withFigures, RideWords.Notice(news).Length == 0, news.ToString());
            }
        }

        [Test]
        public void Every_news_of_a_load_is_told_in_words_or_with_its_figures()
        {
            foreach (DeliveryNews news in Enum.GetValues(typeof(DeliveryNews)))
            {
                bool withFigures = news is DeliveryNews.WhereTo or DeliveryNews.DeliveredWhole or DeliveryNews.DeliveredSpoilt;
                Assert.AreEqual(withFigures, Load.All[0].Notice(news).Length == 0, news.ToString());
            }
        }

        [Test]
        public void Where_to_names_the_place_whichever_way_it_is_asked([Values(0, 1, 2, 3, 1000)] int which)
        {
            Spoken asked = RideWords.WhereTo("Meenmutty", which);
            StringAssert.Contains("Meenmutty", asked.Said);
            StringAssert.Contains("Meenmutty", asked.Means);
        }

        [Test]
        public void The_thanks_go_by_the_bumps()
        {
            Assert.AreNotEqual(RideWords.Thanks(0).Said, RideWords.Thanks(1).Said);
            Assert.AreEqual(RideWords.Thanks(1).Said, RideWords.Thanks(2).Said);
            Assert.AreNotEqual(RideWords.Thanks(2).Said, RideWords.Thanks(3).Said);
        }

        [Test]
        public void A_trader_gives_what_his_board_says_and_the_barber_nothing()
        {
            Assert.AreEqual("pepper", Load.Of("Pepper and coffee").Name);
            Assert.IsNull(Load.Of("Barber"));
            StringAssert.Contains("kurumulaku", Load.Of("Pepper and coffee").WhereTo("Meenmutty").Said);
        }

        [Test]
        public void A_load_that_waits_is_offered_before_passengers_and_those_only_for_a_moment()
        {
            Assert.AreEqual("Load pepper", RideWords.Offer(true, "Load pepper", true));
            Assert.AreEqual("Take passengers", RideWords.Offer(true, "", true));
            Assert.AreEqual("", RideWords.Offer(true, "", false));
            Assert.AreEqual("", RideWords.Offer(false, "Load pepper", true), "he has somebody or something with him");
        }
    }
}
