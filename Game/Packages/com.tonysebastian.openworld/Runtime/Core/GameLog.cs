using System;
using System.Diagnostics;
using System.IO;
using OpenWorld.Rules;
using OpenWorld.Rules.Diagnostics;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace OpenWorld.Core
{
    /// <summary>
    /// The game's own log. Every part of the game says what it does through <see cref="Say"/> (full detail), <see cref="Note"/>
    /// (what changes seldom) or <see cref="Always"/>; the line goes to Unity's log and, with everything Unity itself reports
    /// (warnings, errors and exceptions with where they happened), into a file of this run in a <c>Logs</c> folder beside the game.
    /// The start option <c>-idukki-log quiet|normal|full</c> chooses how much is written. Glue only: what a line looks like, which
    /// level writes it and which old files go are rules (<see cref="LogLine"/>, <see cref="LogDetail"/>, <see cref="LogFiles"/>).
    /// </summary>
    public static class GameLog
    {
        const string Option = ThisGame.Options + "log";

        [NoAutoStaticsCleanup]
        static readonly object Door = new object();

        [NoAutoStaticsCleanup]
        static readonly Stopwatch Clock = new Stopwatch();

        [NoAutoStaticsCleanup]
        static StreamWriter _file;

        /// <summary>How much is written in this run.</summary>
        [NoAutoStaticsCleanup]
        public static Detail Chosen { get; private set; } = LogDetail.Usual;

        /// <summary>The file of this run, or nothing if no folder could be written to (Unity's own log still has every line).</summary>
        [NoAutoStaticsCleanup]
        public static string FilePath { get; private set; }

        /// <summary>Errors and exceptions since the game started.</summary>
        [NoAutoStaticsCleanup]
        public static int Errors { get; private set; }

        /// <summary>Warnings since the game started.</summary>
        [NoAutoStaticsCleanup]
        public static int Warnings { get; private set; }

        /// <summary>Seconds since the game started, by a clock that a paused or slowed world does not stop.</summary>
        public static double Seconds => Clock.Elapsed.TotalSeconds;

        /// <summary>A line was said, whatever the detail chosen: its area and its text. A recording listens to it.</summary>
        [NoAutoStaticsCleanup]
        public static event Action<string, string> Said;

        /// <summary>A line of full detail: an event, the pulse, what is on screen.</summary>
        public static void Say(string area, string text) => Write(Detail.Full, area, text);

        /// <summary>A line about something that changes seldom.</summary>
        public static void Note(string area, string text) => Write(Detail.Normal, area, text);

        /// <summary>A line that is written at every level.</summary>
        public static void Always(string area, string text) => Write(Detail.Quiet, area, text);

        static void Write(Detail level, string area, string text)
        {
            Said?.Invoke(area, text);
            if (!LogDetail.Writes(Chosen, level))
            {
                return;
            }

            Debug.Log(LogLine.Of(Seconds, area, text));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Boot()
        {
            Close();
            Clock.Restart();
            Errors = 0;
            Warnings = 0;
            Chosen = LogDetail.From(After(Option));
            ShowWhereErrorsHappen();
            Open();
            Application.logMessageReceivedThreaded -= Heard;
            Application.logMessageReceivedThreaded += Heard;
            Application.quitting -= Quit;
            Application.quitting += Quit;
        }

        /// <summary>The word after a start option, or nothing.</summary>
        public static string After(string option)
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, option);
            return at >= 0 && at + 1 < args.Length ? args[at + 1] : null;
        }

        // The game's own lines carry no trace (it would treble the file and say nothing); a warning or an error says where it happened.
        // In the editor these are the developer's own settings and are left alone.
        static void ShowWhereErrorsHappen()
        {
            if (Application.isEditor)
            {
                return;
            }

            Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
            Application.SetStackTraceLogType(LogType.Warning, StackTraceLogType.ScriptOnly);
            Application.SetStackTraceLogType(LogType.Error, StackTraceLogType.ScriptOnly);
            Application.SetStackTraceLogType(LogType.Assert, StackTraceLogType.ScriptOnly);
            Application.SetStackTraceLogType(LogType.Exception, StackTraceLogType.ScriptOnly);
        }

        // Beside the game, where the player finds it; a game unpacked somewhere it may not write falls back to its own data folder.
        static void Open()
        {
            string beside = Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath, "..")), "Logs");
            string own = Path.Combine(Application.persistentDataPath, "Logs");
            string folder =
                OpenIn(beside) ? beside
                : OpenIn(own) ? own
                : null;
            if (folder != null)
            {
                Tidy(folder);
            }
        }

        static bool OpenIn(string folder)
        {
            try
            {
                Directory.CreateDirectory(folder);
                string path = Path.Combine(folder, LogFiles.NameFor(DateTime.Now));
                _file = new StreamWriter(new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.ReadWrite)) { AutoFlush = true };
                FilePath = path;
                return true;
            }
            catch (Exception)
            {
                _file = null;
                FilePath = null;
                return false;
            } // read-only folder, full disk: the next place, or Unity's log alone
        }

        // Only the newest runs are kept. A file that cannot be deleted (open in an editor) is left for next time.
        static void Tidy(string folder)
        {
            try
            {
                string[] names = Array.ConvertAll(Directory.GetFiles(folder), Path.GetFileName);
                foreach (string old in LogFiles.TooMany(names))
                {
                    File.Delete(Path.Combine(folder, old));
                }
            }
            catch (Exception)
            {
                // The log itself is not open yet, so there is nowhere to say it; the old files are tried again at the next start.
            }
        }

        // Called from any thread, for every line Unity logs: ours, its own, and every warning, error and exception.
        static void Heard(string text, string trace, LogType type)
        {
            lock (Door)
            {
                if (type == LogType.Warning)
                {
                    Warnings++;
                }

                bool wrong = type == LogType.Error || type == LogType.Exception || type == LogType.Assert;
                if (wrong)
                {
                    Errors++;
                }

                if (_file == null)
                {
                    return;
                }

                bool ours = text.StartsWith(LogLine.Mark, StringComparison.Ordinal);
                _file.WriteLine(ours ? text : LogLine.Of(Seconds, type.ToString().ToLowerInvariant(), text));
                if (type != LogType.Log && !string.IsNullOrEmpty(trace))
                {
                    _file.WriteLine(trace.TrimEnd());
                }
            }
        }

        static void Quit()
        {
            Always("quit", "after " + LogLine.Number((float)Seconds) + " s, " + Errors + " errors, " + Warnings + " warnings");
            Close();
        }

        static void Close()
        {
            lock (Door)
            {
                _file?.Dispose();
                _file = null;
            }
        }
    }
}
