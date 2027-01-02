using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Idukki.Tests
{
    /// <summary>
    /// Each folder of Scripts/Runtime may use those below it and never one above it: what is below says what happened (an event, a fact, an interface) and what
    /// is above listens. So a part can be changed, tried or taken into another game without all the others (docs/standards/CODING.md, "Who may use whom").
    /// </summary>
    public sealed class LayersTests
    {
        // From the ground up. A new folder gets its place here.
        static readonly string[] FromTheGroundUp =
        {
            "Core",
            "Controls",
            "World",
            "Rendering",
            "Audio",
            "Vehicles",
            "People",
            "Cameras",
            "Player",
            "Combat",
            "Nature",
            "Animals",
            "Life",
            "Diagnostics",
            "DevTools",
            "UI",
            "Pictures",
        };

        // Places where a part asks for another by ".Instance". Fewer is better: this number only goes down.
        const int MostInstances = 177;

        static readonly Regex Spoken = new Regex("//[^\\n]*|\"(?:\\\\.|[^\"\\\\\\n])*\"");
        static readonly Regex Declares = new Regex(
            @"^    (?:\[[^\n]*\]\s*)*(?:public |internal )?(?:static |sealed |abstract |readonly |partial )*(?:class|struct|interface|enum) (\w+)",
            RegexOptions.Multiline
        );
        static readonly Regex Uses = new Regex(@"^using (?:Idukki|OpenWorld)\.(\w+);", RegexOptions.Multiline);
        static readonly Regex Name = new Regex(@"(?:(\w+)\.)?\b([A-Z]\w+)\b");

        // The game, and the core it stands on: one order for both.
        static readonly string[] Runtime =
        {
            Path.Combine("Assets", "_Project", "Scripts", "Runtime"),
            Path.Combine("Packages", "com.tonysebastian.openworld", "Runtime"),
        };

        /// <summary>One file: its folder, and what is in it without comments and texts.</summary>
        sealed class Source
        {
            public Source(string root, string path)
            {
                Path = path.Substring(root.Length + 1).Replace('\\', '/');
                Code = Spoken.Replace(File.ReadAllText(path), "");
            }

            public string Path { get; }
            public string Folder => Path.Split('/')[0];
            public string Code { get; }
        }

        static Source[] All() =>
            Runtime
                .SelectMany(root => Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories).Select(f => new Source(root, f)))
                .ToArray();

        [Test]
        public void EveryFolderHasItsPlace()
        {
            CollectionAssert.AreEquivalent(FromTheGroundUp, All().Select(s => s.Folder).Distinct());
        }

        [Test]
        public void NothingUsesWhatStandsAboveIt()
        {
            Source[] all = All();
            var home = new Dictionary<string, string>();
            foreach (Source s in all)
            {
                foreach (Match m in Declares.Matches(s.Code))
                {
                    home[m.Groups[1].Value] = s.Folder;
                }
            }

            string[] faults = all.SelectMany(s => Above(s, home)).Distinct().ToArray();
            Assert.IsEmpty(
                faults,
                string.Join("\n", faults)
                    + "\nLet the lower one say what happened, and the higher one listen (docs/standards/CODING.md, \"Who may use whom\")."
            );
        }

        static IEnumerable<string> Above(Source s, Dictionary<string, string> home)
        {
            int mine = Array.IndexOf(FromTheGroundUp, s.Folder);
            var named = new HashSet<string>(Uses.Matches(s.Code).Select(m => m.Groups[1].Value));
            foreach (Match m in Name.Matches(s.Code))
            {
                string type = m.Groups[2].Value;
                if (home.TryGetValue(type, out string folder) && Array.IndexOf(FromTheGroundUp, folder) > mine)
                {
                    bool meant = named.Contains(folder) || m.Groups[1].Value == folder;
                    if (meant)
                    {
                        yield return $"{s.Path} uses {folder}/{type}, which stands above it";
                    }
                }
            }
        }

        [Test]
        public void FewerAndFewerAskForAnotherByItsInstance()
        {
            int asked = All().Sum(s => Regex.Matches(s.Code, @"\b(?!Instance\b)[A-Z]\w*\.Instance\b").Count);
            Assert.LessOrEqual(asked, MostInstances, "one more part reaches for another: hand it what it needs, or let it listen");
            Assert.AreEqual(MostInstances, asked, "fewer than before: lower the number in this test");
        }
    }
}
