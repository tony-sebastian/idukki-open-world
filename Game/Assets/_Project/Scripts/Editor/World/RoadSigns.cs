using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Direction signs before junctions: which place lies left, right and ahead, and how far, by the shortest good road. Worked out once for the whole
    /// world (<see cref="Plan"/>), built with the square each sign stands in (<see cref="Create"/>). Lettering: Tools/assets/make_sign_atlas.py.
    /// </summary>
    public static partial class RoadSigns
    {
        const float Before = 28f;
        const float NextTooClose = 50f;
        const float SignedRoad = 4.4f; // metres before the junction; a stretch shorter than this has its sign at the junction before; narrower roads get none
        const float RowHeight = 0.36f;
        const float Border = 0.05f;
        const float Underside = 2.0f;
        const string Folder = "Assets/_Project/Art/Signs/";

        public enum Turn
        {
            Ahead,
            Left,
            Right,
        }

        public struct Row
        {
            public Turn Turn;
            public string Name;
            public float Metres;
        }

        public sealed class Sign
        {
            public Vector2 At { get; set; }
            public Vector2 Way { get; set; }
            public float HalfRoad { get; set; }
            public List<Row> Rows { get; set; } = new List<Row>();
        }

        // One way out of a junction: along a road, up or down its samples, to the next junction (or -1: the road ends).
        sealed class Arm
        {
            public int From { get; set; }
            public int To { get; set; } = -1;
            public int Run { get; set; }
            public int Sample { get; set; }
            public int Step { get; set; }
            public float Length { get; set; }
        }

        sealed class Goal
        {
            public string Name { get; set; }
            public int Rank { get; set; }
            public float Reach { get; set; }
            public int[] Out { get; set; }
            public float[] Far { get; set; }
        }

        /// <summary>Every sign of the world, in metres from its south-west corner.</summary>
        public static List<Sign> Plan(WorldPlan plan) => new SignPlan(plan).Run();

        // The way a road leaves a junction, judged some eighteen metres out, where its own course shows.
        static Vector2 Direction(Run r, int sample, int step)
        {
            int to = Mathf.Clamp(sample + step * 9, 0, r.Count - 1);
            return (r.P[to] - r.P[sample]).normalized;
        }

        static Turn TurnOf(Vector2 enter, Vector2 leave)
        {
            float right = -Vector2.SignedAngle(enter, leave);
            return Mathf.Abs(right) < 38f ? Turn.Ahead
                : right < 0f ? Turn.Left
                : Turn.Right;
        }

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

        static HashSet<string> Lettering()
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
