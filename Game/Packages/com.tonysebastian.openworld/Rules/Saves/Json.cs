using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace OpenWorld.Rules.Saves
{
    /// <summary>
    /// Text in the form known as JSON, read into plain things and written again: a Dictionary for what has names, a List for a row, and string, double, bool
    /// or null. Our own and small on purpose: what a file holds that this version does not know can so be kept and written back, and it asks for no library
    /// of any engine.
    /// </summary>
    public static class Json
    {
        const int Deepest = 32;

        /// <summary>Reads a text whose outermost thing has names.</summary>
        /// <exception cref="FormatException">It is not such a text; a file cut short by a full disk ends here too.</exception>
        public static Dictionary<string, object> Read(string text)
        {
            var reader = new Reader(text ?? "");
            object whole = reader.Value(0);
            reader.End();
            return whole as Dictionary<string, object> ?? throw new FormatException("no names in it");
        }

        public static string Write(IReadOnlyDictionary<string, object> named)
        {
            var text = new StringBuilder();
            Put(text, named, 0);
            return text.Append('\n').ToString();
        }

        static void Put(StringBuilder text, object value, int deep)
        {
            switch (value)
            {
                case null:
                    text.Append("null");
                    break;
                case bool yes:
                    text.Append(yes ? "true" : "false");
                    break;
                case string words:
                    Quote(text, words);
                    break;
                case IReadOnlyDictionary<string, object> named:
                    Row(text, named, '{', '}', deep, pair => Member(text, pair.Key, pair.Value, deep + 1));
                    break;
                case IEnumerable<object> row:
                    Row(text, row, '[', ']', deep, one => Put(text, one, deep + 1));
                    break;
                default:
                    text.Append(Convert.ToString(value, CultureInfo.InvariantCulture));
                    break;
            }
        }

        static void Member(StringBuilder text, string name, object value, int deep)
        {
            Quote(text, name);
            text.Append(": ");
            Put(text, value, deep);
        }

        static void Row<T>(StringBuilder text, IEnumerable<T> things, char open, char close, int deep, Action<T> put)
        {
            text.Append(open);
            bool any = false;
            foreach (T thing in things)
            {
                text.Append(any ? ",\n" : "\n").Append(' ', (deep + 1) * 4);
                put(thing);
                any = true;
            }

            if (any)
            {
                text.Append('\n').Append(' ', deep * 4);
            }

            text.Append(close);
        }

        static void Quote(StringBuilder text, string words)
        {
            text.Append('"');
            foreach (char c in words)
            {
                if (c is '"' or '\\')
                {
                    text.Append('\\').Append(c);
                }
                else if (c < ' ')
                {
                    text.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                }
                else
                {
                    text.Append(c);
                }
            }

            text.Append('"');
        }

        sealed class Reader
        {
            readonly string _text;
            int _at;

            public Reader(string text) => _text = text;

            public void End()
            {
                if (Next() != '\0')
                {
                    throw Wrong("something after the end");
                }
            }

            public object Value(int deep)
            {
                if (deep > Deepest)
                {
                    throw Wrong("too deep");
                }

                char c = Next();
                return c switch
                {
                    '{' => Named(deep),
                    '[' => Row(deep),
                    '"' => Words(),
                    't' => Word("true", true),
                    'f' => Word("false", false),
                    'n' => Word("null", null),
                    _ => Number(),
                };
            }

            // The next letter that is not empty space; it stays there. At the end: nothing.
            char Next()
            {
                while (_at < _text.Length && (char.IsWhiteSpace(_text[_at]) || _text[_at] == '\uFEFF'))
                {
                    _at++;
                }

                return _at < _text.Length ? _text[_at] : '\0';
            }

            FormatException Wrong(string what) => new($"{what} at letter {_at} of {_text.Length}");

            bool Took(char c)
            {
                if (Next() != c)
                {
                    return false;
                }

                _at++;
                return true;
            }

            void Must(char c)
            {
                if (!Took(c))
                {
                    throw Wrong($"no '{c}'");
                }
            }

            object Word(string word, object means)
            {
                if (string.CompareOrdinal(_text, _at, word, 0, word.Length) != 0)
                {
                    throw Wrong("an unknown word");
                }

                _at += word.Length;
                return means;
            }

            Dictionary<string, object> Named(int deep)
            {
                var named = new Dictionary<string, object>(StringComparer.Ordinal);
                Must('{');
                if (Took('}'))
                {
                    return named;
                }

                do
                {
                    Next();
                    string name = Words();
                    Must(':');
                    named[name] = Value(deep + 1);
                } while (Took(','));
                Must('}');
                return named;
            }

            List<object> Row(int deep)
            {
                var row = new List<object>();
                Must('[');
                if (Took(']'))
                {
                    return row;
                }

                do
                {
                    row.Add(Value(deep + 1));
                } while (Took(','));
                Must(']');
                return row;
            }

            double Number()
            {
                int from = _at;
                while (_at < _text.Length && (char.IsLetterOrDigit(_text[_at]) || _text[_at] is '-' or '+' or '.'))
                {
                    _at++;
                }

                bool good = double.TryParse(_text[from.._at], NumberStyles.Float, CultureInfo.InvariantCulture, out double number);
                return good && !double.IsNaN(number) && !double.IsInfinity(number) ? number : throw Wrong("no number");
            }

            string Words()
            {
                Must('"');
                var words = new StringBuilder();
                while (_at < _text.Length && _text[_at] != '"')
                {
                    char c = _text[_at++];
                    words.Append(c == '\\' ? Escaped() : c);
                }

                Must('"');
                return words.ToString();
            }

            char Escaped()
            {
                char c = _at < _text.Length ? _text[_at++] : throw Wrong("cut short");
                return c switch
                {
                    'n' => '\n',
                    't' => '\t',
                    'r' => '\r',
                    'b' => '\b',
                    'f' => '\f',
                    'u' => ByNumber(),
                    '"' or '\\' or '/' => c,
                    _ => throw Wrong("an unknown sign"),
                };
            }

            char ByNumber()
            {
                bool good = ushort.TryParse(
                    _text.AsSpan(_at, Math.Min(4, _text.Length - _at)),
                    NumberStyles.AllowHexSpecifier,
                    CultureInfo.InvariantCulture,
                    out ushort number
                );
                _at += 4;
                return good ? (char)number : throw Wrong("an unknown sign");
            }
        }
    }
}
