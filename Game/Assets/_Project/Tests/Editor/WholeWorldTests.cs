using System.Collections.Generic;
using System.Linq;
using Idukki.Editor.World;
using Idukki.Planning;
using NUnit.Framework;
using OpenWorld.People;
using OpenWorld.World;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Idukki.Tests
{
    /// <summary>What must hold for the world as a whole, which no single square can show: rivers, roads from place to place, and squares that meet without a
    /// seam.</summary>
    public sealed class WholeWorldTests
    {
        /// <summary>The places of the small map (docs/briefs/small-map.md).</summary>
        static readonly string[] Wanted = { "Kunnimanikkavu", "Elathottam", "Vadakkumala", "Shankhuppuzha Bridge", "Vadakkumala Bridge" };

        [Test]
        public void EveryPlaceHeAskedForIsReachedByRoadFromWhereTheGameStarts()
        {
            EditorSceneManager.OpenScene(WorldImporter.MainScene);
            var roads = Object.FindAnyObjectByType<RoadGraph>();
            roads.Read();
            Vector3 start = GameObject.Find("Road Start").transform.position;
            var way = new List<Vector3>();
            string lost = "";
            string list = "";
            WorldPlace[] places = Object.FindObjectsByType<WorldPlace>();
            foreach (string name in Wanted)
            {
                WorldPlace place = places.FirstOrDefault(p => p.DisplayName == name);
                if (!place)
                {
                    lost += $" {name} is not on the map;";
                    continue;
                }
                if (!Route.Find(roads, start, place.transform.position, way))
                {
                    lost += $" no way by road to {name};";
                }
                else
                {
                    list += $" {name} {Route.Length(way) / 1000f:0.0} km,";
                }
            }
            Debug.Log("IDUKKI_WAYS" + list);
            Assert.IsEmpty(lost);
        }

        /// <summary>Who walks up and down all day does it beside the road: a jeep of the police never got past one who did it in the lane (P-0119).</summary>
        [Test]
        public void NobodyHasHisBeatInTheLane()
        {
            WorldScenes.OpenStart();
            Vector3 start = GameObject.Find("Road Start").transform.position;
            WorldScenes.Around(start, 400f);
            var roads = Object.FindAnyObjectByType<RoadGraph>();
            roads.Read();
            var near = new List<int>();
            var next = new List<int>();
            var wrong = new List<string>();
            int walkers = 0;
            foreach (Person one in Object.FindObjectsByType<Person>().Where(p => p.Walks))
            {
                walkers++;
                for (float way = 0f; way <= 1f; way += 0.1f)
                {
                    Vector3 at = Vector3.Lerp(one.transform.position, one.BeatEnd, way);
                    near.Clear();
                    roads.Around(at, 25f, near);
                    float into = near.Select(i => FromTheEdge(roads, i, at, next)).DefaultIfEmpty(0f).Max();
                    if (into > 0.6f)
                    {
                        wrong.Add($"{one.name} {into:0.0} m into the road at {at:0}");
                        break;
                    }
                }
            }

            Assert.Greater(walkers, 0, "somebody walks there");
            Assert.IsEmpty(string.Join("; ", wrong));
        }

        // How far inside the road that begins at a point of the net somebody stands; less than nothing is beside it.
        static float FromTheEdge(RoadGraph roads, int i, Vector3 at, List<int> next)
        {
            next.Clear();
            roads.Next(i, next);
            Vector3 a = Flat(roads.Point(i));
            float off = next.Select(j => Flat(roads.Point(j)) - a)
                .Select(along => (Flat(at) - a - along * Mathf.Clamp01(Vector3.Dot(Flat(at) - a, along) / along.sqrMagnitude)).magnitude)
                .DefaultIfEmpty(float.MaxValue)
                .Min();
            return roads.HalfWidth(i) - off;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        [Test]
        public void SquaresMeetWithoutASeam()
        {
            WorldScenes.OpenStart();
            var world = Object.FindAnyObjectByType<WorldStreamer>();
            Vector3 start = GameObject.Find("Road Start").transform.position;
            float size = world.Size;
            int x = Mathf.FloorToInt((start.x - world.Corner.x) / size);
            int z = Mathf.FloorToInt((start.z - world.Corner.y) / size);
            WorldScenes.Around(new Vector3(world.Corner.x + (x + 0.5f) * size, 0f, world.Corner.y + (z + 0.5f) * size), size * 0.6f);
            WorldTile[] tiles = WorldTile.Loaded.Count > 0 ? WorldTile.Loaded.ToArray() : Object.FindObjectsByType<WorldTile>();
            Assert.GreaterOrEqual(tiles.Length, 4, "neighbours");
            Physics.SyncTransforms();
            float worst = 0f;
            int crossings = 0;
            int holes = 0;
            string where = "";
            string hole = "";
            foreach (WorldTile a in tiles)
            {
                foreach (WorldTile b in tiles)
                {
                    LookAlongASeam(b, a, size, ref worst, ref where, ref crossings, ref holes, ref hole);
                }
            }

            Debug.Log($"IDUKKI_SEAMS worst step {worst:0.000} m, {where}; {crossings} roads cross, {holes} holes {hole}");
            Assert.Less(worst, 0.05f, "a step in the ground between " + where);
            Assert.Greater(crossings, 3, "roads that cross a seam");
            Assert.AreEqual(0, holes, "a gap in the tarmac at a seam, at " + hole);
        }

        static void LookAlongASeam(
            WorldTile b,
            WorldTile a,
            float size,
            ref float worst,
            ref string where,
            ref int crossings,
            ref int holes,
            ref string hole
        )
        {
            bool east = b.X == a.X + 1 && b.Z == a.Z;
            bool north = b.X == a.X && b.Z == a.Z + 1;
            if (!east && !north)
            {
                return;
            }

            Terrain ta = a.GetComponentInChildren<Terrain>();
            Terrain tb = b.GetComponentInChildren<Terrain>();
            GroundMeets(b, a, size, ref worst, ref where, east, ta, tb);
            // Where a road crosses the seam there is tarmac on both sides of it and between them.
            Vector3[] pa = Near(a, b, east),
                pb = Near(b, b, east);
            foreach (Vector3 p in pa)
            {
                if (pb.Length == 0)
                {
                    break;
                }

                Vector3 q = pb.OrderBy(r => (r - p).sqrMagnitude).First();
                if ((q - p).magnitude > 2.6f)
                {
                    continue;
                }

                crossings++;
                for (float t = 0f; t <= 1f; t += 0.25f)
                {
                    Vector3 on = Vector3.Lerp(p, q, t);
                    if (
                        !Physics
                            .RaycastAll(on + Vector3.up * 2f, Vector3.down, 4f)
                            .Any(h => h.collider.transform.parent && !(h.collider is TerrainCollider) && Mathf.Abs(h.point.y - on.y) < 0.3f)
                    )
                    {
                        holes++;
                        hole = on.ToString();
                    }
                }
            }
        }

        static void GroundMeets(WorldTile b, WorldTile a, float size, ref float worst, ref string where, bool east, Terrain ta, Terrain tb)
        {
            for (float s = 1f; s < size; s += 2f)
            {
                var p = east ? new Vector3(b.Corner.x, 0f, a.Corner.y + s) : new Vector3(a.Corner.x + s, 0f, b.Corner.y);
                float gap = Mathf.Abs(ta.SampleHeight(p) + ta.transform.position.y - tb.SampleHeight(p) - tb.transform.position.y);
                if (gap > worst)
                {
                    worst = gap;
                    where = $"{a.name} and {b.name} at {p}";
                }
            }
        }

        static Vector3[] Near(WorldTile tile, WorldTile beyond, bool east) =>
            tile.GetComponentInChildren<RoadSamples>()
                .Points.Where(p => Mathf.Abs(east ? p.x - beyond.Corner.x : p.z - beyond.Corner.y) < 2.6f)
                .ToArray();
    }

    /// <summary>What is checked on the plan of the whole district. On its own, and last by its name: the plan takes two gigabytes, which must not be there
    /// while nine squares of the world are open.</summary>
    public sealed class WorldZPlanTests
    {
        [Test]
        public void EveryRiverRunsDownhillFromEndToEndAndRoadsKeepAboveTheLakes()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            UnityEditor.EditorUtility.UnloadUnusedAssetsImmediate();
            System.GC.Collect();
            var plan = new WorldPlan(WorldRegion.Load(WorldImporter.Region), RoadSigns.Lettering());
            int rises = 0;
            string where = "";
            foreach (Run water in plan.Waters)
            {
                for (int i = 1; i < water.Count; i++)
                {
                    if (water.H[i] > water.H[i - 1] + 0.002f)
                    {
                        rises++;
                        where = $"{water.Way.name} at {water.P[i]}";
                    }
                }
            }

            Assert.AreEqual(0, rises, "water flows uphill, for instance " + where);
            int drowned = 0;
            foreach (Run road in plan.Roads)
            {
                for (int i = 0; i < road.Count; i++)
                {
                    if (
                        plan.Region.Lakes.Inside(road.P[i].x, road.P[i].y) > 0
                        && road.H[i] < plan.Region.Lakes.Level(road.P[i].x, road.P[i].y) + 0.3f
                    )
                    {
                        drowned++;
                        where = $"{road.Way.name} at {road.P[i]}";
                    }
                }
            }

            Assert.AreEqual(0, drowned, "road points under water, for instance " + where);
        }
    }
}
