using System.Collections.Generic;
using Idukki.Editor.Art;
using Idukki.Planning;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class RoadAndWaterBuilder
    {
        sealed class Shoulders
        {
            readonly WorldBuild _build;
            Material _earth;
            Transform _root;
            RoadPointGrid _others;
            float[] _out;
            float[] _down;
            int _made;

            public Shoulders(WorldBuild build)
            {
                _build = build;
            }

            public void Run()
            {
                GetReady();
                GoAlongTheRoads();
            }

            void GetReady()
            {
                _earth = MaterialLibrary.Road("M_Road_Bank", "Laterite", 3f, Surfaces.RedEarth, WetRoad.Verge);
                _root = new GameObject("Road Shoulders").transform;
                _others = new RoadPointGrid(_build.Roads);
                _out = new float[] { -0.07f, 0.30f, 0.80f, 1.35f };
                _down = new float[] { 0f, 0.10f, 0.55f, 1f };
                _made = 0;
            }

            void GoAlongTheRoads()
            {
                for (int r = 0; r < _build.Roads.Count; r++)
                {
                    GoAlong(r);
                }
                Debug.Log($"IDUKKI_SHOULDERS {_made} strips");
            }

            void GoAlong(int r)
            {
                Run road = _build.Roads[r];
                if (!WorldBuild.Paved(road))
                {
                    return;
                }

                int self = r;
                float half = road.Way.width * 0.5f;
                foreach (var (from, to) in RoadNetwork.Spans(road, _build.InJunction[r]))
                {
                    foreach (var (start, end) in _build.Own(road, from, to))
                    {
                        Stretch(start, end, road, half, r, self);
                    }
                }
            }

            void Stretch(int start, int end, Run road, float half, int r, int self)
            {
                foreach (float side in new[] { 1f, -1f })
                {
                    LayStrip(start, end, road, side, half, r, self);
                }
            }

            void LayStrip(int start, int end, Run road, float side, float half, int r, int self)
            {
                var v = new List<Vector3>();
                var uv = new List<Vector2>();
                var t = new List<int>();
                int last = -1;
                for (int i = start; i <= end; i++)
                {
                    Vector2 along = (road.P[Mathf.Min(road.Count - 1, i + 1)] - road.P[Mathf.Max(0, i - 1)]).normalized;
                    Vector2 across = new Vector2(-along.y, along.x) * side;
                    Vector2 rim = road.P[i] + across * (half + _out[3]);
                    if (_build.OverWater[r][i] || InJunction(_build, rim) || _others.AnotherRoadNear(rim, self))
                    {
                        last = -1;
                        continue;
                    }
                    int row = v.Count;
                    float Ragged(int k) =>
                        k == 0
                            ? 0f
                            : (
                                Mathf.PerlinNoise(
                                    (road.P[i].x + _build.Shift.x) * 0.31f + 9f * k,
                                    (road.P[i].y + _build.Shift.y) * 0.31f + 5f * side + 20f
                                ) - 0.5f
                            ) * 0.28f;
                    Vector2 foot = road.P[i] + across * (half + _out[3] + Ragged(3));
                    // where its foot really lies: on a steep bank a hand further out is a hand lower
                    float low = Mathf.Clamp(LowestRound(_build, foot, along, across) - 0.03f, road.H[i] - 0.95f, road.H[i] - 0.03f);
                    for (int k = 0; k < _out.Length; k++)
                    {
                        Vector2 p = road.P[i] + across * (half + _out[k] + Ragged(k));
                        v.Add(new Vector3(p.x, Mathf.Lerp(road.H[i] - 0.015f, low, _down[k]), p.y));
                        uv.Add(p + _build.Shift);
                    }
                    if (last >= 0)
                    {
                        for (int k = 0; k + 1 < _out.Length; k++)
                        {
                            int a = last + k;
                            int b = row + k;
                            t.AddRange(side > 0f ? new[] { a, a + 1, b, b, a + 1, b + 1 } : new[] { a, b, a + 1, b, b + 1, a + 1 });
                        }
                    }

                    last = row;
                }
                if (t.Count == 0)
                {
                    return;
                }

                Mesh m = MeshOf(v, uv, t);
                Spawn(_build, _root, "Shoulder " + road.Way.id, m, _earth, true, (_out.Length - 1) * 2);
                _made++;
            }

            static Mesh MeshOf(List<Vector3> v, List<Vector2> uv, List<int> t)
            {
                var m = new Mesh
                {
                    indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16,
                };
                m.SetVertices(v);
                m.SetUVs(0, uv);
                m.SetTriangles(t, 0);
                TurnUpwards(t, m);
                return m;
            }

            static void TurnUpwards(List<int> t, Mesh m)
            {
                m.RecalculateNormals();
                if (m.normals[t[0]].y < 0f)
                {
                    t.Reverse();
                    m.SetTriangles(t, 0);
                    m.RecalculateNormals();
                }
                m.RecalculateTangents();
                m.RecalculateBounds();
            }
        }
    }
}
