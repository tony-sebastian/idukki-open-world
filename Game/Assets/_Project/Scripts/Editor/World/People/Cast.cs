using System;
using System.IO;
using OpenWorld.People;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Who is who. Every person made for the game has a folder of his own under Art/Characters with his model, his pictures and person.json (made by
    /// Tools/characters/new-person.sh); cast.json says which of them the player is, whose body the men of the village have, and on whose skeleton the
    /// movements were made. To change the player, the name in cast.json is changed. Nothing else in the tools knows anybody by name (CastTests).
    /// </summary>
    public static class Cast
    {
        const string Folder = "Assets/_Project/Art/Characters/";
        const string Moves = Folder + "Licensed/Animations/";

        [Serializable]
        sealed class Roles
        {
            public string player;
            public string village;
            public string movements;
        }

        /// <summary>person.json: what is known of one of them.</summary>
        [Serializable]
        public sealed class About
        {
            public string name;
            public float height;
            public float eyes;
            public string clothesOf;
            public string source;
            public string licence;
            public BodyBuild.Thickness build;
        }

        static Roles Parts => JsonUtility.FromJson<Roles>(File.ReadAllText(Folder + "cast.json"));

        /// <summary>Whom the player is. IDUKKI_PLAYER=Name tries somebody else without changing cast.json.</summary>
        public static string Player
        {
            get
            {
                string tried = Environment.GetEnvironmentVariable("IDUKKI_PLAYER");
                return string.IsNullOrEmpty(tried) ? Parts.player : tried;
            }
        }

        public static string Village => Parts.village;

        public static string Movements => Folder + Parts.movements + "/Animations/";

        public static string LicensedMovements => Moves;

        public static string Model(string who) => $"{Folder}{who}/SM_Character_{who}.fbx";

        public static string Picture(string who, string part, string kind) => $"{Folder}{who}/T_{who}_{part}_{kind}.png";

        public static string Prefab(string gen, string who) => $"{gen}/Characters/PF_Character_{who}.prefab";

        /// <summary>The folding of the mundu by hand. Fingers and cloth were recorded together on one body and fit no other: a new person folds it at once
        /// until his own has been made.</summary>
        public static string FoldingByHand(string who) => Moves + (who == Parts.movements ? "MunduMoves.bytes" : $"MunduMoves_{who}.bytes");

        public static About Of(string who)
        {
            string file = $"{Folder}{who}/person.json";
            if (!File.Exists(file))
            {
                throw new FileNotFoundException(
                    $"Nobody called {who} has been made for the game: {file} is missing. See docs/CHARACTERS.md, \"A new person\"."
                );
            }

            return JsonUtility.FromJson<About>(File.ReadAllText(file));
        }
    }
}
