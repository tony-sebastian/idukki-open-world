using System;
using System.Collections.Generic;
using System.IO;
using Idukki.Diagnostics;
using UnityEngine;

namespace Idukki.DevTools
{
    /// <summary>
    /// A recording as far as it has come, in the game's own folder. If the game ends in the middle of it (a crash, or the phone closes it), the next start
    /// finds it and puts it where the player finds his files: that recording is the one most worth reading.
    /// </summary>
    static class RideDraft
    {
        static string FilePath => Path.Combine(Application.persistentDataPath, "recording.txt");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Rescue()
        {
            if (!File.Exists(FilePath))
            {
                return;
            }

            string where = SavedFile.Keep($"recording unfinished {DateTime.Now:yyyy-MM-dd HH.mm.ss}.txt", File.ReadAllText(FilePath));
            GameLog.Note("recording", "the game ended in the middle of a recording; it is kept as " + where);
            Drop();
        }

        public static void Add(IEnumerable<string> lines)
        {
            try
            {
                File.AppendAllLines(FilePath, lines);
            }
            catch (IOException e) // a full phone: the ride goes on, and is still written at the end
            {
                GameLog.Note("recording", "no draft: " + e.Message);
            }
        }

        public static void Drop() => File.Delete(FilePath);
    }
}
