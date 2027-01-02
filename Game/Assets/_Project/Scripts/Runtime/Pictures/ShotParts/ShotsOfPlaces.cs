using System;
using System.Collections;
using System.Collections.Generic;
using OpenWorld.Cameras;
using OpenWorld.World;
using UnityEngine;
using UnityEngine.Profiling;
using Object = UnityEngine.Object;

namespace Idukki.Pictures
{
    /// <summary>Other places of the world, which have to be loaded first: how long that takes and what it costs is written to the log.</summary>
    static class ShotsOfPlaces
    {
        static readonly string[] Names = { "Kunnimanikkavu", "Elathottam", "Mazhavilchattam", "Kattumadam" };

        public static IEnumerator Take(Shots shots, RoundOfTheGame round)
        {
            if (!WorldStreamer.Instance || !RoadGraph.Instance || !round.Drives)
            {
                yield break;
            }

            foreach (string name in Names)
            {
                WorldPlace place = Array.Find(Object.FindObjectsByType<WorldPlace>(), w => w.DisplayName == name);
                int at = place ? Route.Nearest(RoadGraph.Instance, place.transform.position) : -1;
                if (at >= 0)
                {
                    yield return Go(shots, round, name, at);
                }
            }
        }

        static IEnumerator Go(Shots shots, RoundOfTheGame round, string name, int at)
        {
            RoadGraph road = RoadGraph.Instance;
            Vector3 here = road.Point(at);
            var next = new List<int>();
            road.Next(at, next);
            Vector3 way = next.Count > 0 ? road.Point(next[0]) - here : Vector3.forward;
            way.y = 0f;

            float asked = Time.realtimeSinceStartup;
            round.He.Vehicle.Teleport(here + Vector3.up * 0.8f, Quaternion.LookRotation(way));
            yield return null;
            yield return null;
            while (!WorldStreamer.Instance.Ready)
            {
                yield return null;
            }

            float ready = Time.realtimeSinceStartup - asked;

            round.Road.SetView(FollowCamera.View.Chase);
            yield return shots.Take("place_" + name.ToLowerInvariant(), Shots.Settled);
            long megabytes = Profiler.GetTotalAllocatedMemoryLong() / 1048576;
            Debug.Log($"IDUKKI_STREAM {name}: ground there after {ready:0.0} s, {WorldTile.Loaded.Count} squares loaded, {megabytes} MB");
        }
    }
}
