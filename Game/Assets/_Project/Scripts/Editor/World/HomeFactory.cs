using System;
using System.Collections.Generic;
using Idukki.World;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Houses the player can own: finds a level plot beside a road for each, and builds the house on it from the Blender model
    /// (Tools/blender/make_home.py), every one in colours of its own. The plot is the house, its veranda and its walled yard.
    /// </summary>
    public static partial class HomeFactory
    {
        const string Dir = "Assets/_Project/Art/Buildings/Home/";

        // The plot in the model's own space: the house stands at the origin, the gateway is this far in front, and the walls run this far out.
        public const float Gate = 12.2f;
        public const float HalfWidth = 8f;
        public const float Back = 4.5f;
        public const float BesideRoad = 1.6f;

        /// <summary>A house to place: near which spot, how far from it, its price in rupees (0: his own) and its colours.</summary>
        public readonly struct Wanted
        {
            public readonly string Name;
            public readonly Vector2 Near;
            public readonly float From;
            public readonly float To;
            public readonly int Price;
            public readonly Color Paint;
            public readonly Color Band;

            public Wanted(string name, Vector2 near, float from, float to, int price, Color paint, Color band)
            {
                Name = name;
                Near = near;
                From = from;
                To = to;
                Price = price;
                Paint = paint;
                Band = band;
            }
        }

        /// <summary>The houses of a region: his own by the hamlet, and those for sale beside places the map names.</summary>
        public static List<Wanted> ForRegion(WorldBuild build)
        {
            var all = new List<Wanted>();
            WorldPlan plan = build.Plan;
            Vector2 Village(string name)
            {
                var v = plan.Villages.Find(x => x.name == name);
                return v.name == null ? new Vector2(-9999f, -9999f) : v.at;
            }
            all.AddRange(Listed(plan, plan.Start));
            all.Add(
                new(
                    "House in Elathottam",
                    Village("Elathottam"),
                    30f,
                    900f,
                    450000,
                    new Color(0.92f, 0.47f, 0.36f),
                    new Color(0.98f, 0.93f, 0.80f)
                )
            );
            all.Add(
                new(
                    "House in Vadakkumala",
                    Village("Vadakkumala"),
                    30f,
                    900f,
                    2200000,
                    new Color(0.42f, 0.34f, 0.66f),
                    new Color(0.94f, 0.78f, 0.30f)
                )
            );
            // Only those of this tile, in the window's own metres.
            var here = new List<Wanted>();
            foreach (Wanted w in all)
            {
                if (build.Owns(build.Local(w.Near)))
                {
                    here.Add(new Wanted(w.Name, build.Local(w.Near), w.From, w.To, w.Price, w.Paint, w.Band));
                }
            }

            return here;
        }

        static List<Wanted> Listed(WorldPlan plan, Vector2 hamlet)
        {
            WorldRegion data = plan.Region;
            var wanted = new List<Wanted>
            {
                new("Your house", hamlet, 40f, 420f, 0, new Color(0.30f, 0.82f, 0.76f), new Color(0.46f, 0.08f, 0.12f)),
            };
            foreach (Building b in data.buildings)
            {
                if (b.name != null && b.name.StartsWith("Vyjayanthy", StringComparison.Ordinal))
                {
                    wanted.Add(
                        new(
                            "House by the club",
                            new Vector2(b.pts[0], b.pts[1]),
                            20f,
                            420f,
                            450000,
                            new Color(0.95f, 0.72f, 0.24f),
                            new Color(0.13f, 0.25f, 0.48f)
                        )
                    );
                }
            }

            return wanted;
        }

        /// <summary>
        /// The most level plot for a house: beside a road that is not steep there, away from water and other roads, needing the least earth
        /// moved. Null if the distance asked for has none.
        /// </summary>
        public static BuildingFactory.Site? FindPlot(Wanted wanted, WorldBuild build, List<BuildingFactory.Site> taken) =>
            new PlotSearch(wanted, build, taken).Run();

        /// <summary>Levels the whole plot, not just the ground under the house.</summary>
        public static void StampPlot(HeightField ground, ProximityGrid houses, BuildingFactory.Site site, float near)
        {
            Quaternion turn = Quaternion.Euler(0f, site.Yaw, 0f);
            for (float x = -HalfWidth + 1f; x <= HalfWidth - 1f + 0.01f; x += 3.5f)
            {
                for (float z = -Back + 1f; z <= Gate + 0.01f; z += 3f)
                {
                    Vector3 off = turn * new Vector3(x, 0f, z);
                    var q = new Vector2(site.P.x + off.x, site.P.y + off.z);
                    ground.Stamp(q, site.PadHeight, 3f, 6f);
                    houses.Stamp(q, near);
                }
            }
        }

        public static House Create(BuildingFactory.Site site, Transform parent) => new HomeWork(site, parent).Run();
    }
}
