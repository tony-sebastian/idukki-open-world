using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class WorldSignature
    {
        sealed class Following
        {
            readonly IEnumerable<MethodBase> _roots;
            Assembly[] _ours;
            Type[] _classes;
            List<string> _lines;
            HashSet<MethodBase> _seen;
            HashSet<Type> _known;
            Queue<MethodBase> _todo;

            public int Methods { get; private set; }

            public int Types { get; private set; }

            public Following(IEnumerable<MethodBase> roots)
            {
                _roots = roots;
            }

            public List<string> Run()
            {
                return Follow();
            }

            List<string> Follow()
            {
                _ours = UnityEngine.Assemblies.CurrentAssemblies.GetLoadedAssemblies().Where(a => Mine(a.GetName().Name)).ToArray();
                _classes = _ours.SelectMany(a => a.GetTypes()).ToArray();
                _lines = new List<string>();
                _seen = new HashSet<MethodBase>();
                _known = new HashSet<Type>();
                _todo = new Queue<MethodBase>();
                foreach (MethodBase m in _roots)
                {
                    Reach(m);
                }

                while (_todo.Count > 0)
                {
                    _lines.Add(Say(_todo.Dequeue(), Reach, Meet));
                }

                Methods = _seen.Count;
                Types = _known.Count;
                _lines.Sort(StringComparer.Ordinal);
                return _lines;
            }

            // The game, and the core it stands on.
            static bool Mine(string assembly) =>
                assembly.StartsWith("Idukki.", StringComparison.Ordinal) || assembly.StartsWith("OpenWorld.", StringComparison.Ordinal);

            bool Ours(Type t) => t != null && Array.IndexOf(_ours, t.Assembly) >= 0;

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
                if (_seen.Add(m))
                {
                    _todo.Enqueue(m);
                }

                if (!m.IsVirtual)
                {
                    return;
                }

                Type of = m.DeclaringType;
                ParameterInfo[] takes = m.GetParameters(); // whoever may answer the call
                foreach (Type t in _classes)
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
                                && _seen.Add(o)
                            )
                            {
                                _todo.Enqueue(o);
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
                if (!Ours(t) || !_known.Add(t))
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
                SayFields(t, said);
                _lines.Add(said.ToString());
                foreach (ConstructorInfo c in t.GetConstructors(Any))
                {
                    if (_seen.Add(c))
                    {
                        _todo.Enqueue(c);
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
                MeetWhatUnityCalls(t, always);
            }

            void SayFields(Type t, StringBuilder said)
            {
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
            }

            void MeetWhatUnityCalls(Type t, bool always)
            {
                foreach (MethodInfo m in t.GetMethods(Any))
                {
                    if (
                        typeof(ScriptableObject).IsAssignableFrom(t) || always
                            ? Called.Contains(m.Name) || InEditor.Contains(m.Name)
                            : m.Name is "OnValidate" or "Reset" or "OnBeforeSerialize" or "OnAfterDeserialize"
                    )
                    {
                        if (_seen.Add(m))
                        {
                            _todo.Enqueue(m);
                        }
                    }
                }
            }
        }
    }
}
