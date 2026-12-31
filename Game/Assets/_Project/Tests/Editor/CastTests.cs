using System.IO;
using System.Linq;
using Idukki.Editor.World;
using NUnit.Framework;

namespace Idukki.Tests.Editor
{
    /// <summary>Another person can take the player's place by one name in one file (docs/CHARACTERS.md, "A new person").</summary>
    public sealed class CastTests
    {
        const string People = "Assets/_Project/Art/Characters";

        static string[] Folders() =>
            Directory
                .GetFiles(People, "person.json", SearchOption.AllDirectories)
                .Select(f => Path.GetFileName(Path.GetDirectoryName(f)))
                .ToArray();

        [Test]
        public void EverybodyInTheCastHasBeenMade()
        {
            foreach (string who in new[] { Cast.Player, Cast.Village })
            {
                Assert.IsTrue(File.Exists(Cast.Model(who)), who + " has no model");
                Assert.AreEqual(who, Cast.Of(who).name);
            }

            Assert.IsTrue(Directory.Exists(Cast.Movements), Cast.Movements);
        }

        [Test]
        public void NobodyWhoWasNeverMadeCanBeThePlayer() => Assert.Throws<FileNotFoundException>(() => Cast.Of("Nobody"));

        [Test]
        public void WhatIsKnownOfAPersonIsAPersons()
        {
            foreach (string who in Folders())
            {
                Cast.About about = Cast.Of(who);
                Assert.That(about.height, Is.InRange(1.4f, 2.1f), who);
                Assert.That(about.eyes / about.height, Is.InRange(0.90f, 0.97f), who + ": the eyes are not where eyes are");
                Assert.IsNotEmpty(about.source, who + ": where the model comes from is not said");
                Assert.IsNotEmpty(about.licence, who + ": no licence, so he may not be in the game");
                foreach (
                    float t in new[]
                    {
                        about.build.head,
                        about.build.neck,
                        about.build.chest,
                        about.build.belly,
                        about.build.upperArm,
                        about.build.lowerArm,
                        about.build.thigh,
                        about.build.calf,
                    }
                )
                {
                    Assert.That(t, Is.InRange(0.6f, 1.8f), who + ": how thick he is");
                }
            }
        }

        /// <summary>The tools ask Cast who is who. A name written into one of them would have to be found again for every new person.</summary>
        [Test]
        public void NoToolKnowsAnybodyByName()
        {
            string[] names = Folders();
            foreach (string file in Directory.GetFiles("Assets/_Project/Scripts", "*.cs", SearchOption.AllDirectories))
            {
                string code = File.ReadAllText(file);
                string named = names.FirstOrDefault(code.Contains);
                Assert.IsNull(named, $"{file} names {named}: ask Cast");
            }
        }
    }
}
