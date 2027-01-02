using System.Collections.Generic;
using System.IO;
using OpenWorld.World;
using UnityEngine;
using StringComparison = System.StringComparison;

namespace Idukki.Editor.Build
{
    public static partial class PreviewCapture
    {
        /// <summary>The twenty views of the tour: around the jeep, at the largest bridges, and at eye level along the roads.</summary>
        sealed class Tour
        {
            readonly Transform _car;
            readonly List<(Vector3 pos, Vector3 look, float fov)> _views = new();

            public Tour(Transform car) => _car = car;

            public List<(Vector3 pos, Vector3 look, float fov)> Views()
            {
                Rel(new Vector3(0f, 2.6f, -7.5f), new Vector3(0, 1.0f, 6f), 58f);
                Rel(new Vector3(0.36f, 0.86f, -0.12f), new Vector3(0.36f, 0.70f, 30f), 70f);
                Rel(new Vector3(-3.4f, 1.1f, 5.5f), new Vector3(0, 0.7f, 0), 50f);
                Rel(new Vector3(4.2f, 1.5f, -4.5f), new Vector3(0, 0.8f, 0.5f), 50f);
                Rel(new Vector3(-40f, 60f, -120f), new Vector3(0, 0, 160f), 55f);
                Rel(new Vector3(60f, 260f, -420f), new Vector3(0, 0, 300f), 50f);
                AtTheBridges();
                AlongTheRoads();
                return _views;
            }

            void Rel(Vector3 off, Vector3 look, float fov) =>
                _views.Add((_car.position + _car.rotation * off, _car.position + _car.rotation * look, fov));

            /// <summary>The largest crossings, seen from beside the stream.</summary>
            void AtTheBridges()
            {
                GameObject bridgesRoot = GameObject.Find("Bridges");
                if (!bridgesRoot)
                {
                    return;
                }

                var spans = new System.Collections.Generic.List<Bounds>();
                foreach (Transform b in bridgesRoot.transform)
                {
                    spans.Add(b.GetComponent<MeshRenderer>().bounds);
                }

                spans.Sort((x, y) => y.size.sqrMagnitude.CompareTo(x.size.sqrMagnitude));
                for (int i = 0; i < Mathf.Min(4, spans.Count); i++)
                {
                    Bounds s = spans[i];
                    Vector3 across = s.size.x > s.size.z ? Vector3.forward : Vector3.right;
                    float back = Mathf.Max(s.size.x, s.size.z) * 0.9f + 7f;
                    Vector3 eye = s.center + across * back;
                    eye.y = Mathf.Max(s.max.y + 1.5f, Ground.Height(eye, s.max.y) + 1.7f);
                    _views.Add((eye, s.center, 55f));
                }
            }

            /// <summary>Eye-level points on the roads, nearest first, taking one every so often so they spread out from the start.</summary>
            void AlongTheRoads()
            {
                List<(Vector3 p, Vector3 fwd)> points = RoadPoints();
                points.Sort((x, y) => (x.p - _car.position).sqrMagnitude.CompareTo((y.p - _car.position).sqrMagnitude));
                int taken = 0;
                float spacing = 70f;
                foreach (var pt in points)
                {
                    if (_views.Count >= 20)
                    {
                        break;
                    }

                    bool far = _views.TrueForAll(v => (v.pos - pt.p).sqrMagnitude >= spacing * spacing);
                    if (!far || (pt.p - _car.position).magnitude < 25f)
                    {
                        continue;
                    }

                    Vector3 fwd = taken % 2 == 0 ? pt.fwd : -pt.fwd;
                    Vector3 left = Vector3.Cross(fwd, Vector3.up);
                    Vector3 eye = pt.p + Vector3.up * 1.65f + left * 1.1f; // standing on the left side of the road, where traffic drives in India
                    _views.Add((eye, eye + fwd * 40f + Vector3.down * 1.5f, 62f));
                    taken++;
                }
            }

            static List<(Vector3 p, Vector3 fwd)> RoadPoints()
            {
                var points = new List<(Vector3 p, Vector3 fwd)>();
                foreach (MeshFilter mf in GameObject.Find("Roads").GetComponentsInChildren<MeshFilter>())
                {
                    if (mf.name.StartsWith("Junction", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    Vector3[] v = mf.sharedMesh.vertices; // junctions are fans, not strips
                    for (int i = 0; i + 3 < v.Length; i += 2)
                    {
                        Vector3 a = mf.transform.TransformPoint((v[i] + v[i + 1]) * 0.5f);
                        Vector3 b = mf.transform.TransformPoint((v[i + 2] + v[i + 3]) * 0.5f);
                        if ((b - a).sqrMagnitude > 0.01f)
                        {
                            points.Add((a, (b - a).normalized));
                        }
                    }
                }
                return points;
            }
        }

        static void TakeTour()
        {
            Camera cam = StillCamera();
            Transform car = Object.FindAnyObjectByType<Idukki.Player.PlayerSession>().Vehicle.transform;
            RestOnTheRoad(car);
            Directory.CreateDirectory(PreviewFolder);
            List<(Vector3 pos, Vector3 look, float fov)> views = new Tour(car).Views();
            WarmUp(cam, views[0].pos);
            for (int i = 0; i < views.Count; i++)
            {
                cam.transform.position = views[i].pos;
                cam.transform.LookAt(views[i].look);
                cam.fieldOfView = views[i].fov;
                cam.nearClipPlane = i == 1 ? 0.08f : 0.3f;
                Save(cam, Path.Combine(PreviewFolder, $"tour_{i + 1:00}.png"));
            }
            Debug.Log("IDUKKI_TOUR_OK " + views.Count);
        }
    }
}
