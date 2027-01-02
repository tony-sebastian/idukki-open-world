using System;
using System.Collections.Generic;
using System.Globalization;

namespace OpenWorld.Rules.Diagnostics
{
    /// <summary>
    /// The log files beside the game: one for each run, named by when the run began, and only the newest few kept so the
    /// folder does not grow for ever.
    /// </summary>
    public static class LogFiles
    {
        /// <summary>How many runs are kept.</summary>
        public const int Kept = 10;

        const string Start = ThisGame.Files;
        const string End = ".log";

        /// <summary>The file of a run that began at this moment: <c>idukki-20261230-130455.log</c>.</summary>
        public static string NameFor(DateTime began)
        {
            return Start + began.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + End;
        }

        /// <summary>True for a file this game wrote; nothing else in the folder is ever touched.</summary>
        public static bool IsOurs(string name)
        {
            bool starts = name.StartsWith(Start, StringComparison.Ordinal);
            bool ends = name.EndsWith(End, StringComparison.Ordinal);
            return starts && ends;
        }

        /// <summary>
        /// The files to delete so that <paramref name="keep"/> of ours stay: the oldest first. The names carry their date, so
        /// their order as text is their order in time.
        /// </summary>
        public static List<string> TooMany(IEnumerable<string> names, int keep = Kept)
        {
            var ours = new List<string>();
            foreach (string name in names)
            {
                if (IsOurs(name))
                {
                    ours.Add(name);
                }
            }

            ours.Sort(StringComparer.Ordinal);
            int extra = Math.Max(0, ours.Count - Math.Max(0, keep));
            return ours.GetRange(0, extra);
        }
    }
}
