using System;
using System.Collections.Generic;
using Idukki.Planning;
using UnityEngine;

namespace Idukki.Tests
{
    /// <summary>
    /// A world of two squares that exists nowhere, planned from beginning to end in a test: a hillside, a road along it through a village, a side road up the
    /// hill, and a stream that comes down and passes under the road.
    /// </summary>
    public sealed class SmallWorld
    {
        const float Tile = 512f;
        const int Across = 2;
        const int Margin = 160;
        const int Spacing = 10;

        public WorldPlan Plan { get; }
        public WorldWindow[] Squares { get; } = new WorldWindow[Across];

        public SmallWorld()
        {
            Plan = new WorldPlan(Region(), new HashSet<string> { "Cheruvazhi" });
            for (int x = 0; x < Across; x++)
            {
                Squares[x] = Plan.Window(x, 0);
                GroundShaper.Shape(Squares[x]);
                ShopTrades.Assign(Squares[x]);
            }
        }

        /// <summary>Instead of the engine's noise, which cannot be had without the engine: as smooth, 0 to 1.</summary>
        public static float Waves(float x, float y) =>
            Mathf.Clamp01(
                0.5f + 0.25f * Mathf.Sin(x * 2.1f + 1.3f * Mathf.Sin(y * 1.7f)) + 0.25f * Mathf.Sin(y * 2.3f + 1.1f * Mathf.Sin(x * 1.9f))
            );

        static WorldRegion Region()
        {
            int nx = (int)(Tile * Across + 2 * Margin) / Spacing + 2;
            int nz = (int)(Tile + 2 * Margin) / Spacing + 2;
            var region = new WorldRegion
            {
                region = "nowhere",
                tile = Tile,
                margin = Margin,
                spacing = Spacing,
                tilesX = Across,
                tilesZ = 1,
                nx = nx,
                nz = nz,
                coverNx = nx,
                coverNz = nz,
                minHeight = 600f,
                maxHeight = 800f,
                start = "Cheruvazhi",
                roads = new[]
                {
                    Road(1, "primary", 7f, 1100, t => new Vector2(-40f + t, 190f + 25f * Mathf.Sin(t / 130f))),
                    Road(2, "secondary", 6f, 300, t => new Vector2(
                        360f + 20f * Mathf.Sin(t / 60f),
                        190f + 25f * Mathf.Sin(400f / 130f) + t
                    )),
                },
                waterways = new[] { Road(3, "stream", 3.5f, 560, t => new Vector2(700f + 30f * Mathf.Sin(t / 80f), 530f - t)) },
                buildings = Array.Empty<Building>(),
                dams = Array.Empty<Dam>(),
                places = new[]
                {
                    new Place
                    {
                        id = 1,
                        name = "Cheruvazhi",
                        kind = "village",
                        x = 360f,
                        z = 195f,
                    },
                },
                fields = new[]
                {
                    new Field
                    {
                        name = "A garden",
                        kind = "pepper",
                        x = 850f,
                        z = 380f,
                        halfLong = 40f,
                        halfWide = 25f,
                        turn = 20f,
                    },
                },
            };
            LayTheGround(region);
            return region;
        }

        // A hillside that rises to the north, with open land below and forest above.
        static void LayTheGround(WorldRegion region)
        {
            int nx = region.nx;
            int nz = region.nz;
            var heights = new float[nx * nz];
            var cover = new byte[nx * nz];
            for (int z = 0; z < nz; z++)
            {
                for (int x = 0; x < nx; x++)
                {
                    float north = z * Spacing - Margin;
                    float east = x * Spacing - Margin;
                    heights[z * nx + x] = 40f + 0.12f * north + 6f * Mathf.Sin(east / 170f);
                    cover[z * nx + x] = north > 300f ? LandCoverClass.Trees : (byte)30;
                }
            }

            region.Lay(heights, cover);
        }

        static Way Road(long id, string kind, float width, int metres, Func<float, Vector2> at)
        {
            var points = new List<float>();
            for (int t = 0; t <= metres; t += 10)
            {
                Vector2 p = at(t);
                points.Add(p.x);
                points.Add(p.y);
            }

            return new Way
            {
                id = id,
                name = "",
                cls = kind,
                surface = "asphalt",
                width = width,
                pts = points.ToArray(),
            };
        }
    }
}
