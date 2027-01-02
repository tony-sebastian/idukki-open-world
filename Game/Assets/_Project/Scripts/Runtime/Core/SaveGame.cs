using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Idukki.Core
{
    /// <summary>
    /// The saved game: one small JSON file in the player's own folder, written when he sleeps or buys something. Written to a second file first and
    /// then swapped in, so a crash or a power cut while saving never loses the game before it. A file that cannot be read is kept aside, not deleted.
    /// </summary>
    [Serializable]
    public sealed class SaveGame
    {
        public const int CurrentVersion = 1;
        public const int StartingMoney = 500000;

        public int Version = CurrentVersion;
        public int Money = StartingMoney; // rupees
        public float Health = 100f;
        public string Home = ""; // the house he last slept in
        public List<string> Clothes = new List<string>(); // clothes he has bought
        public string Wearing = ""; // and what he has on
        public float Hour = 7.4f; // the time of day, hours since midnight
        public List<string> Houses = new List<string>(); // houses he has bought

        /// <summary>The player's own game, and not one that a test or a picture is made with.</summary>
        public static bool IsHisOwn => _path == null || _path == Path.Combine(Application.persistentDataPath, "save.json");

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

        // A computer keeps saved games under the game's name. What he saved under the name before comes with him.
        static string His()
        {
            string own = Path.Combine(Application.persistentDataPath, "save.json");
            string before = Path.Combine(Application.persistentDataPath, "..", Rules.GameName.Before, "save.json");
            if (!File.Exists(own) && File.Exists(before))
            {
                File.Copy(before, own);
            }

            return own;
        }

        [NoAutoStaticsCleanup]
        static string _path;

        [NoAutoStaticsCleanup]
        static SaveGame _current;

        /// <summary>The game being played; loaded on first use, new if there is none.</summary>
        public static SaveGame Current => _current ??= Load();

        [NoAutoStaticsCleanup]
        public static event Action Saved;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            _current = null;
            _path = null;
            Saved = null;
        }

        static SaveGame Load()
        {
            try
            {
                Diagnostics.GameLog.Note(
                    "save",
                    File.Exists(FilePath) ? "reading the saved game " + FilePath : "no saved game yet at " + FilePath + ": a new one"
                );
                if (!File.Exists(FilePath))
                {
                    return new SaveGame();
                }

                var read = JsonUtility.FromJson<SaveGame>(File.ReadAllText(FilePath));
                if (read != null && read.Version is > 0 and <= CurrentVersion)
                {
                    read.Money = Mathf.Max(0, read.Money);
                    read.Health = Mathf.Clamp(read.Health, 1f, 100f);
                    read.Houses ??= new List<string>();
                    read.Clothes ??= new List<string>();
                    read.Wearing ??= "";
                    read.Hour = read.Hour is >= 0f and < 24f ? read.Hour : 7.4f;
                    return read;
                }
                throw new InvalidDataException("not a save this version can read");
            }
            catch (Exception e)
            {
                Debug.LogWarning(
                    $"The saved game could not be read ({e.Message}); starting a new one. The old file is kept as save.unreadable.json."
                );
                try
                {
                    File.Copy(FilePath, Path.ChangeExtension(FilePath, ".unreadable.json"), true);
                }
                catch (IOException copying)
                {
                    Debug.LogWarning($"The old file could not be kept either: {copying.Message}");
                }

                return new SaveGame();
            }
        }

        /// <summary>Writes the current game. False (with a warning) if the disk will not take it.</summary>
        public static bool Write()
        {
            string temporary = FilePath + ".new";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllText(temporary, JsonUtility.ToJson(Current, true));
                if (File.Exists(FilePath))
                {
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

        /// <summary>1,50,000: rupees as they are written in India.</summary>
        public static string Rupees(int amount)
        {
            string digits = Mathf.Abs(amount).ToString(CultureInfo.InvariantCulture);
            string tail = digits.Length > 3 ? digits[^3..] : digits;
            string head = digits.Length > 3 ? digits[..^3] : "";
            while (head.Length > 2)
            {
                tail = head[^2..] + "," + tail;
                head = head[..^2];
            }
            return (amount < 0 ? "-" : "") + "\u20b9 " + (head.Length > 0 ? head + "," : "") + tail;
        }
    }
}
