using System;
using System.Reflection;
using System.Reflection.Emit;
using System.Text;

namespace Idukki.Editor.World
{
    public static partial class WorldSignature
    {
        sealed class Spelling
        {
            readonly MethodBase _m;
            readonly Action<MethodBase> _reach;
            readonly Action<Type> _meet;

            public Spelling(MethodBase m, Action<MethodBase> reach, Action<Type> meet)
            {
                _m = m;
                _reach = reach;
                _meet = meet;
            }

            public string Run()
            {
                return Spell();
            }

            string Spell()
            {
                var say = new StringBuilder($"{_m.DeclaringType}.{_m}");
                MethodBody body = _m.GetMethodBody();
                if (body == null)
                {
                    return say.ToString();
                }

                foreach (LocalVariableInfo l in body.LocalVariables)
                {
                    say.Append(" " + l.LocalType);
                    _meet(l.LocalType);
                }
                byte[] il = body.GetILAsByteArray();
                Module module = _m.Module;
                Type[] ofType = _m.DeclaringType.IsGenericType ? _m.DeclaringType.GetGenericArguments() : null;
                Type[] ofMethod = _m.IsGenericMethod ? _m.GetGenericArguments() : null;
                int i = 0;
                while (i < il.Length)
                {
                    SpellOne(il, ref i, say, module, ofType, ofMethod);
                }
                return say.ToString();
            }

            static void SpellSwitch(byte[] il, ref int i, StringBuilder say)
            {
                int n = BitConverter.ToInt32(il, i);
                i += 4;
                for (int k = 0; k < n; k++, i += 4)
                {
                    say.Append(BitConverter.ToInt32(il, i)).Append(',');
                }
            }

            void SpellNamed(MemberInfo named, StringBuilder say)
            {
                say.Append(named.DeclaringType).Append('.').Append(named);
                if (named is MethodBase called)
                {
                    _reach(called);
                }
                else if (named is Type t)
                {
                    _meet(t);
                }
                else if (named is FieldInfo f)
                {
                    _meet(f.DeclaringType);
                    _meet(f.FieldType);
                }
            }

            void SpellOne(byte[] il, ref int i, StringBuilder say, Module module, Type[] ofType, Type[] ofMethod)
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
                        SpellSwitch(il, ref i, say);
                        break;
                    case OperandType.InlineString:
                        say.Append(module.ResolveString(BitConverter.ToInt32(il, i)));
                        i += 4;
                        break;
                    case OperandType.InlineMethod:
                    case OperandType.InlineField:
                    case OperandType.InlineType:
                    case OperandType.InlineTok:
                        SpellNamed(module.ResolveMember(BitConverter.ToInt32(il, i), ofType, ofMethod), say);
                        i += 4;
                        break;
                    default:
                        say.Append(BitConverter.ToInt32(il, i));
                        i += 4;
                        break; // branches, whole numbers, floats, signatures
                }
            }
        }
    }
}
