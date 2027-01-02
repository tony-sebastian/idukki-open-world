using System;
using System.IO;
using Idukki.Rules.Saves;
using OpenWorld.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Idukki.Core
{
    /// <summary>
    /// The file of the saved game, in the player's own folder: an update of the game leaves that folder alone. Written when he sleeps, earns or spends,
    /// to a second file first and then swapped in; the one before stays beside it. What is in it, and how one of any other version is read, is
    /// a rule (<see cref="SaveForm"/>). A file that cannot be read is kept aside, never deleted; one that a newer game wrote in a
    /// form ours does not know is left as it is, for that game, and ours plays with a file of its own.
    /// </summary>
    public static class SaveGame
    {
        const string FileName = "save.json";

        [NoAutoStaticsCleanup]
        static string _path;

        [NoAutoStaticsCleanup]
        static SavedGame _current;

        [NoAutoStaticsCleanup]
        public static event Action Saved;

        /// <summary>The player's own game, and not one that a test or a picture is made with.</summary>
        public static bool IsHisOwn =>
            _path == null || Path.GetDirectoryName(_path) == Path.GetDirectoryName(Path.Combine(Application.persistentDataPath, FileName));

        /// <summary>Where the file is. Tests point this somewhere else.</summary>
        public static string FilePath
        {
            get => _path ??= His();
            set
            {
                _path = value;
                _current = null;
            }
        }

        /// <summary>The game being played; loaded on first use, new if there is none.</summary>
        public static SavedGame Current => _current ??= Load();

        static string Before => Path.ChangeExtension(FilePath, ".before.json");

        // A computer keeps saved games under the game's name. What he saved under the name before comes with him.
        static string His()
        {
            string own = Path.Combine(Application.persistentDataPath, FileName);
            string before = Path.Combine(Application.persistentDataPath, "..", Rules.GameName.Before, FileName);
            if (!File.Exists(own) && File.Exists(before))
            {
                File.Copy(before, own);
            }

            return own;
        }

        // What the world is told of it.
        sealed class ForTheWorld : IKept
        {
            public bool IsHisOwn => SaveGame.IsHisOwn;

            public float Hour
            {
                get => Current.Hour;
                set => Current.Hour = value;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            Kept.Game = new ForTheWorld();
            _current = null;
            _path = null;
            Saved = null;
        }

        static SavedGame Load()
        {
            if (!File.Exists(FilePath))
            {
                GameLog.Note("save", "no saved game yet at " + FilePath + ": a new one");
                return new SavedGame();
            }

            SaveRead read = Read(FilePath);
            switch (read.Is)
            {
                case SaveIs.TooNew:
                    _path = Path.ChangeExtension(FilePath, $".form{SaveForm.Version}.json");
                    return Load();
                case SaveIs.Older:
                    KeepAside("older");
                    break;
                case SaveIs.Broken:
                    KeepAside("unreadable");
                    read = Read(Before);
                    break;
            }

            return read.Game ?? new SavedGame();
        }

        static SaveRead Read(string path)
        {
            SaveRead read;
            try
            {
                read = SaveForm.Read(File.Exists(path) ? File.ReadAllText(path) : "");
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                read = new SaveRead(SaveIs.Broken, null, e.Message);
            }

            GameLog.Always("save", $"{path}: {read.Is}, {read.Said}");
            return read;
        }

        static void KeepAside(string why)
        {
            try
            {
                File.Copy(FilePath, Path.ChangeExtension(FilePath, "." + why + ".json"), true);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning("The saved game could not be kept aside: " + e.Message);
            }
        }

        /// <summary>Writes the current game. False (with a warning) if the disk will not take it.</summary>
        public static bool Write()
        {
            string temporary = FilePath + ".new";
            try
            {
                string text = SaveForm.Write(Current);
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllText(temporary, text);
                if (File.Exists(FilePath))
                {
                    File.Copy(FilePath, Before, true);
                    File.Replace(temporary, FilePath, null);
                }
                else
                {
                    File.Move(temporary, FilePath);
                }

                Saved?.Invoke();
                return true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning("The game could not be saved: " + e.Message);
                return false;
            }
        }
    }
}
