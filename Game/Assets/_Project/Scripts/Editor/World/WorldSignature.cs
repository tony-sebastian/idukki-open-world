using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Security.Cryptography;
using System.Text;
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
    public static class WorldSignature
    {
        public const string KeptIn = WorldBuild.Gen + "/world-signature.txt";

        /// <summary>The signature of the world as it would be built now, and what went into it (for the log).</summary>
        public static string Compute(out string parts)
        {
            string data = Hash(Files());
            string code = Hash(Code(out int methods, out int types));
            parts = $"files {data.Substring(0, 12)}, code {code.Substring(0, 12)} ({methods} methods, {types} types)";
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
                        : "the map data, art, sounds or settings have changed";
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

        public static void Write(string signature, IEnumerable<string> scenes) =>
            File.WriteAllLines(KeptIn, new[] { signature }.Concat(scenes));

        public static string[] Scenes() => File.ReadAllLines(KeptIn).Skip(1).ToArray();

        // ---- Files.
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
                yield return f.Substring(root.Length) + " " + BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(f)));
            }
        }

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
            var ours = UnityEngine
                .Assemblies.CurrentAssemblies.GetLoadedAssemblies()
                .Where(a => a.GetName().Name.StartsWith("Idukki.", StringComparison.Ordinal))
                .ToArray();
            var classes = ours.SelectMany(a => a.GetTypes()).ToArray();
            bool Ours(Type t) => t != null && Array.IndexOf(ours, t.Assembly) >= 0;
            var lines = new List<string>();
            var seen = new HashSet<MethodBase>();
            var known = new HashSet<Type>();
            var todo = new Queue<MethodBase>();
            void Reach(MethodBase m)
            {
                if (m == null)
                {
                    return;
                }

                if (m.IsGenericMethod)
                {
                    foreach (Type a in m.GetGenericArguments())
                    {
                        Meet(a);
                    }
                }

                Meet(m.DeclaringType);
                if (!Ours(m.DeclaringType))
                {
                    return;
                }

                m = Plain(m);
                if (seen.Add(m))
                {
                    todo.Enqueue(m);
                }

                if (!m.IsVirtual)
                {
                    return;
                }

                Type of = m.DeclaringType;
                ParameterInfo[] takes = m.GetParameters(); // whoever may answer the call
                foreach (Type t in classes)
                {
                    if (
                        t != of
                        && (
                            of.IsInterface
                                ? t.GetInterfaces().Any(i => (i.IsGenericType ? i.GetGenericTypeDefinition() : i) == of)
                                : t.IsSubclassOf(of)
                        )
                    )
                    {
                        foreach (MethodInfo o in t.GetMethods(Any))
                        {
                            if (
                                o.IsVirtual
                                && (o.Name == m.Name || o.Name.EndsWith("." + m.Name, StringComparison.Ordinal))
                                && o.GetParameters().Length == takes.Length
                                && seen.Add(o)
                            )
                            {
                                todo.Enqueue(o);
                            }
                        }
                    }
                }
            }
            static MethodBase Plain(MethodBase m)
            {
                if (m is MethodInfo i && i.IsGenericMethod)
                {
                    m = i.GetGenericMethodDefinition();
                }

                if (m.DeclaringType.IsConstructedGenericType)
                {
                    m = MethodBase.GetMethodFromHandle(m.MethodHandle, m.DeclaringType.GetGenericTypeDefinition().TypeHandle);
                }

                return m;
            }
            void Meet(Type t)
            {
                if (t == null || t.IsGenericParameter)
                {
                    return;
                }

                if (t.HasElementType)
                {
                    Meet(t.GetElementType());
                    return;
                }
                if (t.IsGenericType)
                {
                    foreach (Type a in t.GetGenericArguments())
                    {
                        Meet(a);
                    }

                    t = t.GetGenericTypeDefinition();
                }
                if (!Ours(t) || !known.Add(t))
                {
                    return;
                }

                Meet(t.BaseType);
                Meet(t.DeclaringType);
                // Its fields and their kinds, what they are marked with, the numbers of an enum, and the values it starts with.
                var said = new StringBuilder(
                    "type "
                        + t.FullName
                        + " : "
                        + t.BaseType
                        + " ["
                        + string.Join(",", t.GetCustomAttributesData().Select(a => a.ToString()).OrderBy(a => a, StringComparer.Ordinal))
                        + "]"
                );
                foreach (FieldInfo f in t.GetFields(Any).OrderBy(f => f.MetadataToken))
                {
                    said.Append(
                        $" {f.FieldType} {f.Name} "
                            + $"[{string.Join(",", f.GetCustomAttributesData().Select(a => a.ToString()).OrderBy(a => a, StringComparer.Ordinal))}]"
                    );
                    if (f.IsLiteral)
                    {
                        said.Append("=" + f.GetRawConstantValue());
                    }

                    Meet(f.FieldType);
                }
                lines.Add(said.ToString());
                foreach (ConstructorInfo c in t.GetConstructors(Any))
                {
                    if (seen.Add(c))
                    {
                        todo.Enqueue(c);
                    }
                }

                if (
                    !typeof(MonoBehaviour).IsAssignableFrom(t)
                    && !typeof(ScriptableObject).IsAssignableFrom(t)
                    && !typeof(ISerializationCallbackReceiver).IsAssignableFrom(t)
                )
                {
                    return;
                }

                bool always = t.GetCustomAttributes(true).Any(a => a is ExecuteAlways || a is ExecuteInEditMode);
                foreach (MethodInfo m in t.GetMethods(Any))
                {
                    if (
                        typeof(ScriptableObject).IsAssignableFrom(t) || always
                            ? Called.Contains(m.Name) || InEditor.Contains(m.Name)
                            : m.Name is "OnValidate" or "Reset" or "OnBeforeSerialize" or "OnAfterDeserialize"
                    )
                    {
                        if (seen.Add(m))
                        {
                            todo.Enqueue(m);
                        }
                    }
                }
            }
            foreach (MethodBase m in roots)
            {
                Reach(m);
            }

            while (todo.Count > 0)
            {
                lines.Add(Say(todo.Dequeue(), Reach, Meet));
            }

            methods = seen.Count;
            types = known.Count;
            lines.Sort(StringComparer.Ordinal);
            return lines;
        }

        // A method as text: its instructions, with names in place of the numbers that change whenever anything else in the assembly does.
        static string Say(MethodBase m, Action<MethodBase> reach, Action<Type> meet)
        {
            var say = new StringBuilder($"{m.DeclaringType}.{m}");
            MethodBody body = m.GetMethodBody();
            if (body == null)
            {
                return say.ToString();
            }

            foreach (LocalVariableInfo l in body.LocalVariables)
            {
                say.Append(" " + l.LocalType);
                meet(l.LocalType);
            }
            byte[] il = body.GetILAsByteArray();
            Module module = m.Module;
            Type[] ofType = m.DeclaringType.IsGenericType ? m.DeclaringType.GetGenericArguments() : null;
            Type[] ofMethod = m.IsGenericMethod ? m.GetGenericArguments() : null;
            int i = 0;
            while (i < il.Length)
            {
                short code = il[i++];
                if (code == 0xFE)
                {
                    code = unchecked((short)(0xFE00 | il[i++]));
                }

                OpCode op = Ops[code];
                say.Append(' ').Append(op.Name).Append(' ');
                switch (op.OperandType)
                {
                    case OperandType.InlineNone:
                        break;
                    case OperandType.ShortInlineBrTarget:
                    case OperandType.ShortInlineI:
                    case OperandType.ShortInlineVar:
                        say.Append(il[i]);
                        i++;
                        break;
                    case OperandType.InlineVar:
                        say.Append(BitConverter.ToInt16(il, i));
                        i += 2;
                        break;
                    case OperandType.InlineI8:
                    case OperandType.InlineR:
                        say.Append(BitConverter.ToInt64(il, i));
                        i += 8;
                        break;
                    case OperandType.InlineSwitch:
                    {
                        int n = BitConverter.ToInt32(il, i);
                        i += 4;
                        for (int k = 0; k < n; k++, i += 4)
                        {
                            say.Append(BitConverter.ToInt32(il, i)).Append(',');
                        }

                        break;
                    }
                    case OperandType.InlineString:
                        say.Append(module.ResolveString(BitConverter.ToInt32(il, i)));
                        i += 4;
                        break;
                    case OperandType.InlineMethod:
                    case OperandType.InlineField:
                    case OperandType.InlineType:
                    case OperandType.InlineTok:
                    {
                        MemberInfo named = module.ResolveMember(BitConverter.ToInt32(il, i), ofType, ofMethod);
                        i += 4;
                        say.Append(named.DeclaringType).Append('.').Append(named);
                        if (named is MethodBase called)
                        {
                            reach(called);
                        }
                        else if (named is Type t)
                        {
                            meet(t);
                        }
                        else if (named is FieldInfo f)
                        {
                            meet(f.DeclaringType);
                            meet(f.FieldType);
                        }
                        break;
                    }
                    default:
                        say.Append(BitConverter.ToInt32(il, i));
                        i += 4;
                        break; // branches, whole numbers, floats, signatures
                }
            }
            return say.ToString();
        }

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
