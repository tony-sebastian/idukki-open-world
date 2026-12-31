using System;
using System.Collections.Generic;
using Idukki.World;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Draws the minimap's picture from the same data the world is built from, so the map can never disagree with the ground:
    /// land shaded by its relief and tinted by land cover, then water, roads and buildings on top. North is up; the picture covers
    /// the playable area exactly.
    /// </summary>
    public static partial class MapBaker
    {
        static readonly Color Forest = Rgb(40, 56, 46);
        static readonly Color Open = Rgb(62, 76, 56);
        static readonly Color Crop = Rgb(70, 78, 56);
        static readonly Color Built = Rgb(78, 78, 72);
        static readonly Color Water = Rgb(70, 124, 160);
        static readonly Color RoadEdge = Rgb(26, 30, 27);
        static readonly Color Road = Rgb(184, 180, 166);
        static readonly Color House = Rgb(158, 150, 134);
        static readonly Color Trail = new Color(0.55f, 0.24f, 0.10f);

        static Color Rgb(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f, 1f);

        /// <summary>The finely drawn piece of map of one square, two metres to the pixel, for the small map.</summary>
        public static Texture2D Bake(WorldBuild build, Func<Run, float> waterHalfWidth)
        {
            Rect core = build.Core;
            int size = 1024;
            HeightField hf = build.Ground;
            return Draw(
                $"{WorldBuild.Gen}/Tiles/T_Map_{build.SceneName}.png",
                size,
                size,
                core,
                p => build.CoverAt(p),
                hf.Sample,
                4f,
                build.Roads,
                build.Waters,
                build.Sites,
                waterHalfWidth,
                2.6f,
                build.Shift
            );
        }

        /// <summary>The whole world on one sheet, about seven metres to the pixel, for the large map (powers of two, or it could not be compressed with its
        /// smaller copies).</summary>
        public static Texture2D BakeWorld(WorldPlan plan, Func<Run, float> waterHalfWidth)
        {
            WorldRegion r = plan.Region;
            return Draw(
                WorldBuild.Gen + "/Map/T_Map.png",
                4096,
                4096,
                new Rect(0f, 0f, r.SizeX, r.SizeZ),
                p => r.Cover(p.x, p.y),
                p => r.Smooth(p.x, p.y),
                14f,
                plan.Roads,
                plan.Waters,
                new List<BuildingFactory.Site>(),
                waterHalfWidth,
                5f,
                Vector2.zero
            );
        }

        static Texture2D Draw(
            string path,
            int w,
            int h,
            Rect area,
            Func<Vector2, byte> cover,
            Func<Vector2, float> height,
            float slopeOver,
            List<Run> roads,
            List<Run> waters,
            List<BuildingFactory.Site> sites,
            Func<Run, float> waterHalfWidth,
            float thinnest,
            Vector2 shift
        ) => new Drawing(path, w, h, area, cover, height, slopeOver, roads, waters, sites, waterHalfWidth, thinnest, shift).Run();

        /// <summary>
        /// The names for the large map: places first, then the longest road and river of each name, written at its middle. Weight is the zoom (pixels to
        /// the metre) from which a name is worth showing.
        /// </summary>
        public static MapNames.Entry[] Names(WorldPlan plan) => new NamesOnTheMap(plan).Run();

        // A line of the given half-width in metres, with edges softened over one pixel.
        static void Stroke(Color[] px, int w, int h, float mx, float mz, List<Vector2> pts, float half, Color colour)
        {
            float soft = Mathf.Max(mx, mz);
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                Vector2 a = pts[i];
                Vector2 b = pts[i + 1];
                Vector2 ab = b - a;
                float len2 = Mathf.Max(ab.sqrMagnitude, 1e-6f);
                float reach = half + soft;
                int x0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, b.x) - reach) / mx));
                int x1 = Mathf.Min(w - 1, Mathf.CeilToInt((Mathf.Max(a.x, b.x) + reach) / mx));
                int y0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.y, b.y) - reach) / mz));
                int y1 = Mathf.Min(h - 1, Mathf.CeilToInt((Mathf.Max(a.y, b.y) + reach) / mz));
                for (int y = y0; y <= y1; y++)
                {
                    for (int x = x0; x <= x1; x++)
                    {
                        var p = new Vector2((x + 0.5f) * mx, (y + 0.5f) * mz);
                        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
                        float d = (p - (a + ab * t)).magnitude;
                        float cover = Mathf.Clamp01((half - d) / soft + 0.5f);
                        if (cover <= 0f)
                        {
                            continue;
                        }

                        int k = y * w + x;
                        px[k] = Color.Lerp(px[k], colour, Mathf.Max(cover, 0f));
                    }
                }
            }
        }

        static void Box(
            Color[] px,
            int w,
            int h,
            float mx,
            float mz,
            Vector2 centre,
            float halfWidth,
            float halfDepth,
            float yawDegrees,
            Color colour
        )
        {
            float a = yawDegrees * Mathf.Deg2Rad;
            float s = Mathf.Sin(a);
            float c = Mathf.Cos(a);
            float reach = Mathf.Sqrt(halfWidth * halfWidth + halfDepth * halfDepth) + mx;
            int x0 = Mathf.Max(0, Mathf.FloorToInt((centre.x - reach) / mx));
            int x1 = Mathf.Min(w - 1, Mathf.CeilToInt((centre.x + reach) / mx));
            int y0 = Mathf.Max(0, Mathf.FloorToInt((centre.y - reach) / mz));
            int y1 = Mathf.Min(h - 1, Mathf.CeilToInt((centre.y + reach) / mz));
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    Vector2 d = new Vector2((x + 0.5f) * mx, (y + 0.5f) * mz) - centre;
                    float across = d.x * c - d.y * s;
                    float along = d.x * s + d.y * c; // into the building's own axes
                    if (Mathf.Abs(across) <= halfWidth && Mathf.Abs(along) <= halfDepth)
                    {
                        px[y * w + x] = colour;
                    }
                }
            }
        }
    }
}
