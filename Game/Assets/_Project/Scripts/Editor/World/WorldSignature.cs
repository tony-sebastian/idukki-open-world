using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// One number for everything the built world depends on. While it stays the same a world built earlier may be used again; when it differs the world is
    /// built anew. It covers
    /// (1) the map data, the art, the sounds, the settings and the packages, file by file; (2) the compiled code of the importer and of every method and type
    /// of ours that it
    /// can reach, the game's own classes included, so that changing a default value or a formula the importer uses counts, and changing how the jeep drives
    /// does not.
    /// When in doubt it must differ: a needless rebuild costs minutes, a missed one puts an old world into a new game.
    /// </summary>
    public static partial class WorldSignature
    {
        public const string KeptIn = WorldBuild.Gen + "/world-signature.txt";

        // Every file that counts with its own number, so that the log can say which one made a machine build the world anew.
        const string FilesKeptIn = WorldBuild.Gen + "/world-files.txt";

        static string[] _files = Array.Empty<string>();

        /// <summary>The signature of the world as it would be built now, and what went into it (for the log).</summary>
        public static string Compute(out string parts)
        {
            string[] files = Files().ToArray();
            string data = Hash(files);
            string code = Hash(Code(out int methods, out int types));
            parts = $"files {data.Substring(0, 12)}, code {code.Substring(0, 12)} ({methods} methods, {types} types)";
            _files = files;
            return $"{data}-{code}";
        }

        /// <summary>Whether the world that lies there was built from exactly what is here now, and is all there.</summary>
        public static bool StillGood(string now, out string why)
        {
            if (!File.Exists(KeptIn))
            {
                why = "there is no world";
                return false;
            }
            string[] lines = File.ReadAllLines(KeptIn);
            if (lines.Length < 2 || lines[0] != now)
            {
                why =
                    lines.Length > 0 && lines[0].Split('-')[0] == now.Split('-')[0]
                        ? "the code it is built with has changed"
                        : "the map data, art, sounds or settings have changed: " + ChangedFiles();
                return false;
            }
            foreach (string scene in lines.Skip(1))
            {
                if (!File.Exists(scene))
                {
                    why = "a part of it is missing: " + scene;
                    return false;
                }
            }

            why = "nothing it depends on has changed";
            return true;
        }

        /// <summary>The files of these two lists ("name number" in each line) that are not the same in both, the first few by name.</summary>
        public static string Differing(IEnumerable<string> before, IEnumerable<string> now)
        {
            var was = new HashSet<string>(before);
            var all = new HashSet<string>(now);
            all.SymmetricExceptWith(was);
            string[] names = all.Select(l => l.Substring(0, l.LastIndexOf(' ')))
                .Distinct()
                .OrderBy(n => n, StringComparer.Ordinal)
                .ToArray();
            return string.Join(", ", names.Take(12)) + (names.Length > 12 ? $" and {names.Length - 12} more" : "");
        }

        static string ChangedFiles() =>
            File.Exists(FilesKeptIn) ? Differing(File.ReadAllLines(FilesKeptIn), _files) : "no list of the files was kept";

        public static void Write(string signature, IEnumerable<string> scenes)
        {
            File.WriteAllLines(KeptIn, new[] { signature }.Concat(scenes));
            File.WriteAllLines(FilesKeptIn, _files);
        }

        public static string[] Scenes() => File.ReadAllLines(KeptIn).Skip(1).ToArray();

        // ---- Files.
        static readonly Regex Platforms = new Regex(@"^  platformSettings:.*\n(?:  - .*\n|    .*\n)*", RegexOptions.Multiline);

        static IEnumerable<string> Files()
        {
            string game = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string root = Path.GetFullPath(Path.Combine(game, ".."));
            var all = new List<string>();
            void Add(string folder, Func<string, bool> which = null)
            {
                if (Directory.Exists(folder))
                {
                    all.AddRange(
                        Directory
                            .GetFiles(folder, "*", SearchOption.AllDirectories)
                            .Where(f => which == null || which(f.Replace('\\', '/')))
                    );
                }
            }
            Add(Path.Combine(root, "WorldData"), f => !f.EndsWith(".tif", StringComparison.Ordinal));
            Add(Path.Combine(game, "Assets/Settings"));
            Add(Path.Combine(game, "ProjectSettings"), f => !f.EndsWith("EditorBuildSettings.asset", StringComparison.Ordinal));
            foreach (string f in new[] { "Packages/manifest.json", "Packages/packages-lock.json" })
            {
                all.Add(Path.Combine(game, f));
            }
            // How the core draws, and its parts, which are known to the assets by their .meta files.
            Add(Path.Combine(game, "Packages/com.tonysebastian.openworld/Shaders"));
            Add(Path.Combine(game, "Packages/com.tonysebastian.openworld/Runtime"), f => f.EndsWith(".cs.meta", StringComparison.Ordinal));
            // All assets of ours. Of the menus and the scripts only what other assets know them by (their .meta files): their contents are read by the game
            // itself.
            Add(Path.Combine(game, "Assets/_Project"), f =>
            {
                string r = f.Substring(f.IndexOf("/Assets/_Project/", StringComparison.Ordinal) + 17);
                if (
                    r.StartsWith("Generated", StringComparison.Ordinal)
                    || r.StartsWith("Scenes", StringComparison.Ordinal)
                    || r.StartsWith("Tests", StringComparison.Ordinal)
                )
                {
                    return false;
                }

                return !(r.StartsWith("Scripts/", StringComparison.Ordinal) || r.StartsWith("UI/", StringComparison.Ordinal))
                    || r.EndsWith(".meta", StringComparison.Ordinal) && r.Contains('/') && !Directory.Exists(f.Substring(0, f.Length - 5));
            });
            using SHA256 sha = SHA256.Create();
            foreach (string f in all.Select(f => f.Replace('\\', '/')).OrderBy(f => f, StringComparer.Ordinal))
            {
                yield return f.Substring(root.Length) + " " + BitConverter.ToString(sha.ComputeHash(Contents(f)));
            }
        }

        static byte[] Contents(string file) =>
            file.EndsWith(".meta", StringComparison.Ordinal)
                ? Encoding.UTF8.GetBytes(WithoutPlatforms(File.ReadAllText(file)))
                : File.ReadAllBytes(file);

        /// <summary>
        /// The settings of an asset without what each platform does with a picture. Unity writes that part anew for whatever it builds for, and so every
        /// machine had other files and built the world again (P-0153). The world does not hang on it.
        /// </summary>
        public static string WithoutPlatforms(string meta) => Platforms.Replace(meta, "");

        // ---- Code.
        const BindingFlags Any =
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        static readonly Dictionary<short, OpCode> Ops = typeof(OpCodes)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(f => (OpCode)f.GetValue(null))
            .ToDictionary(o => o.Value);

        // What Unity calls by itself when the editor makes, loads or saves an object. Start and Update only run in the editor on classes marked for it.
        static readonly string[] Called =
        {
            "Awake",
            "OnEnable",
            "OnDisable",
            "OnValidate",
            "Reset",
            "OnBeforeSerialize",
            "OnAfterDeserialize",
        };
        static readonly string[] InEditor = { "Start", "Update", "LateUpdate", "OnDestroy" };

        public static IEnumerable<string> Code(out int methods, out int types)
        {
            Assembly editor = typeof(WorldSignature).Assembly;
            Type[] posts = editor.GetTypes().Where(t => typeof(AssetPostprocessor).IsAssignableFrom(t)).ToArray();
            return From(
                new MethodBase[] { typeof(WorldImporter).GetMethod("Import", Any) }.Concat(posts.SelectMany(t => t.GetMethods(Any))),
                out methods,
                out types
            );
        }

        /// <summary>One line for each method and type of ours that can be reached from these, with what is in it.</summary>
        public static IEnumerable<string> From(IEnumerable<MethodBase> roots, out int methods, out int types)
        {
            var work = new Following(roots);
            IEnumerable<string> made = work.Run();
            methods = work.Methods;
            types = work.Types;
            return made;
        }

        // A method as text: its instructions, with names in place of the numbers that change whenever anything else in the assembly does.
        static string Say(MethodBase m, Action<MethodBase> reach, Action<Type> meet) => new Spelling(m, reach, meet).Run();

        public static string Hash(IEnumerable<string> lines)
        {
            using SHA256 sha = SHA256.Create();
            return BitConverter
                .ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(string.Join("\n", lines))))
                .Replace("-", "")
                .ToLowerInvariant();
        }
    }
}
