using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Idukki.Tests
{
    /// <summary>
    /// The owner's major rule, kept by a machine: what the game decides is written as rules the engine cannot see, and components are glue
    /// (docs/decisions/0009-rules-in-plain-code.md, docs/standards/CODING.md). These tests are never loosened.
    /// </summary>
    public sealed class ArchitectureTests
    {
        const int MostDecisionsInAComponent = 25;
        const int LongestLine = 160;

        static readonly Regex IsComponent = new Regex(@"class\s+\w+\s*:\s*[^{]*\bMonoBehaviour\b");
        static readonly Regex LineComment = new Regex(@"//[^\n]*");
        static readonly Regex BlockComment = new Regex(@"/\*.*?\*/", RegexOptions.Singleline);
        static readonly Regex VerbatimText = new Regex("@\"(?:[^\"]|\"\")*\"");
        static readonly Regex Text = new Regex("\"(?:\\\\.|[^\"\\\\\n])*\"");
        static readonly Regex Letter = new Regex(@"'(?:\\.|[^'\\])'");
        static readonly Regex Branch = new Regex(@"\b(if|for|foreach|while|case|catch)\b");
        static readonly Regex AndOr = new Regex(@"&&|\|\|");
        static readonly Regex EitherOr = new Regex(@"(?<![?])\?(?![?.\[])");

        static string Project => Path.Combine("Assets", "_Project");
        static string Core => Path.Combine("Packages", "com.tonysebastian.openworld");
        static string[] Rules => new[] { Path.Combine(Project, "Scripts", "Rules"), Path.Combine(Core, "Rules") };
        static string[] Runtime => new[] { Path.Combine(Project, "Scripts", "Runtime"), Path.Combine(Core, "Runtime") };
        static string ListOfOldComponents => Path.Combine("..", "docs", "standards", "components-holding-rules.txt");

        [Test]
        public void TheRulesCannotSeeTheEngine()
        {
            string ours = File.ReadAllText(Path.Combine(Rules[0], "Idukki.Rules.asmdef"));
            string core = File.ReadAllText(Path.Combine(Rules[1], "OpenWorld.Rules.asmdef"));
            StringAssert.Contains("\"noEngineReferences\": true", ours, "the compiler must refuse UnityEngine in the rules");
            StringAssert.Contains("\"noEngineReferences\": true", core, "and in those of the core");
            StringAssert.Contains("\"references\": [\"OpenWorld.Rules\"]", ours, "the rules refer to those of the core alone");
            StringAssert.Contains("\"references\": []", core, "which refer to nothing");

            string[] files = RuleFiles();
            Assert.Greater(files.Length, 0, "there are rules");
            foreach (string file in files)
            {
                string code = File.ReadAllText(file);
                StringAssert.DoesNotContain("UnityEngine", code, Path.GetFileName(file) + " names the engine");
                StringAssert.DoesNotContain("UnityEditor", code, Path.GetFileName(file) + " names the editor");
            }
        }

        [Test]
        public void EveryAssemblyOfOursTakesAWarningForAnError()
        {
            string[] assemblies = FilesIn(new[] { Path.Combine(Project, "Scripts"), Core }, "*.asmdef")
                .Where(f => !f.Contains("Tests"))
                .ToArray();
            Assert.Greater(assemblies.Length, 4, "the rules, the game, the plan, the builder and the core");
            foreach (string assembly in assemblies)
            {
                string settings = Path.Combine(Path.GetDirectoryName(assembly), "csc.rsp");
                Assert.IsTrue(File.Exists(settings), settings + " is missing");
                string said = File.ReadAllText(settings);
                StringAssert.Contains("-warnaserror+", said, settings);
                if (!assembly.Contains("Runtime"))
                {
                    StringAssert.Contains(
                        "-nowarn:UAL0010,UAL0013",
                        said,
                        settings + ": its tables do not change, and Unity's compiler asks about each"
                    );
                }
            }
        }

        [Test]
        public void ThePlanOfTheWorldBuildsNothing()
        {
            string planning = Path.Combine(Project, "Scripts", "Planning");
            string assembly = File.ReadAllText(Path.Combine(planning, "Idukki.Planning.asmdef"));
            StringAssert.Contains(
                "\"references\": [\"OpenWorld.Rules\", \"Idukki.Rules\"]",
                assembly,
                "the plan knows the rules and no other code of ours"
            );

            var builds = new Regex(@"\b(GameObject|Transform|Mesh|Material|Texture2D|TerrainData|AssetDatabase|UnityEditor|Debug\.Log)\b");
            string[] files = Directory.GetFiles(planning, "*.cs", SearchOption.AllDirectories);
            Assert.Greater(files.Length, 0, "there is a plan");
            string[] faults = files.Where(file => builds.IsMatch(WithoutWords(File.ReadAllText(file)))).Select(Path.GetFileName).ToArray();
            Assert.IsEmpty(faults, "these files of the plan build something: " + string.Join(", ", faults));
        }

        [Test]
        public void TheRulesAreWrittenToBeRead()
        {
            var faults = new List<string>();
            foreach (string file in RuleFiles())
            {
                string[] lines = File.ReadAllLines(file);
                for (int i = 0; i < lines.Length; i++)
                {
                    string where = Path.GetFileName(file) + ":" + (i + 1);
                    if (lines[i].Length > LongestLine)
                    {
                        faults.Add(where + " is longer than " + LongestLine + " characters");
                    }

                    if (Statements(lines[i]) > 1)
                    {
                        faults.Add(where + " holds more than one statement");
                    }
                }
            }

            Assert.IsEmpty(faults, string.Join("\n", faults));
        }

        [Test]
        public void NoNewComponentHoldsRulesAndTheOldOnesOnlyShrink()
        {
            Dictionary<string, int> listed = OldComponents();
            var faults = new List<string>();
            var found = new HashSet<string>();

            foreach (string file in FilesIn(Runtime))
            {
                string code = File.ReadAllText(file);
                if (!IsComponent.IsMatch(code))
                {
                    continue;
                }

                string name = file.Substring(Runtime.First(file.StartsWith).Length + 1).Replace('\\', '/');
                int decisions = DecisionsIn(code);
                found.Add(name);

                bool isListed = listed.TryGetValue(name, out int allowed);
                if (!isListed && decisions > MostDecisionsInAComponent)
                {
                    faults.Add(
                        name
                            + " is a component that decides "
                            + decisions
                            + " things: what it decides belongs in Scripts/Rules, with code tests"
                    );
                }

                if (isListed && decisions > allowed)
                {
                    faults.Add(
                        name + " grew from " + allowed + " to " + decisions + " decisions: new behaviour is a rule in Scripts/Rules"
                    );
                }

                if (isListed && decisions <= MostDecisionsInAComponent)
                {
                    faults.Add(name + " is glue now (" + decisions + " decisions): take it off the list");
                }
                else if (isListed && decisions < allowed)
                {
                    faults.Add(name + " shrank from " + allowed + " to " + decisions + " decisions: lower its number in the list");
                }
            }

            foreach (string name in listed.Keys.Where(name => !found.Contains(name)))
            {
                faults.Add(name + " is on the list but is no longer a component: take it off the list");
            }

            Assert.IsEmpty(faults, string.Join("\n", faults) + "\n(list: docs/standards/components-holding-rules.txt)");
        }

        // How much a component decides: its "if", loops, cases and catches, its "and" and "or", and its either-or ("? :"), outside
        // comments and text. Not its statements: giving a long condition a name adds a statement and decides nothing more, and a
        // measure that punished that would punish code written to be read.
        static int DecisionsIn(string code)
        {
            string bare = WithoutWords(code);
            return Branch.Matches(bare).Count + AndOr.Matches(bare).Count + EitherOr.Matches(bare).Count;
        }

        // Code without its comments and with every text empty.
        static string WithoutWords(string code)
        {
            string bare = LineComment.Replace(code, "");
            bare = BlockComment.Replace(bare, "");
            bare = VerbatimText.Replace(bare, "\"\"");
            bare = Text.Replace(bare, "\"\"");
            return Letter.Replace(bare, "''");
        }

        static string[] RuleFiles()
        {
            return FilesIn(Rules);
        }

        static string[] FilesIn(string[] folders, string kind = "*.cs") =>
            folders.SelectMany(f => Directory.GetFiles(f, kind, SearchOption.AllDirectories)).ToArray();

        // Statements on a line: its semicolons, outside comments and text, and not counting the three parts of a "for" or the
        // "get" and "set" of a property that only keeps a value.
        static int Statements(string line)
        {
            string code = Regex.Replace(line, "\"(\\\\.|[^\"\\\\])*\"", "\"\"");
            code = Regex.Replace(code, @"\{\s*get;[^}]*\}", "{ }");
            int comment = code.IndexOf("//", System.StringComparison.Ordinal);
            if (comment >= 0)
            {
                code = code.Substring(0, comment);
            }

            if (Regex.IsMatch(code, @"^\s*for\s*\("))
            {
                return 1;
            }

            return code.Count(letter => letter == ';');
        }

        static Dictionary<string, int> OldComponents()
        {
            var listed = new Dictionary<string, int>();
            foreach (string line in File.ReadAllLines(ListOfOldComponents))
            {
                string entry = line.Trim();
                if (entry.Length == 0 || entry.StartsWith('#'))
                {
                    continue;
                }

                string[] parts = entry.Split(' ');
                listed[parts[0]] = int.Parse(parts[1], CultureInfo.InvariantCulture);
            }

            return listed;
        }
    }
}
