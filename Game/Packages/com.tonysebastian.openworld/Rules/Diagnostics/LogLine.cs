using System.Globalization;

namespace OpenWorld.Rules.Diagnostics
{
    /// <summary>
    /// How a line of the game's log reads: the mark every line begins with, the seconds since the game started, what part of
    /// the game speaks, and what it says. One shape for every line, so a log can be searched and sorted.
    /// </summary>
    public static class LogLine
    {
        /// <summary>Every line the game itself writes begins with this; what Unity writes does not.</summary>
        public const string Mark = "IDUKKI";

        /// <summary>The longest text of a label or button that is written out whole.</summary>
        public const int LongestText = 60;

        /// <summary>The line: <c>IDUKKI 0012.34 menu: page Pause</c>.</summary>
        public static string Of(double seconds, string area, string text)
        {
            string time = seconds.ToString("0000.00", CultureInfo.InvariantCulture);
            return Mark + " " + time + " " + area + ": " + text;
        }

        /// <summary>A text on one line and no longer than <paramref name="most"/> letters, with three dots where it was cut.</summary>
        public static string Short(string text, int most = LongestText)
        {
            if (string.IsNullOrEmpty(text))
            {
                return "";
            }

            string oneLine = text.Replace('\n', ' ').Replace('\r', ' ');
            if (oneLine.Length <= most)
            {
                return oneLine;
            }

            return oneLine.Substring(0, most) + "...";
        }

        /// <summary>A number with one decimal and a full stop, whatever the language of the PC.</summary>
        public static string Number(float value)
        {
            return value.ToString("0.0", CultureInfo.InvariantCulture);
        }

        /// <summary>A size in megabytes from a count of bytes.</summary>
        public static string Megabytes(long bytes)
        {
            long megabytes = bytes / (1024 * 1024);
            return megabytes.ToString(CultureInfo.InvariantCulture) + " MB";
        }
    }
}
