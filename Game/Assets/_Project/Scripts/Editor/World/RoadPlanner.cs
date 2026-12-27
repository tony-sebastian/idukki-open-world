using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Import step: the course and height of every road and waterway, and the junctions and crossings where they meet. The order of the
    /// height rules matters and is explained in the project skill ("Roads are engineered"); the rules themselves are in <see cref="RoadNetwork"/>.
    /// </summary>
    public static class RoadPlanner
    {
        const int SmoothWindow = 15, SmoothPasses = 2;
        const float DiscLift = 0.012f;                      // a round patch lies this far over the strips under it

        public static void Plan(WorldBuild build)
        {
            foreach (Way way in build.Data.roads)
            {
                Run road = RoadNetwork.Resample(way, build.Ground);
                RoadNetwork.Smooth(road, SmoothWindow, SmoothPasses);
                build.Roads.Add(road);
            }
            foreach (Way way in build.Data.waterways)
            {
                Run water = RoadNetwork.Resample(way, build.Ground);
                RoadNetwork.MakeFlowDownhill(water);
                build.Waters.Add(water);
            }

            RoadNetwork.LimitGrades(build.Roads);

            // Where a road passes over water it becomes a bridge: the deck is lifted clear of the water, no ground is built under it, and
            // a deck, parapets, abutments and piers are added. Decks are raised before and after junction pinning, which can pull them down.
            build.Crossings = RoadNetwork.FindCrossings(build.Roads, build.Waters, w => WorldBuild.BedHalf(w) + WorldBuild.BankReach(w));
            RoadNetwork.RaiseDecks(build.Roads, build.Crossings);
            build.Junctions = RoadNetwork.JoinAtJunctions(build.Roads);
            RoadNetwork.RaiseDecks(build.Roads, build.Crossings);

            RoadNetwork.ConformOverlaps(build.Roads, build.Crossings);     // road surfaces that overlap on the map are one surface: the lesser road meets the greater flush
            RoadNetwork.LevelEndsOnTheRoadTheyJoin(build.Roads);           // a side road leaves the main road from its edge, not from its middle
            RoadNetwork.CloseSteps(build.Roads, build.Junctions);          // a raised approach must not leave a step where it meets the next road
            build.OverWater = RoadNetwork.OverWater(build.Roads, build.Crossings);

            BuildJunctions(build);
        }

        /// <summary>
        /// Junctions: each one surface through the cut-back ends of its roads. From here on a junction's ground is shaped from that
        /// surface, and the road samples inside it belong to the junction, not to the road.
        /// </summary>
        static void BuildJunctions(WorldBuild build)
        {
            build.Patches = RoadNetwork.BuildJunctions(build.Roads, build.Junctions, build.OverWater, 0f, out build.InJunction);
            foreach (JunctionPatch patch in build.Patches)
            {
                build.PatchOf[patch.Members[0]] = patch;
                for (int m = 1; m < patch.Members.Count; m++) build.Absorbed.Add(patch.Members[m]);
            }
            for (int j = 0; j < build.Junctions.Count; j++)
            {
                if (build.PatchOf.ContainsKey(j) || build.Absorbed.Contains(j)) continue;
                build.DiscOf[j] = RoadNetwork.Disc(build.Junctions[j], build.Roads, DiscLift);
            }
        }
    }
}
