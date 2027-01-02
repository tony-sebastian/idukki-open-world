using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Idukki.World;
using OpenWorld.World;
using UnityEngine;
using StringComparison = System.StringComparison;

namespace Idukki.Editor.Build
{
    public static partial class PreviewCapture
    {
        /// <summary>One picture, or several, for each word that is asked for: the name of a place, or one of the signs below.</summary>
        sealed class PlacesFilm
        {
            readonly Camera _cam;

            public PlacesFilm(Camera cam) => _cam = cam;

            void Draw(Vector3 eye, Quaternion look, float fov, string file)
            {
                _cam.transform.SetPositionAndRotation(eye, look);
                _cam.fieldOfView = fov;
                SeeWater(_cam, eye);
                Save(_cam, Path.Combine(PreviewFolder, file + ".png"), 2);
            }

            public void Take(string name)
            {
                if (name == "Track")
                {
                    AlongTheTrack();
                    return;
                }
                if (name == "Rivers")
                {
                    Rivers(Draw); // every river bridge that is loaded: from the bank, from over it, from in the water under it, and from below the surface
                    return;
                }
                switch (name[0])
                {
                    case '#':
                        HeightsAlong(name);
                        break;
                    case '=':
                        ThingsBesideARoad(name);
                        break;
                    case '$':
                        ShopsNear(name);
                        break;
                    case '@':
                        AnyView(name);
                        break;
                    default:
                        Place(name);
                        break;
                }
            }

            /// <summary>#x;z;x2;z2: no picture, the heights of the ground along a line, every two metres, and of the water there.</summary>
            static void HeightsAlong(string name)
            {
                float[] q = System.Array.ConvertAll(name.Substring(1).Split(';'), t =>
                    float.Parse(t, System.Globalization.CultureInfo.InvariantCulture)
                );
                var a = new Vector3(q[0], 0f, q[1]);
                var b = new Vector3(q[2], 0f, q[3]);
                Idukki.Editor.World.WorldScenes.Around(a, 300f);
                Physics.SyncTransforms();
                var line = new System.Text.StringBuilder("IDUKKI_LINE");
                for (float d = 0f; d <= Vector3.Distance(a, b); d += 2f)
                {
                    Vector3 p = Vector3.MoveTowards(a, b, d);
                    line.Append($" {d:0}:{Ground.Height(p, 0f):0.0}");
                    if (Surface(p, out float w))
                    {
                        line.Append($"~{w:0.0}");
                    }
                }
                Debug.Log(line);
            }

            void AlongTheTrack()
            {
                int k = 0;
                TrailSurface[] all = Object.FindObjectsByType<TrailSurface>();
                System.Array.Sort(all, (u, w) =>
                    int.Parse(u.name.Substring(6), CultureInfo.InvariantCulture)
                        .CompareTo(int.Parse(w.name.Substring(6), CultureInfo.InvariantCulture))
                );
                foreach (TrailSurface t in all)
                {
                    Vector3 from = t.Point(2);
                    Vector3 to = t.Point(Mathf.Min(t.Count - 1, 30));
                    Draw(
                        from + Vector3.up * 2.1f,
                        Quaternion.LookRotation(to + Vector3.up * 0.2f - from - Vector3.up * 2.1f),
                        62f,
                        $"track_{++k:00}"
                    );
                }
            }

            /// <summary>=Name;how many: the first so many things of that name beside a road, each seen along its length from the road.</summary>
            void ThingsBesideARoad(string name)
            {
                string[] q = name.Substring(1).Split(';');
                int k = 0;
                foreach (MeshFilter thing in InOrder(Object.FindObjectsByType<MeshFilter>()))
                {
                    if (thing.name != q[0] || !thing.sharedMesh || k >= int.Parse(q[1], CultureInfo.InvariantCulture))
                    {
                        continue;
                    }

                    Vector3[] v = thing.sharedMesh.vertices;
                    Vector3 first = thing.transform.TransformPoint(v[0]);
                    Vector3 mid = thing.transform.TransformPoint(v[v.Length / 2]);
                    if ((first - mid).magnitude < 9f)
                    {
                        continue;
                    }

                    k++;
                    Vector3 road = NearestRoadPoint(first, mid);
                    Vector3 eye = road + (first - mid).normalized * 3f + Vector3.up * 1.9f;
                    Draw(eye, Quaternion.LookRotation(mid + Vector3.up * 0.4f - eye), 58f, q[0].Replace(" ", "") + k);
                }
            }

            static Vector3 NearestRoadPoint(Vector3 first, Vector3 otherwise)
            {
                Vector3 road = otherwise;
                float least = 1e9f;
                foreach (RoadSamples r in Object.FindObjectsByType<RoadSamples>())
                {
                    foreach (Vector3 p in r.Points)
                    {
                        float d = (p - first).sqrMagnitude;
                        if (d < least)
                        {
                            least = d;
                            road = p;
                        }
                    }
                }

                return road;
            }

            /// <summary>$x;z;how many: the open shops nearest to a point, each from the road, and down the street past the first of them.</summary>
            void ShopsNear(string name)
            {
                float[] q = System.Array.ConvertAll(name.Substring(1).Split(';'), t =>
                    float.Parse(t, System.Globalization.CultureInfo.InvariantCulture)
                );
                var middle = new Vector3(q[0], 0f, q[1]);
                Idukki.Editor.World.WorldScenes.Around(middle, 300f);
                Physics.SyncTransforms();
                Shop[] shops = Object.FindObjectsByType<Shop>();
                System.Array.Sort(shops, (u, w) =>
                    new Vector2(u.transform.position.x - middle.x, u.transform.position.z - middle.z).sqrMagnitude.CompareTo(
                        new Vector2(w.transform.position.x - middle.x, w.transform.position.z - middle.z).sqrMagnitude
                    )
                );
                for (int i = 0; i < Mathf.Min(shops.Length, (int)q[2]); i++)
                {
                    Transform t = shops[i].transform;
                    Debug.Log($"IDUKKI_PREVIEW shop {i} {shops[i].Trade} {t.position}");
                    Draw(t.TransformPoint(new Vector3(0.6f, 1.55f, 5.2f)), t.rotation * Quaternion.Euler(4f, 187f, 0f), 58f, $"shop_{i}");
                    if (i % 4 == 0)
                    {
                        Draw(
                            t.TransformPoint(new Vector3(-9f, 1.9f, 5.5f)),
                            t.rotation * Quaternion.Euler(2f, 118f, 0f),
                            62f,
                            $"street_{i}"
                        );
                    }
                }
                LandmarksNear(middle);
            }

            void LandmarksNear(Vector3 middle)
            {
                var faces = new List<LODGroup>(
                    System.Array.FindAll(Object.FindObjectsByType<LODGroup>(), g => g.name.StartsWith("Landmark", StringComparison.Ordinal))
                );
                faces.Sort((u, w) => (u.transform.position - middle).sqrMagnitude.CompareTo((w.transform.position - middle).sqrMagnitude));
                for (int i = 0; i < Mathf.Min(faces.Count, 6); i++)
                {
                    Transform t = faces[i].transform;
                    Debug.Log($"IDUKKI_PREVIEW landmark {i} {t.name} {t.position}");
                    Draw(
                        t.TransformPoint(new Vector3(5.5f, 2.3f, 8.5f)),
                        t.rotation * Quaternion.Euler(3f, 212f, 0f),
                        62f,
                        $"landmark_{i}"
                    );
                }
            }

            /// <summary>@x;height above ground;z;heading;pitch;field of view: any view in the scene; with ;w at the end the height is above the
            /// water.</summary>
            void AnyView(string name)
            {
                bool wet = name.EndsWith(";w", StringComparison.Ordinal);
                float[] n = System.Array.ConvertAll((wet ? name.Substring(1, name.Length - 3) : name.Substring(1)).Split(';'), t =>
                    float.Parse(t, System.Globalization.CultureInfo.InvariantCulture)
                );
                var spot = new Vector3(n[0], 0f, n[2]);
                Idukki.Editor.World.WorldScenes.Around(spot, 500f);
                Physics.SyncTransforms();
                spot.y = (wet && Surface(spot, out float top) ? top : Ground.Height(spot, 0f)) + n[1];
                Draw(
                    spot,
                    Quaternion.Euler(n[4], n[3], 0f),
                    n[5],
                    $"view_{n[0]:0}_{n[2]:0}{(wet ? "_w" + n[1].ToString("0.0", CultureInfo.InvariantCulture) : "")}"
                );
            }

            void Place(string name)
            {
                WorldPlace place = System.Array.Find(Object.FindObjectsByType<WorldPlace>(), w =>
                    w.DisplayName.StartsWith(name, StringComparison.Ordinal)
                );
                if (!place)
                {
                    Debug.LogWarning("IDUKKI_WARN no place " + name);
                    return;
                }
                Vector3 at = place.transform.position;
                Idukki.Editor.World.WorldScenes.Around(at, 600f);
                Physics.SyncTransforms();
                (Vector3 best, Vector3 next) = NearestRoad(at);
                Vector3 way = next - best;
                way.y = 0f;
                way.Normalize();
                float height = Mathf.Max(best.y, Ground.Height(best, best.y));
                foreach (
                    (Vector3 from, Vector3 to, string view) in new[]
                    {
                        (best + Vector3.up * 2.4f - way * 4f, best + Vector3.up * 1.4f + way * 20f, "road"),
                        (new Vector3(best.x, height + 90f, best.z) - way * 170f, best + way * 60f, "air"),
                    }
                )
                {
                    Vector3 eye = from;
                    eye.y = Mathf.Max(eye.y, Ground.Height(eye, eye.y) + 2f);
                    Draw(eye, Quaternion.LookRotation(to - eye), 60f, $"place_{name.Replace(' ', '_')}_{view}");
                }
            }

            static (Vector3 best, Vector3 next) NearestRoad(Vector3 at)
            {
                Vector3 best = at;
                Vector3 next = at + Vector3.forward;
                float near = float.MaxValue;
                foreach (RoadSamples roads in Object.FindObjectsByType<RoadSamples>())
                {
                    Vector3[] p = roads.Points;
                    for (int i = 0; i + 6 < p.Length; i++)
                    {
                        float d = new Vector2(p[i].x - at.x, p[i].z - at.z).sqrMagnitude;
                        if (d < near && (p[i + 6] - p[i]).magnitude < 16f)
                        {
                            near = d;
                            best = p[i];
                            next = p[i + 6];
                        }
                    }
                }
                return (best, next);
            }
        }
    }
}
