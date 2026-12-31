using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Idukki.Editor.Art;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Direction signs before junctions: which place lies left, right and ahead, and how far, by the shortest good road. Worked out once for the whole
    /// world (<see cref="Plan"/>), built with the square each sign stands in (<see cref="Create"/>). Lettering: Tools/assets/make_sign_atlas.py.
    /// </summary>
    public static class RoadSigns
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
        public static List<Sign> Plan(WorldPlan plan)
        {
            List<Run> roads = plan.Roads;
            List<Junction> junctions = plan.Junctions;
            var on = new Dictionary<int, List<(int idx, int junction)>>();
            for (int j = 0; j < junctions.Count; j++)
            {
                foreach ((int run, int idx) in junctions[j].Nodes)
                {
                    if (!on.TryGetValue(run, out var l))
                    {
                        on[run] = l = new List<(int, int)>();
                    }

                    l.Add((idx, j));
                }
            }

            var arms = new List<Arm>();
            var outOf = new List<int>[junctions.Count];
            for (int j = 0; j < outOf.Length; j++)
            {
                outOf[j] = new List<int>();
            }

            void Add(Arm a)
            {
                if (a.To == a.From || a.Length < 6f)
                {
                    return;
                }

                outOf[a.From].Add(arms.Count);
                arms.Add(a);
            }
            foreach (var pair in on)
            {
                Run r = roads[pair.Key];
                var l = pair.Value;
                l.Sort();
                float Between(int a, int b)
                {
                    float m = 0f;
                    for (int i = a; i < b; i++)
                    {
                        m += Vector2.Distance(r.P[i], r.P[i + 1]);
                    }

                    return m;
                }
                for (int k = 0; k < l.Count; k++)
                {
                    if (k + 1 < l.Count)
                    {
                        float m = Between(l[k].idx, l[k + 1].idx);
                        Add(
                            new Arm
                            {
                                From = l[k].junction,
                                To = l[k + 1].junction,
                                Run = pair.Key,
                                Sample = l[k].idx,
                                Step = 1,
                                Length = m,
                            }
                        );
                        Add(
                            new Arm
                            {
                                From = l[k + 1].junction,
                                To = l[k].junction,
                                Run = pair.Key,
                                Sample = l[k + 1].idx,
                                Step = -1,
                                Length = m,
                            }
                        );
                    }
                    if (k == 0 && l[k].idx > 0)
                    {
                        Add(
                            new Arm
                            {
                                From = l[k].junction,
                                Run = pair.Key,
                                Sample = l[k].idx,
                                Step = -1,
                                Length = Between(0, l[k].idx),
                            }
                        );
                    }

                    if (k == l.Count - 1 && l[k].idx < r.Count - 1)
                    {
                        Add(
                            new Arm
                            {
                                From = l[k].junction,
                                Run = pair.Key,
                                Sample = l[k].idx,
                                Step = 1,
                                Length = Between(l[k].idx, r.Count - 1),
                            }
                        );
                    }
                }
            }

            // For every place: the way to it from every junction, found outwards from the place. A narrow lane counts for more than its length, so signs keep
            // to good roads.
            float Effort(Arm a) =>
                a.Length
                * (
                    roads[a.Run].Way.width >= 5.4f ? 1f
                    : roads[a.Run].Way.width >= SignedRoad ? 1.25f
                    : 2.2f
                );
            var into = new List<int>[junctions.Count];
            for (int j = 0; j < into.Length; j++)
            {
                into[j] = new List<int>();
            }

            for (int a = 0; a < arms.Count; a++)
            {
                if (arms[a].To >= 0)
                {
                    into[arms[a].To].Add(a);
                }
            }

            var goals = new List<Goal>();
            HashSet<string> lettered = Lettering();
            var said = new HashSet<string>();
            foreach (string kind in new[] { "town", "village", "hamlet" })
            {
                foreach (Place p in plan.Region.places)
                {
                    if (p.kind != kind || !lettered.Contains(p.name) || !said.Add(p.name))
                    {
                        continue;
                    }

                    var g = new Goal
                    {
                        Name = p.name,
                        Rank =
                            kind == "town" ? 0
                            : kind == "village" ? 1
                            : 2,
                        Reach =
                            kind == "town" ? 30000f
                            : kind == "village" ? 9000f
                            : 5000f,
                        Out = new int[junctions.Count],
                        Far = new float[junctions.Count],
                    };
                    var cost = new float[junctions.Count];
                    for (int j = 0; j < cost.Length; j++)
                    {
                        cost[j] = float.MaxValue;
                        g.Out[j] = -1;
                    }
                    // The arms that pass the place: from their junction it is so far along them.
                    var at = new Vector2(p.x, p.z);
                    var open = new SortedSet<(float, int)>();
                    float nearest = float.MaxValue;
                    int run = -1;
                    int sample = 0;
                    for (int r = 0; r < roads.Count; r++)
                    {
                        if (roads[r].Way.width < 3.9f)
                        {
                            continue;
                        }

                        for (int i = 0; i < roads[r].Count; i += 3)
                        {
                            float d = (roads[r].P[i] - at).sqrMagnitude;
                            if (d < nearest)
                            {
                                nearest = d;
                                run = r;
                                sample = i;
                            }
                        }
                    }
                    if (run < 0 || nearest > 500f * 500f)
                    {
                        continue;
                    }

                    for (int a = 0; a < arms.Count; a++)
                    {
                        Arm arm = arms[a];
                        if (arm.Run != run || (sample - arm.Sample) * arm.Step < 0)
                        {
                            continue;
                        }

                        float along = Mathf.Abs(sample - arm.Sample) * RoadNetwork.Step;
                        if (along > arm.Length + 4f)
                        {
                            continue;
                        }

                        if (along < cost[arm.From])
                        {
                            open.Remove((cost[arm.From], arm.From));
                            cost[arm.From] = along;
                            g.Far[arm.From] = along;
                            g.Out[arm.From] = a;
                            open.Add((along, arm.From));
                        }
                    }
                    while (open.Count > 0)
                    {
                        (float c, int j) = open.Min;
                        open.Remove(open.Min);
                        foreach (int a in into[j])
                        {
                            Arm arm = arms[a];
                            float n = c + Effort(arm);
                            if (n >= cost[arm.From])
                            {
                                continue;
                            }

                            open.Remove((cost[arm.From], arm.From));
                            cost[arm.From] = n;
                            g.Far[arm.From] = g.Far[j] + arm.Length;
                            g.Out[arm.From] = a;
                            open.Add((n, arm.From));
                        }
                    }
                    goals.Add(g);
                }
            }

            var signs = new List<Sign>();
            var taken = new Dictionary<(int, int), List<Sign>>();
            for (int j = 0; j < junctions.Count; j++)
            {
                if (outOf[j].Count < 3)
                {
                    continue;
                }

                int good = 0;
                foreach (int a in outOf[j])
                {
                    if (roads[arms[a].Run].Way.width > SignedRoad)
                    {
                        good++;
                    }
                }

                if (good < 2)
                {
                    continue;
                }

                foreach (int a in outOf[j])
                {
                    Arm by = arms[a];
                    Run r = roads[by.Run];
                    if (r.Way.width < SignedRoad || by.Length < (by.To < 0 ? Before + 10f : NextTooClose))
                    {
                        continue;
                    }

                    int s = by.Sample + by.Step * Mathf.RoundToInt(Before / RoadNetwork.Step);
                    if (s < 1 || s >= r.Count - 1)
                    {
                        continue;
                    }

                    Vector2 way = (r.P[s - by.Step] - r.P[s + by.Step]).normalized;
                    Vector2 enter = Direction(r, by.Sample, by.Step) * -1f;
                    var sign = new Sign
                    {
                        At = r.P[s] + new Vector2(-way.y, way.x) * (r.Way.width * 0.5f + 1.7f),
                        Way = way,
                        HalfRoad = r.Way.width * 0.5f,
                    };
                    foreach (Turn turn in new[] { Turn.Ahead, Turn.Left, Turn.Right })
                    {
                        Goal near = null;
                        Goal town = null;
                        foreach (Goal g in goals)
                        {
                            int o = g.Out[j];
                            if (
                                o < 0
                                || o == a
                                || g.Far[j] < 250f
                                || g.Far[j] > g.Reach
                                || TurnOf(enter, Direction(roads[arms[o].Run], arms[o].Sample, arms[o].Step)) != turn
                            )
                            {
                                continue;
                            }

                            if (
                                g.Rank == 0
                                    ? town == null || g.Far[j] < town.Far[j]
                                    : near == null || g.Far[j] * (1f + g.Rank * 0.5f) < near.Far[j] * (1f + near.Rank * 0.5f)
                            )
                            {
                                if (g.Rank == 0)
                                {
                                    town = g;
                                }
                                else
                                {
                                    near = g;
                                }
                            }
                        }
                        if (near != null && (town == null || near.Far[j] < town.Far[j]))
                        {
                            sign.Rows.Add(
                                new Row
                                {
                                    Turn = turn,
                                    Name = near.Name,
                                    Metres = near.Far[j] + Before,
                                }
                            );
                        }

                        if (town != null)
                        {
                            sign.Rows.Add(
                                new Row
                                {
                                    Turn = turn,
                                    Name = town.Name,
                                    Metres = town.Far[j] + Before,
                                }
                            );
                        }
                    }
                    var turns = new HashSet<Turn>();
                    foreach (Row row in sign.Rows)
                    {
                        turns.Add(row.Turn);
                    }

                    if (turns.Count < 2)
                    {
                        continue; // nothing to choose between
                    }

                    var cell = (Mathf.FloorToInt(sign.At.x / 40f), Mathf.FloorToInt(sign.At.y / 40f));
                    bool crowded = false;
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        for (int dz = -1; dz <= 1; dz++)
                        {
                            if (taken.TryGetValue((cell.Item1 + dx, cell.Item2 + dz), out var others))
                            {
                                foreach (Sign other in others)
                                {
                                    if ((other.At - sign.At).sqrMagnitude < 30f * 30f && Vector2.Dot(other.Way, sign.Way) > 0f)
                                    {
                                        crowded = true;
                                    }
                                }
                            }
                        }
                    }

                    if (crowded)
                    {
                        continue;
                    }

                    if (!taken.TryGetValue(cell, out var list))
                    {
                        taken[cell] = list = new List<Sign>();
                    }

                    list.Add(sign);
                    signs.Add(sign);
                }
            }
            Debug.Log($"IDUKKI_SIGNS {signs.Count} signs, {goals.Count} places on them");
            return signs;
        }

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
        public static void Create(WorldBuild build)
        {
            Atlas atlas = ReadAtlas();
            var where = new Dictionary<string, Rect>();
            float px = 1f / atlas.size;
            foreach (Entry e in atlas.entries)
            {
                where[e.name] = new Rect(e.x * px, 1f - (e.y + e.h) * px, e.w * px, e.h * px);
            }

            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            Transform root = new GameObject("Road Signs").transform;
            int stood = 0;
            foreach (Sign sign in build.Plan.Signs)
            {
                Vector2 at = build.Local(sign.At);
                if (!build.Owns(at))
                {
                    continue;
                }

                int cx = Mathf.RoundToInt(at.x / build.Ground.Cx);
                int cz = Mathf.RoundToInt(at.y / build.Ground.Cz);
                if (build.Road.Covers(cz, cx, -0.9f) || build.WaterNear.Distance(at) < 3f || build.HouseNear.Distance(at) < 5f)
                {
                    continue; // never on another road, in a stream or in a wall
                }

                for (float back = 0f; back < 36f; back += 3f)
                {
                    build.SignNear.Stamp(at - sign.Way * back, 12f);
                }

                float ground = build.Ground.Sample(at);
                var facing = new Vector3(-sign.Way.x, 0f, -sign.Way.y);
                Vector3 right = Vector3.Cross(facing, Vector3.up);
                Vector3 foot = new Vector3(at.x, ground, at.y); // right: as the driver sees the board
                float width = 0f;
                foreach (Row row in sign.Rows)
                {
                    width = Mathf.Max(width, Needs(row, where));
                }

                width += 2f * Border + 0.1f;
                float height = sign.Rows.Count * RowHeight + 2f * Border;
                Vector3 low = foot + Vector3.up * Underside - right * (width * 0.5f);
                void Quad(Vector3 corner, Vector3 along, Vector3 up, Rect r, Vector3 normal)
                {
                    int o = v.Count;
                    v.Add(corner);
                    v.Add(corner + up);
                    v.Add(corner + up + along);
                    v.Add(corner + along);
                    uv.Add(new Vector2(r.xMin, r.yMin));
                    uv.Add(new Vector2(r.xMin, r.yMax));
                    uv.Add(new Vector2(r.xMax, r.yMax));
                    uv.Add(new Vector2(r.xMax, r.yMin));
                    for (int k = 0; k < 4; k++)
                    {
                        n.Add(normal);
                    }

                    t.AddRange(
                        Vector3.Dot(Vector3.Cross(up, along), normal) > 0f
                            ? new[] { o, o + 1, o + 2, o, o + 2, o + 3 }
                            : new[] { o, o + 2, o + 1, o, o + 3, o + 2 }
                    );
                }
                void Plate(float x, float y, float w, float h, float front, Rect r) =>
                    Quad(low + right * x + Vector3.up * y + facing * front, right * w, Vector3.up * h, r, facing);
                Plate(0f, 0f, width, height, 0.030f, where["#white"]);
                Plate(Border * 0.6f, Border * 0.6f, width - Border * 1.2f, height - Border * 1.2f, 0.034f, where["#green"]);
                Quad(low + facing * 0.012f, right * width, Vector3.up * height, where["#grey"], -facing);
                for (int i = 0; i < sign.Rows.Count; i++)
                {
                    Row row = sign.Rows[i];
                    float y = height - Border - (i + 1) * RowHeight;
                    float x = Border + 0.05f;
                    Rect arrow = where["#" + row.Turn.ToString().ToLowerInvariant()];
                    Rect name = where[row.Name];
                    const float A = 0.30f;
                    float tall = RowHeight * 0.86f;
                    float wide = tall * name.width / name.height;
                    float dy = (RowHeight - tall) * 0.5f;
                    if (row.Turn != Turn.Right)
                    {
                        Plate(x, y + (RowHeight - A) * 0.5f, A, A, 0.038f, arrow);
                        x += A + 0.07f;
                    }
                    Plate(x, y + dy, wide, tall, 0.038f, name);
                    float end = width - Border - 0.05f;
                    if (row.Turn == Turn.Right)
                    {
                        end -= A;
                        Plate(end, y + (RowHeight - A) * 0.5f, A, A, 0.038f, arrow);
                        end -= 0.07f;
                    }
                    string far = Kilometres(row.Metres);
                    for (int k = far.Length - 1; k >= 0; k--)
                    {
                        Rect f = where["#" + far[k]];
                        float fh = 0.27f;
                        float fw = fh * f.width / f.height;
                        end -= fw;
                        Plate(end, y + (RowHeight - fh) * 0.5f, fw, fh, 0.038f, f);
                    }
                }
                foreach (float side in new[] { -0.32f, 0.32f })
                {
                    Vector3 post = foot + right * (width * side);
                    post.y = build.Ground.Sample(new Vector2(post.x, post.z)) - 0.4f;
                    float top = foot.y + Underside + height - post.y;
                    const float P = 0.035f;
                    foreach (
                        (Vector3 face, Vector3 along) in new[] { (facing, right), (-facing, right), (right, facing), (-right, facing) }
                    )
                    {
                        Quad(
                            post + face * (face == facing ? 0.01f : P) - along * P,
                            along * (2f * P),
                            Vector3.up * top,
                            where["#grey"],
                            face
                        );
                    }

                    var solid = new GameObject("Sign Post") { isStatic = true };
                    solid.transform.SetParent(root, false);
                    solid.transform.position = post + Vector3.up * (top * 0.5f);
                    solid.AddComponent<BoxCollider>().size = new Vector3(0.09f, top, 0.09f);
                }
                stood++;
            }
            if (stood == 0)
            {
                return;
            }

            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            build.Meshes.Add(mesh, "Signs");
            var go = new GameObject("Boards") { isStatic = true };
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = MaterialLibrary.Plain(
                "M_Road_Sign",
                MaterialLibrary.Load<Texture2D>(Folder + "T_Sign_Names.png"),
                0.42f,
                0.35f
            );
        }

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
