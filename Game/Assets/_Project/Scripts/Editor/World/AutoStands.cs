using System.Collections.Generic;
using Idukki.Planning;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Auto rickshaws: one a few steps up the road from where the player starts, and a stand of three at each of the busiest
    /// junctions, parked nose to tail at the edge of the carriageway on the left, facing the junction, as they wait in any Kerala town.
    /// </summary>
    public sealed class AutoStands
    {
        const int Stands = 2;
        const int PerStand = 3; // in each tile
        const float FromStart = 14f; // so the first thing a player can do is walk over and take it
        const float Spacing = 3.5f; // nose to nose along a stand
        const float FarFromStart = 120f;
        const float FarApart = 300f;
        const float RideHeight = 0.47f;

        /// <summary>A place on a road and the way the road runs there.</summary>
        struct Spot
        {
            public Vector2 P;
            public Vector2 Direction;
            public float Height;
        }

        readonly WorldBuild _build;
        readonly GameObject _prefab;
        int _parked;

        AutoStands(WorldBuild build)
        {
            _build = build;
            _prefab = AssetDatabase.LoadAssetAtPath<GameObject>(WorldBuild.Gen + "/Vehicles/PF_Vehicle_Auto_A.prefab");
        }

        public static void Create(WorldBuild build, Vector3? startAt, Vector3 startDirection)
        {
            var stands = new AutoStands(build);
            Transform root = new GameObject("Auto Stands").transform;
            Vector3 start = startAt ?? new Vector3(-9999f, 0f, -9999f);
            var from = new Vector2(start.x, start.z);
            if (startAt.HasValue)
            {
                stands.ParkOneByTheStart(root, from, new Vector2(startDirection.x, startDirection.z));
            }

            int made = stands.MakeStands(root, from);
            Debug.Log($"IDUKKI_AUTOS {stands._parked} parked, {made} stands");
        }

        void ParkOneByTheStart(Transform root, Vector2 start, Vector2 ahead)
        {
            (Run road, int index) = NearestRoad(start, 6f);
            if (road == null)
            {
                return;
            }

            int step = Vector2.Dot(road.P[index + 1] - road.P[index], ahead) >= 0f ? 1 : -1;
            if (Along(road, index, step, FromStart, out Spot spot))
            {
                Park(root, "Auto (start)", spot, spot.Direction, road.Way.width);
            }
        }

        /// <summary>Widest junctions first, well apart, away from the start.</summary>
        int MakeStands(Transform root, Vector2 start)
        {
            var chosen = new List<Vector2>();
            var order = new List<Junction>(_build.Junctions);
            // First the junction in the middle of every named village of the square, then the widest ones.
            var middles = new List<Junction>();
            foreach (var village in _build.Plan.Villages)
            {
                Junction? best = null;
                float near = 220f;
                foreach (Junction j in _build.Junctions)
                {
                    if (j.Width >= 4.5f && Vector2.Distance(j.P, _build.Local(village.at)) is var d && d < near)
                    {
                        near = d;
                        best = j;
                    }
                }

                if (best.HasValue && !middles.Contains(best.Value))
                {
                    middles.Add(best.Value);
                }
            }
            order.Sort((a, b) => middles.Contains(a) != middles.Contains(b) ? (middles.Contains(a) ? -1 : 1) : b.Width.CompareTo(a.Width));
            foreach (Junction junction in order)
            {
                if (chosen.Count >= Stands + Mathf.Max(0, middles.Count - 1))
                {
                    break;
                }

                if (
                    Vector2.Distance(junction.P, start) < FarFromStart
                    || !_build.Core.Overlaps(new Rect(junction.P - Vector2.one * 30f, Vector2.one * 60f))
                    || !_build.Owns(junction.P - Vector2.one * 30f)
                    || !_build.Owns(junction.P + Vector2.one * 30f)
                )
                {
                    continue;
                }

                if (junction.Width < 4.5f)
                {
                    continue;
                }

                if (chosen.Exists(other => Vector2.Distance(other, junction.P) < FarApart))
                {
                    continue;
                }

                if (MakeStand(root, junction, "Stand " + (chosen.Count + 1)))
                {
                    chosen.Add(junction.P);
                }
            }
            return chosen.Count;
        }

        /// <summary>A stand on whichever side of the junction has room for it. False if neither has.</summary>
        bool MakeStand(Transform root, Junction junction, string name)
        {
            (Run road, int index) = NearestRoad(junction.P, junction.Width * 0.9f);
            if (road == null)
            {
                return false;
            }

            foreach (int step in new[] { 1, -1 })
            {
                var spots = new List<Spot>();
                for (int k = 0; k < PerStand; k++)
                {
                    if (Along(road, index, step, junction.Width * 0.6f + 6f + k * Spacing, out Spot spot))
                    {
                        spots.Add(spot);
                    }
                }

                if (spots.Count < PerStand || spots.Exists(spot => InAnotherJunction(spot.P, junction)))
                {
                    continue;
                }

                Transform stand = new GameObject(name).transform;
                stand.SetParent(root, false);
                stand.position = new Vector3(junction.P.x, junction.H, junction.P.y);
                for (int k = 0; k < PerStand; k++)
                {
                    Park(stand, "Auto " + (k + 1), spots[k], -spots[k].Direction, road.Way.width);
                }

                return true;
            }
            return false;
        }

        bool InAnotherJunction(Vector2 p, Junction own) =>
            _build.Junctions.Exists(other => !other.P.Equals(own.P) && Vector2.Distance(other.P, p) < other.Width + 3f);

        void Park(Transform parent, string name, Spot spot, Vector2 heading, float roadWidth)
        {
            Vector2 kerb = new Vector2(-heading.y, heading.x) * Mathf.Max(0.9f, roadWidth * 0.5f - 0.85f); // to the left of the way it faces
            var auto = (GameObject)PrefabUtility.InstantiatePrefab(_prefab);
            auto.name = name;
            auto.transform.SetParent(parent, true);
            var position = new Vector3(spot.P.x + kerb.x, spot.Height + RideHeight, spot.P.y + kerb.y);
            auto.transform.SetPositionAndRotation(position, Quaternion.LookRotation(new Vector3(heading.x, 0f, heading.y), Vector3.up));
            _parked++;
        }

        /// <summary>The spot a given distance along a road from one of its points, if the road runs that far on open ground.</summary>
        static bool Along(Run road, int from, int step, float metres, out Spot spot)
        {
            spot = default;
            float left = metres;
            for (int i = from; i + step >= 1 && i + step < road.Count - 1; i += step)
            {
                Vector2 a = road.P[i];
                Vector2 b = road.P[i + step];
                float length = Vector2.Distance(a, b);
                if (length < left)
                {
                    left -= length;
                    continue;
                }
                float t = left / length;
                spot = new Spot
                {
                    P = Vector2.Lerp(a, b, t),
                    Height = Mathf.Lerp(road.H[i], road.H[i + step], t),
                    Direction = (b - a).normalized,
                };
                return road.Inside[i] && road.Inside[i + step];
            }
            return false;
        }

        /// <summary>The road by a point that an auto can wait on, preferring wide ones, and the index of its nearest sample.</summary>
        (Run road, int index) NearestRoad(Vector2 p, float within)
        {
            Run best = null;
            int at = -1;
            float bestScore = float.MaxValue;
            foreach (Run road in _build.Roads)
            {
                if (road.Way.bridge || road.Way.width < 4.5f)
                {
                    continue;
                }

                for (int i = 2; i < road.Count - 2; i++)
                {
                    float distance = Vector2.Distance(road.P[i], p);
                    if (distance > within)
                    {
                        continue;
                    }

                    float score = distance - road.Way.width * 3f;
                    if (score >= bestScore)
                    {
                        continue;
                    }

                    bestScore = score;
                    best = road;
                    at = i;
                }
            }
            return (best, at);
        }
    }
}
