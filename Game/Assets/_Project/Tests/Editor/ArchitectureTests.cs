using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Idukki.Tests
{
    /// <summary>
    /// The owner's major rule, kept by a machine: what the game decides is written as rules the engine cannot see, and components are glue
    /// (docs/decisions/0009-rules-in-plain-code.md, docs/standards/CODING.md). These tests are never loosened.
    /// </summary>
    public sealed class ArchitectureTests
    {
        const int MostStatementsInAComponent = 60;
        const int LongestLine = 160;

        static readonly Regex IsComponent = new Regex(@"class\s+\w+\s*:\s*[^{]*\bMonoBehaviour\b");
        static readonly Regex UsingDirective = new Regex(@"^\s*using\s+[\w.=\s]+;\s*$", RegexOptions.Multiline);

        static string Project => Path.Combine(Application.dataPath, "_Project");
        static string Rules => Path.Combine(Project, "Scripts", "Rules");
        static string Runtime => Path.Combine(Project, "Scripts", "Runtime");
        static string ListOfOldComponents => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "standards", "components-holding-rules.txt"));

        [Test]
        public void TheRulesCannotSeeTheEngine()
        {
            string assembly = File.ReadAllText(Path.Combine(Rules, "Idukki.Rules.asmdef"));
            StringAssert.Contains("\"noEngineReferences\": true", assembly, "the compiler must refuse UnityEngine in the rules");
            StringAssert.Contains("\"references\": []", assembly, "the rules refer to no other assembly");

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
        public void TheRulesAreWrittenToBeRead()
        {
            var faults = new List<string>();
            foreach (string file in RuleFiles())
            {
                string[] lines = File.ReadAllLines(file);
                for (int i = 0; i < lines.Length; i++)
                {
                    string where = Path.GetFileName(file) + ":" + (i + 1);
                    if (lines[i].Length > LongestLine) faults.Add(where + " is longer than " + LongestLine + " characters");
                    if (Statements(lines[i]) > 1) faults.Add(where + " holds more than one statement");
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

            foreach (string file in Directory.GetFiles(Runtime, "*.cs", SearchOption.AllDirectories))
            {
                string code = File.ReadAllText(file);
                if (!IsComponent.IsMatch(code)) continue;
                string name = file.Substring(Runtime.Length + 1).Replace('\\', '/');
                int statements = StatementsIn(code);
                found.Add(name);

                bool isListed = listed.TryGetValue(name, out int allowed);
                if (!isListed && statements > MostStatementsInAComponent)
                {
                    faults.Add(name + " is a component with " + statements + " statements: what it decides belongs in Scripts/Rules, with code tests");
                }

                if (isListed && statements > allowed) faults.Add(name + " grew from " + allowed + " to " + statements + " statements: new behaviour is a rule in Scripts/Rules");
                if (isListed && statements <= MostStatementsInAComponent) faults.Add(name + " is glue now (" + statements + " statements): take it off the list");
                else if (isListed && statements < allowed) faults.Add(name + " shrank from " + allowed + " to " + statements + " statements: lower its number in the list");
            }

            foreach (string name in listed.Keys.Where(name => !found.Contains(name)))
            {
                faults.Add(name + " is on the list but is no longer a component: take it off the list");
            }

            Assert.IsEmpty(faults, string.Join("\n", faults) + "\n(list: docs/standards/components-holding-rules.txt)");
        }

        // The size of a component: its semicolons, not counting the "using" lines at its head, which decide nothing.
        static int StatementsIn(string code)
        {
            string body = UsingDirective.Replace(code, "");
            return body.Count(letter => letter == ';');
        }

        static string[] RuleFiles()
        {
            return Directory.GetFiles(Rules, "*.cs", SearchOption.AllDirectories);
        }

        // Statements on a line: its semicolons, outside comments and text, and not counting the three parts of a "for" or the
        // "get" and "set" of a property that only keeps a value.
        static int Statements(string line)
        {
            string code = Regex.Replace(line, "\"(\\\\.|[^\"\\\\])*\"", "\"\"");
            code = Regex.Replace(code, @"\{\s*get;[^}]*\}", "{ }");
            int comment = code.IndexOf("//", System.StringComparison.Ordinal);
            if (comment >= 0) code = code.Substring(0, comment);
            if (Regex.IsMatch(code, @"^\s*for\s*\(")) return 1;
            return code.Count(letter => letter == ';');
        }

        static Dictionary<string, int> OldComponents()
        {
            var listed = new Dictionary<string, int>();
            foreach (string line in File.ReadAllLines(ListOfOldComponents))
            {
                string entry = line.Trim();
                if (entry.Length == 0 || entry.StartsWith("#")) continue;
                string[] parts = entry.Split(' ');
                listed[parts[0]] = int.Parse(parts[1]);
            }

            return listed;
        }
    }
}
