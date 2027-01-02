using System.IO;
using Idukki.Core;
using Idukki.Rules.Saves;
using NUnit.Framework;

namespace Idukki.Tests
{
    /// <summary>The file of the saved game on the disk: nothing that goes wrong with it costs the player more than his last step.</summary>
    public sealed class SaveGameTests
    {
        string _folder;
        string _before;

        string Main => Path.Combine(_folder, "save.json");

        [SetUp]
        public void AFolderOfItsOwn()
        {
            _before = SaveGame.FilePath;
            _folder = Path.Combine(Path.GetTempPath(), "save-" + Path.GetRandomFileName());
            SaveGame.FilePath = Main;
        }

        [TearDown]
        public void PutBack()
        {
            SaveGame.FilePath = _before;
            if (Directory.Exists(_folder))
            {
                Directory.Delete(_folder, true);
            }
        }

        static void WriteWith(int money)
        {
            SaveGame.Current.Money = money;
            Assert.IsTrue(SaveGame.Write());
        }

        // As the game does on its next start.
        void StartAgain() => SaveGame.FilePath = Main;

        [Test]
        public void WhatIsSavedIsThereOnTheNextStart()
        {
            WriteWith(77);
            StartAgain();
            Assert.AreEqual(77, SaveGame.Current.Money);
            Assert.IsFalse(File.Exists(Main + ".new"));
        }

        [Test]
        public void AFileCutShortCostsOnlyTheLastSave()
        {
            WriteWith(77);
            WriteWith(88);
            File.WriteAllText(Main, File.ReadAllText(Main)[..40]);
            StartAgain();
            Assert.AreEqual(77, SaveGame.Current.Money, "the one before");
            Assert.IsTrue(File.Exists(Path.Combine(_folder, "save.unreadable.json")), "kept aside");
        }

        [Test]
        public void AFileOfANewerGameIsLeftAloneAndFoundAgain()
        {
            const string newer = "{\"Version\": 99, \"ReadableFrom\": 99, \"Purse\": {}}";
            Directory.CreateDirectory(_folder);
            File.WriteAllText(Main, newer);
            StartAgain();
            Assert.AreEqual(SavedGame.StartingMoney, SaveGame.Current.Money, "ours begins anew");
            WriteWith(5);
            Assert.AreEqual(newer, File.ReadAllText(Main), "not touched");
            StartAgain();
            Assert.AreEqual(5, SaveGame.Current.Money, "and ours goes on with its own");
        }

        [Test]
        public void WithNothingReadableHeBeginsAnew()
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllText(Main, "");
            StartAgain();
            Assert.AreEqual(SavedGame.StartingMoney, SaveGame.Current.Money);
        }
    }
}
