using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Idukki.Planning;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Direction signs before junctions: which place lies left, right and ahead, and how far, by the shortest good road. Worked out once for the whole
    /// world (<see cref="SignPlanning"/>), built with the square each sign stands in (<see cref="Create"/>). Lettering: Tools/assets/make_sign_atlas.py.
    /// </summary>
    public static partial class RoadSigns
    {
        const float RowHeight = 0.36f;
        const float Border = 0.05f;
        const float Underside = 2.0f;
        const string Folder = "Assets/_Project/Art/Signs/";

        [Serializable]
        sealed class Atlas
        {
            public int size;
            public Entry[] entries;
        }

        [Serializable]
        sealed class Entry
        {
            public string name;
            public int x;
            public int y;
            public int w;
            public int h;
        }

        static Atlas ReadAtlas() =>
            JsonUtility.FromJson<Atlas>(File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Art/Signs/SignNames.json")));

        /// <summary>The names there is lettering for (Tools/assets/make_sign_atlas.py).</summary>
        public static HashSet<string> Lettering()
        {
            var names = new HashSet<string>();
            foreach (Entry e in ReadAtlas().entries)
            {
                if (e.name[0] != '#')
                {
                    names.Add(e.name);
                }
            }

            return names;
        }

        /// <summary>The signs that stand in one square. They are one mesh; each has a post that can be run into.</summary>
        public static void Create(WorldBuild build) => new SignBoards(build).Run();

        static float Needs(Row row, Dictionary<string, Rect> where)
        {
            Rect name = where[row.Name];
            float w = 0.30f + 0.07f + 0.1f + RowHeight * 0.86f * name.width / name.height;
            foreach (char c in Kilometres(row.Metres))
            {
                Rect f = where["#" + c];
                w += 0.27f * f.width / f.height;
            }
            return w;
        }

        /// <summary>As on Indian signs: whole kilometres, and halves below three.</summary>
        static string Kilometres(float metres)
        {
            float km = metres / 1000f;
            if (km >= 3f)
            {
                return Mathf.RoundToInt(km).ToString(CultureInfo.InvariantCulture);
            }

            float half = Mathf.Max(0.5f, Mathf.Round(km * 2f) / 2f);
            return half == Mathf.Floor(half) ? ((int)half).ToString(CultureInfo.InvariantCulture) : $"{(int)half}.5";
        }
    }
}
