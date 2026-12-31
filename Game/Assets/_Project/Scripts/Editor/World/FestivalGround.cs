using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Idukki.Editor.Art;
using Idukki.People;
using Idukki.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    /// <summary>
    /// The feast of a town (World/Festival): paper flags in strings from arecanut poles over its main road, and at one side of it, on level ground, a troupe of
    /// chenda and cymbals with people round them. One for every village
    /// that has room for it; it stands there switched off until its day comes.
    /// </summary>
    public static class FestivalGround
    {
        const string Tune = "Assets/_Project/Audio/Nature/AMB_Festival_Melam.ogg";
        const string Beats = "Assets/_Project/Audio/Nature/AMB_Festival_Melam.json";
        const string FirstTown = "Kunnimanikkavu";
        const float Reach = 130f;
        const float StringEvery = 11f;
        const float Pole = 6.6f;
        const float Sag = 0.75f;
        const float Step = 1.05f;

        [Serializable]
        sealed class BeatList
        {
            public float[] at;
            public float[] strength;
        }

        public static void Create(WorldBuild build, float walkClipSpeed)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Tune);
            if (!clip || !File.Exists(Beats))
            {
                Debug.Log("IDUKKI_FESTIVAL waits for its recording (Tools/audio/make_festival.py)");
                return;
            }
            var beats = JsonUtility.FromJson<BeatList>(File.ReadAllText(Beats));
            int made = 0;
            Physics.SyncTransforms();
            foreach (var village in build.Plan.Villages)
            {
                Vector2 middle = build.Local(village.at);
                if (!build.Owns(middle))
                {
                    continue;
                }

                List<Vector2> shops = build.Sites.Where(s => s.Shop && Vector2.Distance(s.P, middle) < Reach).Select(s => s.P).ToList();
                if (shops.Count < 4)
                {
                    continue;
                }

                Vector2 centre = shops.Aggregate(Vector2.zero, (a, b) => a + b) / shops.Count;
                Run road = null;
                int at = 0;
                float near = 45f;
                foreach (Run r in build.Roads)
                {
                    if (WorldBuild.Paved(r) && r.Way.width >= 4.4f)
                    {
                        for (int i = 2; i < r.Count - 2; i++)
                        {
                            float d = Vector2.Distance(r.P[i], centre);
                            if (d < near && r.Inside[i])
                            {
                                near = d;
                                road = r;
                                at = i;
                            }
                        }
                    }
                }

                if (road == null)
                {
                    continue;
                }

                if (Put(build, village.name, road, at, clip, beats, walkClipSpeed))
                {
                    made++;
                }
            }
            if (made > 0)
            {
                Debug.Log($"IDUKKI_FESTIVAL {build.SceneName}: {made} festival grounds");
            }
        }

        internal static bool Along(Run road, int from, float metres, out Vector2 p, out float h, out Vector2 way)
        {
            p = way = default;
            h = 0f;
            int step = metres >= 0f ? 1 : -1;
            float left = Mathf.Abs(metres);
            for (int i = from; i + step >= 1 && i + step < road.Count - 1; i += step)
            {
                Vector2 a = road.P[i];
                Vector2 b = road.P[i + step];
                float l = Vector2.Distance(a, b);
                if (l < left)
                {
                    left -= l;
                    continue;
                }
                float t = l > 0f ? left / l : 0f;
                p = Vector2.Lerp(a, b, t);
                h = Mathf.Lerp(road.H[i], road.H[i + step], t);
                way = (b - a).normalized * step;
                return road.Inside[i] && road.Inside[i + step];
            }
            return false;
        }

        internal static bool Clear(Vector3 feet, float radius, float high) =>
            !Physics
                .OverlapCapsule(feet + Vector3.up * (radius + 0.25f), feet + Vector3.up * (high - radius), radius)
                .Any(c => !(c is TerrainCollider) && !c.isTrigger);

        internal static bool Floor(Vector2 p, float near, out Vector3 at)
        {
            at = new Vector3(p.x, near, p.y);
            float best = float.MinValue;
            foreach (RaycastHit hit in Physics.RaycastAll(at + Vector3.up * 2.2f, Vector3.down, 5f))
            {
                if (!hit.collider.isTrigger && !hit.collider.attachedRigidbody && !hit.collider.GetComponentInParent<Person>())
                {
                    best = Mathf.Max(best, hit.point.y);
                }
            }

            if (best == float.MinValue)
            {
                return false;
            }

            at.y = best;
            return true;
        }

        static bool Put(WorldBuild build, string town, Run road, int middle, AudioClip clip, BeatList beats, float walkClipSpeed)
        {
            // Where the troupe stands: nine metres of level, empty ground beside the road, as near to the middle as there is.
            float half = road.Way.width * 0.5f;
            var places = new List<(Vector3 at, Vector3 out_)>();
            float found = 0f;
            int side = 0;
            float[] tries = Enumerable.Range(0, 27).Select(k => (k % 2 == 0 ? 1 : -1) * ((k + 1) / 2) * 4f).ToArray();
            foreach (float off in tries)
            {
                foreach (int s in new[] { 1, -1 })
                {
                    List<(Vector3, Vector3)> row = Row(road, middle, off, s, half + 1.5f, 8);
                    if (row == null)
                    {
                        continue;
                    }

                    places = row;
                    found = off;
                    side = s;
                    break;
                }
                if (places.Count > 0)
                {
                    break;
                }
            }
            if (places.Count == 0)
            {
                Debug.Log($"IDUKKI_FESTIVAL no room at {town}");
                return false;
            }
            var ground = new GameObject("Festival " + town);
            var all = new GameObject("All");
            all.transform.SetParent(ground.transform, false);
            var festival = ground.AddComponent<Festival>();
            Vector3 heart = (places[3].at + places[4].at) * 0.5f;
            var voice = new GameObject("Melam");
            voice.transform.SetParent(all.transform, false);
            voice.transform.position = heart + Vector3.up * 1.2f;
            var sound = voice.AddComponent<AudioSource>();
            sound.clip = clip;
            sound.loop = true;
            sound.playOnAwake = true;
            sound.spatialBlend = 1f;
            sound.minDistance = 7f;
            sound.maxDistance = 230f;
            sound.rolloffMode = AudioRolloffMode.Logarithmic;
            sound.dopplerLevel = 0f;
            sound.spread = 50f;
            sound.volume = 0.9f;
            sound.priority = 40;
            sound.outputAudioMixerGroup = Audio.AudioAssets.Group("SFX");
            festival.Configure(town, all, sound, beats.at, beats.strength, town == FirstTown);
            Strings(build, all.transform, road, middle, found, half);

            GameObject Prefab(string look) =>
                AssetDatabase.LoadAssetAtPath<GameObject>($"{WorldBuild.Gen}/Characters/PF_Person_{look}.prefab");
            GameObject[] men = { Prefab("Man_Drummer"), Prefab("Man_Drummer_Old") };
            int voiceOf = 0;
            Person Stand(GameObject prefab, string name, Vector3 at, Vector3 faces)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                go.name = name;
                go.transform.SetParent(all.transform, true);
                go.transform.SetPositionAndRotation(at, Quaternion.LookRotation(faces));
                var p = go.GetComponent<Person>();
                p.Configure(Person.Role.Bystander, 40 + voiceOf++, false, Vector3.zero, walkClipSpeed);
                p.SetSeenWithin(90f);
                CharacterFactory.Pose(go, "Locomotion");
                return p;
            }
            Material wood = MaterialLibrary.Pbr("M_Chenda_Wood", "WoodDoor", 1f, new Color(1f, 0.62f, 0.38f));
            Material hide = MaterialLibrary.Plain("M_Chenda_Hide", new Color(0.72f, 0.64f, 0.50f), 0.35f);
            Material cord = MaterialLibrary.Plain("M_Chenda_Cord", new Color(0.80f, 0.74f, 0.62f), 0.2f);
            Material stick = MaterialLibrary.Plain("M_Chenda_Stick", new Color(0.62f, 0.44f, 0.26f), 0.4f);
            Material strap = MaterialLibrary.Plain("M_Chenda_Strap", new Color(0.62f, 0.08f, 0.07f), 0.1f);
            Material bronze = MaterialLibrary.Plain("M_Ilathalam", new Color(0.62f, 0.45f, 0.20f), 0.72f, 1f);
            Transform Thing(Transform by, string model, string name)
            {
                MeshFilter from = MaterialLibrary
                    .Load<GameObject>($"Assets/_Project/Art/Props/{model}.fbx")
                    .GetComponentInChildren<MeshFilter>();
                var go = new GameObject(name);
                go.transform.SetParent(by, false);
                go.transform.localPosition = new Vector3(0f, 0.8f, 0.4f);
                go.AddComponent<MeshFilter>().sharedMesh = from.sharedMesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = from.GetComponent<MeshRenderer>()
                    .sharedMaterials.Select(m =>
                        m.name.StartsWith("Wood", StringComparison.Ordinal) ? wood
                        : m.name.StartsWith("Hide", StringComparison.Ordinal) ? hide
                        : m.name.StartsWith("Cord", StringComparison.Ordinal) ? cord
                        : m.name.StartsWith("Bronze", StringComparison.Ordinal) ? bronze
                        : stick
                    )
                    .ToArray();
                return go.transform;
            }
            for (int i = 0; i < places.Count; i++)
            {
                // The leaders in the middle play every beat, those beside them the strong ones; cymbals at both ends.
                bool cymbals = i == 0 || i == places.Count - 1;
                Person p = Stand(men[i % 3 == 1 ? 1 : 0], (cymbals ? "Cymbals " : "Chenda ") + (i + 1), places[i].at, -places[i].out_);
                p.transform.localScale = Vector3.one * (0.96f + 0.02f * ((i * 5) % 4));
                Transform drum = cymbals ? null : Thing(p.transform, "SM_Prop_Chenda", "Chenda");
                Transform right = Thing(p.transform, cymbals ? "SM_Prop_Ilathalam" : "SM_Prop_Chenda_Stick", "Right");
                Transform left = Thing(p.transform, cymbals ? "SM_Prop_Ilathalam" : "SM_Prop_Chenda_Stick", "Left");
                bool leads = i is 3 or 4;
                p.gameObject.AddComponent<Drummer>()
                    .Configure(
                        festival,
                        drum,
                        right,
                        left,
                        1,
                        leads ? i % 2 : 0,
                        cymbals ? 0.5f
                            : leads ? 0f
                            : 0.35f,
                        strap
                    );
            }
            // Those who listen: across the road and beside the troupe.
            string[] looks =
            {
                "Woman_SetMundu",
                "Man_Old",
                "Boy_School",
                "Woman_Saree",
                "Man_Young",
                "Girl_School",
                "Woman_Churidar",
                "Man_Stout",
                "Woman_Young",
                "Man_Thin",
                "Woman_Stout",
                "Man_Mundu",
            };
            int came = 0;
            var rnd = new System.Random(town.Length * 7919 + town[0]);
            for (int k = 0; k < 26 && came < looks.Length; k++)
            {
                bool across = k < 16;
                float off = across ? found - 8f + k * 1.05f : found + (k % 2 == 0 ? 1f : -1f) * (5.6f + (k - 16) / 2 * 0.95f);
                if (rnd.Next(4) == 0 || !Along(road, middle, off, out Vector2 p, out float h, out Vector2 way))
                {
                    continue;
                }

                if (off < 0f)
                {
                    way = -way;
                }

                Vector2 o = new Vector2(way.y, -way.x) * (across ? -side : side);
                p += o * (half + 1.0f + 0.7f * (float)rnd.NextDouble());
                if (!Floor(p, h, out Vector3 feet) || Mathf.Abs(feet.y - h) > 0.7f || !Clear(feet, 0.26f, 1.7f))
                {
                    continue;
                }

                GameObject who = Prefab(looks[came]);
                if (!who)
                {
                    came++;
                    continue;
                }
                Vector3 to = heart - feet;
                to.y = 0f;
                Person one = Stand(who, "Listener " + ++came, feet, to);
                if (came % 5 == 2)
                {
                    one.SetHabit(Person.Habit.Phone);
                }
                else if (came % 5 == 4)
                {
                    one.SetHabit(Person.Habit.FoldArms);
                }

                Physics.SyncTransforms();
            }
            all.SetActive(false);
            return true;
        }

        // Places in a row beside the road, or null when something stands there or the ground is not level.
        static List<(Vector3, Vector3)> Row(Run road, int middle, float off, int side, float out_, int many)
        {
            var row = new List<(Vector3, Vector3)>();
            float low = float.MaxValue;
            float high = float.MinValue;
            for (int i = 0; i < many; i++)
            {
                if (!Along(road, middle, off + (i - (many - 1) * 0.5f) * Step, out Vector2 p, out float h, out Vector2 way))
                {
                    return null;
                }

                if (off + (i - (many - 1) * 0.5f) * Step < 0f)
                {
                    way = -way;
                }

                Vector2 o = new Vector2(way.y, -way.x) * side;
                p += o * (out_ + 0.35f * Mathf.Abs(i - (many - 1) * 0.5f) * -0.25f + 0.2f);
                if (!Floor(p, h, out Vector3 feet) || Mathf.Abs(feet.y - h) > 0.45f || !Clear(feet, 0.42f, 1.8f))
                {
                    return null;
                }

                low = Mathf.Min(low, feet.y - h);
                high = Mathf.Max(high, feet.y - h);
                row.Add((feet, new Vector3(o.x, 0f, o.y)));
            }
            return high - low < 0.35f ? row : null;
        }

        // Flags of thin paper on cords between two poles, every eleven metres of the road.
        static void Strings(WorldBuild build, Transform parent, Run road, int middle, float found, float half)
        {
            Color[] papers =
            {
                new Color(0.78f, 0.06f, 0.07f),
                new Color(0.95f, 0.70f, 0.04f),
                new Color(0.04f, 0.42f, 0.16f),
                new Color(0.05f, 0.20f, 0.62f),
                new Color(0.90f, 0.88f, 0.84f),
                new Color(0.80f, 0.12f, 0.46f),
            };
            string[] names = { "Red", "Yellow", "Green", "Blue", "White", "Pink" };
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>[8];
            for (int i = 0; i < 8; i++)
            {
                t[i] = new List<int>();
            }

            void Quad(int m, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int o = v.Count;
                v.AddRange(new[] { a, b, c, d });
                uv.AddRange(new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right });
                t[m].AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 });
            }
            void Tube(int m, Vector3 a, Vector3 b, float ra, float rb, int sides)
            {
                Vector3 d = (b - a).normalized;
                Vector3 x = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
                Vector3 y = Vector3.Cross(d, x);
                for (int i = 0; i < sides; i++)
                {
                    float p = 2f * Mathf.PI * i / sides;
                    float q = 2f * Mathf.PI * (i + 1) / sides;
                    Vector3 u = x * Mathf.Cos(p) + y * Mathf.Sin(p);
                    Vector3 w = x * Mathf.Cos(q) + y * Mathf.Sin(q);
                    Quad(m, a + u * ra, b + u * rb, b + w * rb, a + w * ra);
                }
            }
            var colliders = new List<(Vector3, float)>();
            int strings = 0;
            for (int k = -3; k <= 3; k++)
            {
                float off = found + (k + 0.5f) * StringEvery + (k >= 0 ? 1.3f : -1.3f);
                if (!Along(road, middle, off, out Vector2 p, out float h, out Vector2 way))
                {
                    continue;
                }

                Vector2 o = new Vector2(way.y, -way.x);
                var tops = new Vector3[2];
                bool ok = true;
                for (int s = 0; s < 2; s++)
                {
                    Vector2 q = p + o * ((s == 0 ? 1f : -1f) * (half + 0.95f));
                    if (
                        !Floor(q, h, out Vector3 foot)
                        || Mathf.Abs(foot.y - h) > 1.2f
                        || !Clear(foot, 0.22f, 3.5f)
                        || Roadside.Beside(build, build.Roads.IndexOf(road), q, 0.5f)
                    )
                    {
                        ok = false;
                        break;
                    }
                    tops[s] = new Vector3(q.x, h + Pole, q.y);
                }
                if (!ok)
                {
                    continue;
                }

                strings++;
                foreach (Vector3 top in tops)
                {
                    Vector3 foot = new Vector3(top.x, h - 0.8f, top.z);
                    Tube(6, foot, top, 0.062f, 0.045f, 9);
                    Tube(0, top, top + Vector3.up * 0.28f, 0.05f, 0.012f, 6);
                    colliders.Add((foot, Pole + 0.8f));
                }
                const int Parts = 22;
                Vector3 On(float x) => Vector3.Lerp(tops[0], tops[1], x) + Vector3.down * (0.12f + Sag * 4f * x * (1f - x));
                var rnd = new System.Random(k + 91);
                for (int i = 0; i < Parts; i++)
                {
                    Vector3 a = On(i / (float)Parts);
                    Vector3 b = On((i + 1f) / Parts);
                    Tube(7, a, b, 0.006f, 0.006f, 3);
                    int m = (i + k + 6) % 6;
                    Vector3 blow = new Vector3(way.x, 0f, way.y) * (0.03f + 0.10f * (float)rnd.NextDouble());
                    Vector3 a1 = Vector3.Lerp(a, b, 0.08f);
                    Vector3 b1 = Vector3.Lerp(a, b, 0.92f);
                    Vector3 c = (a + b) * 0.5f + Vector3.down * 0.34f + blow;
                    Vector3 mid = (a1 + b1) * 0.5f + Vector3.down * 0.13f + blow * 0.9f;
                    foreach (bool back in new[] { false, true })
                    {
                        if (back)
                        {
                            Quad(m, a1, mid, b1, b1);
                            Quad(m, a1, c, mid, mid);
                            Quad(m, mid, c, b1, b1);
                        }
                        else
                        {
                            Quad(m, a1, b1, mid, mid);
                            Quad(m, a1, mid, c, c);
                            Quad(m, mid, b1, c, c);
                        }
                    }
                }
            }
            if (strings == 0)
            {
                return;
            }

            var mesh = new Mesh { indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.subMeshCount = 8;
            for (int i = 0; i < 8; i++)
            {
                mesh.SetTriangles(t[i], i);
            }

            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            build.Meshes.Add(mesh, "Festival Flags");
            var go = new GameObject("Flags");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var draw = go.AddComponent<MeshRenderer>();
            draw.sharedMaterials = papers
                .Select((c, i) => MaterialLibrary.Plain("M_Paper_" + names[i], c, 0.25f))
                .Append(MaterialLibrary.Plain("M_Arecanut_Pole", new Color(0.50f, 0.47f, 0.40f), 0.2f))
                .Append(MaterialLibrary.Plain("M_Festival_Cord", new Color(0.55f, 0.52f, 0.46f), 0.15f))
                .ToArray();
            draw.shadowCastingMode = ShadowCastingMode.On;
            var lod = go.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(0.05f, new Renderer[] { draw }) });
            lod.RecalculateBounds();
            foreach ((Vector3 foot, float high) in colliders)
            {
                var c = go.AddComponent<CapsuleCollider>();
                c.center = foot + Vector3.up * high * 0.5f;
                c.height = high;
                c.radius = 0.07f;
            }
        }
    }
}
