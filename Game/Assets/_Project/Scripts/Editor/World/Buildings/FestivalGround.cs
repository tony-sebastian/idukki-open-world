using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Idukki.Planning;
using OpenWorld.People;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// The feast of a town (Life/Festival): paper flags in strings from arecanut poles over its main road, and at one side of it, on level ground, a troupe of
    /// chenda and cymbals with people round them. One for every village
    /// that has room for it; it stands there switched off until its day comes.
    /// </summary>
    public static partial class FestivalGround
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
                NearestRoad(build, centre, ref road, ref at, ref near);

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

        static void NearestRoad(WorldBuild build, Vector2 centre, ref Run road, ref int at, ref float near)
        {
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

        static bool Put(WorldBuild build, string town, Run road, int middle, AudioClip clip, BeatList beats, float walkClipSpeed) =>
            new Troupe(build, town, road, middle, clip, beats, walkClipSpeed).Run();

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
        static void Strings(WorldBuild build, Transform parent, Run road, int middle, float found, float half) =>
            new PaperStrings(build, parent, road, middle, found, half).Run();
    }
}
