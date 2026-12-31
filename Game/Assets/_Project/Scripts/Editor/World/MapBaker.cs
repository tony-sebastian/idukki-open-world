using System;
using System.Collections.Generic;
using System.IO;
using Idukki.World;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Draws the minimap's picture from the same data the world is built from, so the map can never disagree with the ground:
    /// land shaded by its relief and tinted by land cover, then water, roads and buildings on top. North is up; the picture covers
    /// the playable area exactly.
    /// </summary>
    public static class MapBaker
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
        )
        {
            float mx = area.width / w;
            float mz = area.height / h;
            var px = new Color[w * h];
            Vector3 light = new Vector3(-1f, 1.3f, 1f).normalized; // sun from the north-west, as on printed maps

            // Ground: land cover for colour, slope towards the light for relief.
            Strips.Rows(h, y =>
            {
                for (int x = 0; x < w; x++)
                {
                    var p = new Vector2(area.x + (x + 0.5f) * mx, area.y + (y + 0.5f) * mz);
                    byte cls = cover(p);
                    Color c =
                        cls == 10 ? Forest
                        : cls == 40 ? Crop
                        : cls == 50 ? Built
                        : cls == 80 ? Water
                        : Open;
                    float dx = (height(p + new Vector2(slopeOver, 0f)) - height(p - new Vector2(slopeOver, 0f))) / (2f * slopeOver);
                    float dz = (height(p + new Vector2(0f, slopeOver)) - height(p - new Vector2(0f, slopeOver))) / (2f * slopeOver);
                    float lit = Vector3.Dot(new Vector3(-dx, 1f, -dz).normalized, light);
                    float flat = light.y;
                    c *= Mathf.Clamp(1f + (lit - flat) * 1.1f, 0.62f, 1.45f);
                    c.a = 1f;
                    px[y * w + x] = c;
                }
            });

            // Water under roads, roads under buildings. Thin things are widened to stay readable when the map is zoomed out.
            List<Vector2> At(Run r)
            {
                if (area.x == 0f && area.y == 0f)
                {
                    return r.P;
                }

                var moved = new List<Vector2>(r.Count);
                foreach (Vector2 p in r.P)
                {
                    moved.Add(p - area.min);
                }

                return moved;
            }
            foreach (Run r in waters)
            {
                if (r.Way.cls == "river" || thinnest < 4f)
                {
                    Stroke(px, w, h, mx, mz, At(r), Mathf.Max(waterHalfWidth(r), thinnest), Water);
                }
            }

            float Half(Run r) =>
                Mathf.Max(r.Way.width * 0.5f, thinnest)
                * (
                    thinnest > 4f
                        ? r.Way.width >= 6f
                            ? 2.4f
                            : r.Way.width >= 5f
                                ? 1.6f
                                : 0.8f
                        : 1f
                ); // on the large sheet the main roads stand out
            foreach (Run r in roads)
            {
                Stroke(px, w, h, mx, mz, At(r), Half(r) + thinnest * 0.6f, RoadEdge);
            }

            foreach (Run r in roads)
            {
                Stroke(px, w, h, mx, mz, At(r), Half(r), Road);
            }

            if (OffRoadTrail.Laid.Length > 1)
            {
                var trail = new List<Vector2>();
                for (int i = 0; i < OffRoadTrail.Laid.Length; i += 8)
                {
                    trail.Add(OffRoadTrail.Laid[i] - shift - area.min);
                }

                for (int i = 0; i + 4 < trail.Count; i += 6)
                {
                    Stroke(px, w, h, mx, mz, trail.GetRange(i, 5), Mathf.Max(1.6f, thinnest * 0.7f), Trail);
                }
            } // the off-road track, in dashes
            foreach (BuildingFactory.Site s in sites)
            {
                Box(px, w, h, mx, mz, s.P - area.min, Mathf.Max(s.Width, 5f) * 0.5f, Mathf.Max(s.Depth, 5f) * 0.5f, s.Yaw, House);
            }

            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.SetPixels(px);
            tex.Apply();
            string folder = Path.GetDirectoryName(path).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(folder))
            {
                AssetDatabase.CreateFolder(Path.GetDirectoryName(folder).Replace('\\', '/'), Path.GetFileName(folder));
            }

            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Trilinear;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.SaveAndReimport();
            var map = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!UnityEngine.Experimental.Rendering.GraphicsFormatUtility.IsCompressedFormat(map.graphicsFormat))
            {
                Debug.LogWarning("IDUKKI_WARN minimap picture is not compressed: " + map.graphicsFormat);
            }

            return map;
        }

        /// <summary>
        /// The names for the large map: places first, then the longest road and river of each name, written at its middle. Weight is the zoom (pixels to
        /// the metre) from which a name is worth showing.
        /// </summary>
        public static MapNames.Entry[] Names(WorldPlan plan)
        {
            var names = new List<MapNames.Entry>();
            Vector2 Scene(Vector2 p) => p - plan.Origin;
            var said = new HashSet<string>();
            // What is highlighted: the towns, the dams, the sights and the off-road track. The plantation is in the list for the checking teleport alone; the
            // map never shows it.
            void Important(string name, Vector2 at, float weight)
            {
                if (!string.IsNullOrEmpty(name) && said.Add(name))
                {
                    names.Add(
                        new MapNames.Entry
                        {
                            Name = name,
                            At = Scene(at),
                            What = MapNames.Kind.Important,
                            Weight = weight,
                        }
                    );
                }
            }
            foreach (Place p in plan.Region.places)
            {
                if (p.kind == "town")
                {
                    Important(p.name, new Vector2(p.x, p.z), 0f);
                }
            }

            if (plan.Region.dams != null)
            {
                foreach (Dam d in plan.Region.dams)
                {
                    Vector2 middle = Vector2.zero;
                    int n = d.pts.Length / 2;
                    for (int i = 0; i < n; i++)
                    {
                        middle += d.P(i);
                    }

                    Important(d.name, middle / n, 0f);
                }
            }

            if (OffRoadTrail.Laid.Length > 1)
            {
                Important("Off-road track", OffRoadTrail.Laid[0], 0.05f);
            }

            foreach (Place p in plan.Region.places)
            {
                if (p.kind is "attraction" or "viewpoint" && p.x > 0f && p.z > 0f && p.x < plan.Region.SizeX && p.z < plan.Region.SizeZ)
                {
                    Important(p.name, new Vector2(p.x, p.z), 0.05f);
                }
            }

            if (plan.Hidden is { } hidden)
            {
                names.Add(
                    new MapNames.Entry
                    {
                        Name = "Hidden plantation",
                        At = Scene(hidden + new Vector2(0f, -19f)),
                        What = MapNames.Kind.Hidden,
                        Weight = 99f,
                    }
                );
            }

            foreach (string kind in new[] { "town", "village", "hamlet", "suburb", "locality", "neighbourhood", "poi" })
            {
                foreach (Place p in plan.Region.places)
                {
                    if (p.kind == kind && WorldRegion.IsPlaceName(p) && !string.IsNullOrEmpty(p.name) && said.Add(p.name))
                    {
                        names.Add(
                            new MapNames.Entry
                            {
                                Name = p.name,
                                At = Scene(new Vector2(p.x, p.z)),
                                What = MapNames.Kind.Place,
                                Weight =
                                    kind == "town" ? 0f
                                    : kind == "village" ? 0.05f
                                    : kind == "hamlet" ? 0.075f
                                    : 0.14f,
                            }
                        );
                    }
                }
            }

            foreach (Place p in plan.Region.places)
            {
                if (
                    p.kind
                        is "attraction"
                            or "place_of_worship"
                            or "hospital"
                            or "school"
                            or "college"
                            or "library"
                            or "townhall"
                            or "bus_station"
                            or "post_office"
                    && !string.IsNullOrEmpty(p.name)
                    && said.Add(p.name)
                )
                {
                    names.Add(
                        new MapNames.Entry
                        {
                            Name = p.name,
                            At = Scene(new Vector2(p.x, p.z)),
                            What = MapNames.Kind.Spot,
                            Weight = 0.7f,
                        }
                    );
                }
            }

            void Lines(List<Run> runs, MapNames.Kind what, float weight)
            {
                var longest = new Dictionary<string, Run>();
                foreach (Run r in runs)
                {
                    if (!string.IsNullOrEmpty(r.Way.name) && (!longest.TryGetValue(r.Way.name, out Run had) || r.Count > had.Count))
                    {
                        longest[r.Way.name] = r;
                    }
                }

                foreach (var pair in longest)
                {
                    Run r = pair.Value;
                    int mid = r.Count / 2;
                    if (r.Count > 120 && r.Inside[mid])
                    {
                        names.Add(
                            new MapNames.Entry
                            {
                                Name = char.ToUpperInvariant(pair.Key[0]) + pair.Key.Substring(1),
                                At = Scene(r.P[mid]),
                                What = what,
                                Weight = weight,
                            }
                        );
                    }
                }
            }
            Lines(plan.Roads, MapNames.Kind.Road, 0.28f);
            Lines(plan.Waters, MapNames.Kind.Water, 0.2f);
            return names.ToArray();
        }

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
