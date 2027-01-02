using System;
using System.Collections.Generic;
using OpenWorld.Rules.Saves;

namespace Idukki.Rules.Saves
{
    /// <summary>
    /// How a saved game is written, and how one from any other version of the game is read: an update never costs the player what he has.
    /// <para>To keep something new: a property in <see cref="SavedGame"/>, and its name in <see cref="Take"/> and <see cref="Members"/>. An older file does
    /// not have it, and it gets its usual value; the version stays as it is.</para>
    /// <para>To change what is there already (another name, another unit, one thing split in two): raise <see cref="Version"/> by one and add one step to
    /// <see cref="s_steps"/> that turns the old form into the new. Never change or take out a step that has been in a build. Put a file of the old form into
    /// the tests (SaveFormTests). If the game before could not play with the new file, raise <see cref="ReadableFrom"/> as well.</para>
    /// </summary>
    public static class SaveForm
    {
        public const int Version = 1;

        /// <summary>The oldest version of the form whose game can still play with a file written now.</summary>
        public const int ReadableFrom = 1;

        // The first turns version 1 into 2, the next 2 into 3, and so on: one fewer than Version.
        static readonly Action<Dictionary<string, object>>[] s_steps = Array.Empty<Action<Dictionary<string, object>>>();

        public static SaveRead Read(string text) => Read(text, s_steps);

        /// <summary>The same with steps of its own, for tests.</summary>
        public static SaveRead Read(string text, IReadOnlyList<Action<Dictionary<string, object>>> steps)
        {
            try
            {
                Dictionary<string, object> file = Json.Read(text);
                int from = (int)Number(file, "Version", 0);
                int ours = steps.Count + 1;
                if (from < 1)
                {
                    return new SaveRead(SaveIs.Broken, null, "no version in it");
                }

                if (from > ours && Number(file, "ReadableFrom", from) > ours)
                {
                    return new SaveRead(SaveIs.TooNew, null, $"written by a newer game, in form {from}; this one knows {ours}");
                }

                for (int version = from; version < ours; version++)
                {
                    steps[version - 1](file);
                }

                SavedGame game = Take(file);
                game.Newer = from > ours ? from : 0;
                return new SaveRead(from < ours ? SaveIs.Older : SaveIs.Good, game, $"form {from}");
            }
            catch (Exception e) when (e is FormatException or InvalidCastException or KeyNotFoundException or OverflowException)
            {
                return new SaveRead(SaveIs.Broken, null, e.Message);
            }
        }

        public static string Write(SavedGame game)
        {
            var file = new Dictionary<string, object> { ["Version"] = Math.Max(Version, game.Newer), ["ReadableFrom"] = ReadableFrom };
            foreach ((string name, object value) in Members(game))
            {
                file[name] = value;
            }

            foreach (KeyValuePair<string, object> unknown in game.Rest)
            {
                file[unknown.Key] = unknown.Value;
            }

            return Json.Write(file);
        }

        static IEnumerable<(string name, object value)> Members(SavedGame game)
        {
            yield return ("Money", game.Money);
            yield return ("Health", Math.Round(game.Health, 2));
            yield return ("Home", game.Home);
            yield return ("Clothes", game.Clothes);
            yield return ("Wearing", game.Wearing);
            yield return ("Hour", Math.Round(game.Hour, 4));
            yield return ("Houses", game.Houses);
        }

        // Takes every member it knows out of the file; what is left is the rest. What is missing or makes no sense gets its usual value.
        static SavedGame Take(Dictionary<string, object> file)
        {
            var game = new SavedGame();
            game.Money = (int)Math.Clamp(Number(file, "Money", game.Money), 0, int.MaxValue);
            game.Health = (float)Math.Clamp(Number(file, "Health", game.Health), 1, 100);
            game.Home = Words(file, "Home");
            game.Wearing = Words(file, "Wearing");
            game.Hour = Number(file, "Hour", game.Hour) is >= 0 and < 24 and var hour ? (float)hour : SavedGame.Morning;
            game.Houses.AddRange(Row(file, "Houses"));
            game.Clothes.AddRange(Row(file, "Clothes"));
            foreach ((string name, object _) in Members(game))
            {
                file.Remove(name);
            }

            file.Remove("Version");
            file.Remove("ReadableFrom");
            foreach (KeyValuePair<string, object> unknown in file)
            {
                game.Rest[unknown.Key] = unknown.Value;
            }

            return game;
        }

        static double Number(Dictionary<string, object> file, string name, double usual) =>
            file.TryGetValue(name, out object value) && value is double number ? number : usual;

        static string Words(Dictionary<string, object> file, string name) =>
            file.TryGetValue(name, out object value) && value is string words ? words : "";

        static IEnumerable<string> Row(Dictionary<string, object> file, string name)
        {
            if (!file.TryGetValue(name, out object value) || value is not List<object> row)
            {
                yield break;
            }

            foreach (object one in row)
            {
                if (one is string words)
                {
                    yield return words;
                }
            }
        }
    }
}
