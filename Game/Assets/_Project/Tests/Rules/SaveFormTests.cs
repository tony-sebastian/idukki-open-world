using System;
using System.Collections.Generic;
using System.Linq;
using Idukki.Rules.Saves;
using NUnit.Framework;
using OpenWorld.Rules.Saves;

namespace Idukki.Tests
{
    /// <summary>An update of the game never costs the player what he has, and neither does going back to the version before.</summary>
    public sealed class SaveFormTests
    {
        // As the game of 2027-01-02 wrote it (build eceb254). Files of this kind are on players' machines: this text is never changed.
        const string Version1 =
            "{\n    \"Version\": 1,\n    \"Money\": 437250,\n    \"Health\": 82.5,\n    \"Home\": \"Home\",\n    \"Clothes\": [\n        \"Kaili, blue\"\n"
            + "    ],\n"
            + "    \"Wearing\": \"Kaili, blue\",\n    \"Hour\": 18.25,\n    \"Houses\": [\n        \"House by the club\",\n        \"മല വീട്\"\n    ]\n}";

        [Test]
        public void AFileOfVersionOneIsReadWhole()
        {
            SaveRead read = SaveForm.Read(Version1);
            Assert.AreEqual(SaveForm.Version == 1 ? SaveIs.Good : SaveIs.Older, read.Is, read.Said);
            SavedGame game = read.Game;
            Assert.AreEqual(437250, game.Money);
            Assert.AreEqual(82.5f, game.Health);
            Assert.AreEqual("Home", game.Home);
            Assert.AreEqual("Kaili, blue", game.Wearing);
            CollectionAssert.AreEqual(new[] { "Kaili, blue" }, game.Clothes);
            CollectionAssert.AreEqual(new[] { "House by the club", "മല വീട്" }, game.Houses);
            Assert.AreEqual(18.25f, game.Hour);
        }

        [Test]
        public void WhatIsWrittenIsReadTheSame()
        {
            var game = new SavedGame
            {
                Money = 12,
                Health = 33.25f,
                Home = "A \"house\"\nwith \\ signs",
                Hour = 23.5f,
                Wearing = "വെള്ള മുണ്ട്",
            };
            game.Houses.Add("x");
            SavedGame again = SaveForm.Read(SaveForm.Write(game)).Game;
            Assert.AreEqual(SaveForm.Write(game), SaveForm.Write(again));
            Assert.AreEqual(game.Home, again.Home);
            Assert.AreEqual(game.Wearing, again.Wearing);
        }

        [Test]
        public void WhatAnOlderFileDoesNotHaveGetsItsUsualValue()
        {
            SaveRead read = SaveForm.Read("{\"Version\": 1, \"Money\": 5}");
            Assert.AreEqual(5, read.Game.Money);
            Assert.AreEqual(100f, read.Game.Health);
            Assert.AreEqual(SavedGame.Morning, read.Game.Hour);
            Assert.IsEmpty(read.Game.Houses);
        }

        [Test]
        public void WhatANewerGameAddedIsKeptAndWrittenBack()
        {
            const string newer =
                "{\"Version\": 1, \"ReadableFrom\": 1, \"Money\": 5, \"Missions\": [{\"Name\": \"first\", \"Done\": true}, null, 2.5], \"Fame\": 7}";
            SavedGame game = SaveForm.Read(newer).Game;
            game.Money = 9;
            Dictionary<string, object> written = Json.Read(SaveForm.Write(game));
            Assert.AreEqual(9.0, written["Money"]);
            Assert.AreEqual(7.0, written["Fame"]);
            var missions = (List<object>)written["Missions"];
            Assert.AreEqual("first", ((Dictionary<string, object>)missions[0])["Name"]);
            Assert.AreEqual(true, ((Dictionary<string, object>)missions[0])["Done"]);
            Assert.AreEqual(2.5, missions[2]);
        }

        [Test]
        public void ANewerFormThatOursCanStillPlayWithKeepsItsNumber()
        {
            SaveRead read = SaveForm.Read("{\"Version\": 90, \"ReadableFrom\": 1, \"Money\": 5}");
            Assert.AreEqual(SaveIs.Good, read.Is);
            Assert.AreEqual(
                90.0,
                Json.Read(SaveForm.Write(read.Game))["Version"],
                "or the newer game would bring it up to date a second time"
            );
        }

        [Test]
        public void ANewerFormThatOursCannotReadIsNotCalledBroken()
        {
            Assert.AreEqual(SaveIs.TooNew, SaveForm.Read("{\"Version\": 90, \"ReadableFrom\": 89, \"Money\": 5}").Is);
            Assert.AreEqual(SaveIs.TooNew, SaveForm.Read("{\"Version\": 90, \"Money\": 5}").Is);
        }

        [Test]
        public void AnOldFileGoesThroughEveryStepInTurn()
        {
            var steps = new Action<Dictionary<string, object>>[]
            {
                file => file["Money"] = (double)file["Paise"] / 100,
                file => file["Houses"] = new List<object> { file["House"] },
            };
            SaveRead read = SaveForm.Read("{\"Version\": 1, \"Paise\": 5000, \"House\": \"hill\"}", steps);
            Assert.AreEqual(SaveIs.Older, read.Is);
            Assert.AreEqual(50, read.Game.Money);
            Assert.AreEqual("hill", read.Game.Houses.Single());
            read = SaveForm.Read("{\"Version\": 2, \"Money\": 7, \"House\": \"hill\"}", steps);
            Assert.AreEqual(7, read.Game.Money, "the first step is behind it");
        }

        [Test]
        public void AStepThatDoesNotFindWhatItNeedsSaysBrokenAndDoesNotThrow()
        {
            var steps = new Action<Dictionary<string, object>>[] { file => file["Money"] = (double)file["Paise"] };
            Assert.AreEqual(SaveIs.Broken, SaveForm.Read("{\"Version\": 1}", steps).Is);
            Assert.AreEqual(SaveIs.Broken, SaveForm.Read("{\"Version\": 1, \"Paise\": \"many\"}", steps).Is);
        }

        [Test]
        public void AFileCutShortAnywhereIsBrokenAndNothingWorse()
        {
            string whole = Version1.TrimEnd();
            for (int i = 0; i < whole.Length; i++)
            {
                Assert.AreEqual(SaveIs.Broken, SaveForm.Read(whole[..i]).Is, $"{i} letters of it");
            }
        }

        [TestCase(null)]
        [TestCase("[]")]
        [TestCase("{}")]
        [TestCase("{\"Version\": 0}")]
        [TestCase("{\"Version\": \"1\"}")]
        [TestCase("{\"Version\": 1} and more")]
        [TestCase("{\"Version\": 1, \"Home\": \"\\u12\"}")]
        [TestCase("\0\0\0\0\0\0")]
        public void WhatIsNoSavedGameIsBroken(string text) => Assert.AreEqual(SaveIs.Broken, SaveForm.Read(text).Is);

        [Test]
        public void ValuesThatMakeNoSenseAreMadeGood()
        {
            SavedGame game = SaveForm
                .Read(
                    "{\"Version\": 1, \"Money\": -4, \"Health\": 900, \"Hour\": 31, \"Houses\": [1, \"a\", null], \"Clothes\": \"none\", \"Home\": 3}"
                )
                .Game;
            Assert.AreEqual(0, game.Money);
            Assert.AreEqual(100f, game.Health);
            Assert.AreEqual(SavedGame.Morning, game.Hour);
            CollectionAssert.AreEqual(new[] { "a" }, game.Houses);
            Assert.IsEmpty(game.Clothes);
            Assert.AreEqual("", game.Home);
        }

        [Test]
        public void AVeryDeepFileDoesNotBringTheGameDown() => Assert.AreEqual(SaveIs.Broken, SaveForm.Read(new string('[', 100000)).Is);

        [TestCase(0, "\u20b9 0")]
        [TestCase(999, "\u20b9 999")]
        [TestCase(150000, "\u20b9 1,50,000")]
        [TestCase(-12345678, "-\u20b9 1,23,45,678")]
        [TestCase(int.MinValue, "-\u20b9 2,14,74,83,648")]
        public void RupeesAreWrittenAsInIndia(int amount, string written) => Assert.AreEqual(written, Rupees.Written(amount));
    }
}
