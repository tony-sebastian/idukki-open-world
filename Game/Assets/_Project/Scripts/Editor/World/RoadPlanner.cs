using System.Collections.Generic;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Import step: the course and height of every road and waterway, and the junctions and crossings where they meet. The order of the
    /// height rules matters and is explained in the project skill ("Roads are engineered"); the rules themselves are in <see cref="RoadNetwork"/>.
    /// </summary>
    public static class RoadPlanner
    {
        const float DiscLift = 0.012f; // a round patch lies this far over the strips under it

        /// <summary>The heights of all roads and waters of the world together, and where they cross and meet. The runs already follow the ground.</summary>
        public static void Heights(List<Run> roads, List<Run> waters, out List<Crossing> crossings, out List<Junction> junctions)
        {
            RoadNetwork.LimitGrades(roads);

            // Where a road passes over water it becomes a bridge: the deck is lifted clear of the water, no ground is built under it, and
            // a deck, parapets, abutments and piers are added. Decks are raised before and after junction pinning, which can pull them down.
            crossings = RoadNetwork.FindCrossings(roads, waters, (w, i) => WorldBuild.BedHalf(w, i) + WorldBuild.BankReach(w));
            RoadNetwork.RaiseDecks(roads, crossings);
            junctions = RoadNetwork.JoinAtJunctions(roads);
            RoadNetwork.RaiseDecks(roads, crossings);

            RoadNetwork.ConformOverlaps(roads, crossings); // road surfaces that overlap on the map are one surface: the lesser road meets the greater flush
            RoadNetwork.LevelEndsOnTheRoadTheyJoin(roads); // a side road leaves the main road from its edge, not from its middle
            RoadNetwork.CloseSteps(roads, junctions); // a raised approach must not leave a step where it meets the next road
            for (int again = 0; again < 2; again++) // closing one step can open another beside it, where a town's roads run close together
            {
                RoadNetwork.ConformOverlaps(roads, crossings);
                RoadNetwork.CloseSteps(roads, junctions);
            }
            RoadNetwork.Grade(roads, crossings, 50); // the kinks all of this has left are rolled out, over the whole network at once
            RoadNetwork.ConformOverlaps(roads, crossings);
            RoadNetwork.Grade(roads, crossings, 16);
            RoadNetwork.Grade(roads, crossings, 60, 0.07f);
            RoadNetwork.CloseSteps(roads, junctions); // and where a steep lane meets a road, a longer crest
        }

        /// <summary>What a tile works out for itself once it has its stretches of road: which samples are on bridges, and the surface of each
        /// junction.</summary>
        public static void Surfaces(WorldBuild build)
        {
            build.OverWater = RoadNetwork.OverWater(build.Roads, build.Crossings);
            BuildJunctions(build);
        }

        /// <summary>
        /// Junctions: each one surface through the cut-back ends of its roads. From here on a junction's ground is shaped from that
        /// surface, and the road samples inside it belong to the junction, not to the road.
        /// </summary>
        static void BuildJunctions(WorldBuild build)
        {
            build.Patches = JunctionBuilder.Build(build.Roads, build.Junctions, build.OverWater, out var inJunction);
            build.InJunction = inJunction;
            foreach (JunctionPatch patch in build.Patches)
            {
                build.PatchOf[patch.Members[0]] = patch;
                for (int m = 1; m < patch.Members.Count; m++)
                {
                    build.Absorbed.Add(patch.Members[m]);
                }
            }
            for (int j = 0; j < build.Junctions.Count; j++)
            {
                if (build.PatchOf.ContainsKey(j) || build.Absorbed.Contains(j))
                {
                    continue;
                }

                build.DiscOf[j] = RoadNetwork.Disc(build.Junctions[j], build.Roads, DiscLift);
            }
        }
    }
}
