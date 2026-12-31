using System.Collections.Generic;
using System.Linq;
using Idukki.Editor.Art;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class Roadside
    {
        sealed partial class RoadsideWork
        {
            readonly WorldBuild _build;
            Material _rubble;
            Material _cement;
            Material _hole;
            Material _white;
            Material _black;
            Transform _root;
            float _walls;
            int _stones;
            float _slabs;
            List<Vector2> _shops;
            Vector2[] _trail;

            public RoadsideWork(WorldBuild build)
            {
                _build = build;
            }

            public void Run()
            {
                GetReady();
                GoAlongTheRoads();
                Finish();
            }

            void GetReady()
            {
                _rubble = MaterialLibrary.Pbr("M_Rubble_Wall", "RubbleMasonry", 1f, new Color(0.80f, 0.78f, 0.74f));
                _cement = MaterialLibrary.Pbr("M_Roadside_Cement", "WornConcrete", 1f, new Color(0.62f, 0.61f, 0.58f));
                _hole = MaterialLibrary.Plain("M_Weep_Hole", new Color(0.03f, 0.03f, 0.03f), 0.1f);
                _white = MaterialLibrary.Plain("M_Guard_White", new Color(0.72f, 0.71f, 0.67f), 0.25f);
                _black = MaterialLibrary.Plain("M_Guard_Black", new Color(0.045f, 0.045f, 0.048f), 0.3f);
                _root = new GameObject("Roadside").transform;
                _walls = 0f;
                _stones = 0;
                _slabs = 0f;
                _shops = _build.Sites.Where(s => s.Shop).Select(s => s.P).ToList();
                _trail =
                    OffRoadTrail.Laid.Length > 1
                        ? new[] { OffRoadTrail.Laid[0] - _build.Shift, OffRoadTrail.Laid[^1] - _build.Shift }
                        : System.Array.Empty<Vector2>();
            }

            void GoAlongTheRoads()
            {
                for (int r = 0; r < _build.Roads.Count; r++)
                {
                    GoAlong(r);
                }
            }

            void GoAlong(int r)
            {
                Run road = _build.Roads[r];
                if (!WorldBuild.Paved(road))
                {
                    return;
                }

                bool main = road.Way.width >= 4.4f && road.Way.cls is "primary" or "secondary" or "tertiary" or "unclassified";
                float half = road.Way.width * 0.5f;
                foreach (var (from, to) in RoadNetwork.Spans(road, _build.InJunction[r]))
                {
                    foreach (var (start, end) in _build.Own(road, from, to))
                    {
                        Stretch(end, start, road, to, from, half, r, main);
                    }
                }
            }

            void Stretch(int end, int start, World.Run road, int to, int from, float half, int r, bool main)
            {
                int n = end - start + 1;
                if (n < 4)
                {
                    return;
                }

                var side = new Vector2[n];
                var way = new float[n];
                SidesAndWays(start, road, to, from, n, side, way);
                for (int s = -1; s <= 1; s += 2)
                {
                    OneSide(road, start, side, s, half, from, to, r, main, n, way);
                }
            }

            void OneSide(
                World.Run road,
                int start,
                Vector2[] side,
                int s,
                float half,
                int from,
                int to,
                int r,
                bool main,
                int n,
                float[] way
            ) => new SideOfTheRoad(this, road, start, side, s, half, from, to, r, main, n, way).Run();

            static void SidesAndWays(int start, Run road, int to, int from, int n, Vector2[] side, float[] way)
            {
                for (int k = 0; k < n; k++)
                {
                    int i = start + k;
                    Vector2 d = (road.P[Mathf.Min(to, i + 1)] - road.P[Mathf.Max(from, i - 1)]).normalized;
                    side[k] = new Vector2(-d.y, d.x);
                    if (k > 0)
                    {
                        way[k] = way[k - 1] + Vector2.Distance(road.P[i], road.P[i - 1]);
                    }
                }
            }

            void Finish()
            {
                if (_root.childCount == 0)
                {
                    Object.DestroyImmediate(_root.gameObject);
                }

                Debug.Log(
                    $"IDUKKI_ROADSIDE {_build.SceneName}: {_walls:0} m of walls, {_stones} guard stones, {_slabs:0} m of covered drain"
                );
            }
        }
    }
}
