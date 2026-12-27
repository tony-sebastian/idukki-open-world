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
        const int Width = 2048;
        static readonly Color Forest = Rgb(40, 56, 46), Open = Rgb(62, 76, 56), Crop = Rgb(70, 78, 56), Built = Rgb(78, 78, 72), Water = Rgb(70, 124, 160),
                              RoadEdge = Rgb(26, 30, 27), Road = Rgb(184, 180, 166), House = Rgb(158, 150, 134);

        static Color Rgb(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f, 1f);

        public static Texture2D Bake(string path, HeightField hf, byte[,] landCover, List<Run> roads, List<Run> waters, List<BuildingFactory.Site> sites, Func<Run, float> waterHalfWidth)
        {
            int w = Width, h = Width; float mx = hf.SizeX / w, mz = hf.SizeZ / h;      // square and a power of two so it compresses; the HUD stretches it back to the ground's shape
            var px = new Color[w * h]; int lcn = landCover != null ? landCover.GetLength(0) : 0; Vector3 light = new Vector3(-1f, 1.3f, 1f).normalized;      // sun from the north-west, as on printed maps

            // Ground: land cover for colour, slope towards the light for relief.
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var p = new Vector2((x + 0.5f) * mx, (y + 0.5f) * mz);
                    byte cls = lcn > 0 ? landCover[Mathf.Clamp((int)(p.y / hf.SizeZ * lcn), 0, lcn - 1), Mathf.Clamp((int)(p.x / hf.SizeX * lcn), 0, lcn - 1)] : (byte)10;
                    Color c = cls == 10 ? Forest : cls == 40 ? Crop : cls == 50 ? Built : cls == 80 ? Water : Open;
                    float dx = (hf.Sample(p + new Vector2(4f, 0f)) - hf.Sample(p - new Vector2(4f, 0f))) / 8f, dz = (hf.Sample(p + new Vector2(0f, 4f)) - hf.Sample(p - new Vector2(0f, 4f))) / 8f;
                    float lit = Vector3.Dot(new Vector3(-dx, 1f, -dz).normalized, light), flat = light.y;
                    c *= Mathf.Clamp(1f + (lit - flat) * 1.1f, 0.62f, 1.45f); c.a = 1f; px[y * w + x] = c;
                }

            // Water under roads, roads under buildings. Thin things are widened to stay readable when the map is zoomed out.
            foreach (Run r in waters) Stroke(px, w, h, mx, mz, r.P, Mathf.Max(waterHalfWidth(r), 2.6f), Water);
            foreach (Run r in roads) Stroke(px, w, h, mx, mz, r.P, Mathf.Max(r.Way.width * 0.5f, 2.6f) + 1.6f, RoadEdge);
            foreach (Run r in roads) Stroke(px, w, h, mx, mz, r.P, Mathf.Max(r.Way.width * 0.5f, 2.6f), Road);
            foreach (BuildingFactory.Site s in sites) Box(px, w, h, mx, mz, s.P, Mathf.Max(s.Width, 5f) * 0.5f, Mathf.Max(s.Depth, 5f) * 0.5f, s.Yaw, House);

            var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.SetPixels(px); tex.Apply();
            string folder = Path.GetDirectoryName(path).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Path.GetDirectoryName(folder).Replace('\\', '/'), Path.GetFileName(folder));
            File.WriteAllBytes(path, tex.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default; importer.sRGBTexture = true; importer.mipmapEnabled = true; importer.wrapMode = TextureWrapMode.Clamp; importer.filterMode = FilterMode.Trilinear;
            importer.npotScale = TextureImporterNPOTScale.None; importer.maxTextureSize = 2048; importer.textureCompression = TextureImporterCompression.CompressedHQ; importer.alphaSource = TextureImporterAlphaSource.None;
            importer.SaveAndReimport();
            var map = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!UnityEngine.Experimental.Rendering.GraphicsFormatUtility.IsCompressedFormat(map.graphicsFormat)) Debug.LogWarning("IDUKKI_WARN minimap picture is not compressed: " + map.graphicsFormat);
            return map;
        }

        /// <summary>
        /// The names for the large map: places first, then the longest road and river of each name, written at its middle. Weight is the zoom (pixels to
        /// the metre) from which a name is worth showing.
        /// </summary>
        public static MapNames.Entry[] Names(WorldBuild build)
        {
            var names = new List<MapNames.Entry>(); var said = new HashSet<string>();
            foreach (string kind in new[] { "town", "village", "hamlet", "locality" }) foreach (Place p in build.Data.places) if (p.kind == kind && !string.IsNullOrEmpty(p.name) && said.Add(p.name)) names.Add(new MapNames.Entry { Name = p.name, At = new Vector2(p.x, p.z), What = MapNames.Kind.Place, Weight = kind is "town" or "village" ? 0f : kind == "hamlet" ? 0.05f : 0.12f });
            foreach (Place p in build.Data.places) if (p.kind is not ("town" or "village" or "hamlet" or "locality" or "bus_stop") && !string.IsNullOrEmpty(p.name) && said.Add(p.name)) names.Add(new MapNames.Entry { Name = p.name, At = new Vector2(p.x, p.z), What = MapNames.Kind.Spot, Weight = 0.7f });
            void Lines(List<Run> runs, MapNames.Kind what, float weight)
            {
                var longest = new Dictionary<string, Run>(); foreach (Run r in runs) if (!string.IsNullOrEmpty(r.Way.name) && (!longest.TryGetValue(r.Way.name, out Run had) || r.Count > had.Count)) longest[r.Way.name] = r;
                foreach (var pair in longest) { Run r = pair.Value; int mid = r.Count / 2; if (r.Count > 40 && r.Inside[mid]) names.Add(new MapNames.Entry { Name = char.ToUpperInvariant(pair.Key[0]) + pair.Key.Substring(1), At = r.P[mid], What = what, Weight = weight }); }
            }
            Lines(build.Roads, MapNames.Kind.Road, 0.28f); Lines(build.Waters, MapNames.Kind.Water, 0.2f); return names.ToArray();
        }

        // A line of the given half-width in metres, with edges softened over one pixel.
        static void Stroke(Color[] px, int w, int h, float mx, float mz, List<Vector2> pts, float half, Color colour)
        {
            float soft = Mathf.Max(mx, mz);
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                Vector2 a = pts[i], b = pts[i + 1], ab = b - a; float len2 = Mathf.Max(ab.sqrMagnitude, 1e-6f), reach = half + soft;
                int x0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, b.x) - reach) / mx)), x1 = Mathf.Min(w - 1, Mathf.CeilToInt((Mathf.Max(a.x, b.x) + reach) / mx));
                int y0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.y, b.y) - reach) / mz)), y1 = Mathf.Min(h - 1, Mathf.CeilToInt((Mathf.Max(a.y, b.y) + reach) / mz));
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        var p = new Vector2((x + 0.5f) * mx, (y + 0.5f) * mz); float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2), d = (p - (a + ab * t)).magnitude;
                        float cover = Mathf.Clamp01((half - d) / soft + 0.5f); if (cover <= 0f) continue;
                        int k = y * w + x; px[k] = Color.Lerp(px[k], colour, Mathf.Max(cover, 0f));
                    }
            }
        }

        static void Box(Color[] px, int w, int h, float mx, float mz, Vector2 centre, float halfWidth, float halfDepth, float yawDegrees, Color colour)
        {
            float a = yawDegrees * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a), reach = Mathf.Sqrt(halfWidth * halfWidth + halfDepth * halfDepth) + mx;
            int x0 = Mathf.Max(0, Mathf.FloorToInt((centre.x - reach) / mx)), x1 = Mathf.Min(w - 1, Mathf.CeilToInt((centre.x + reach) / mx));
            int y0 = Mathf.Max(0, Mathf.FloorToInt((centre.y - reach) / mz)), y1 = Mathf.Min(h - 1, Mathf.CeilToInt((centre.y + reach) / mz));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    Vector2 d = new Vector2((x + 0.5f) * mx, (y + 0.5f) * mz) - centre; float across = d.x * c - d.y * s, along = d.x * s + d.y * c;       // into the building's own axes
                    if (Mathf.Abs(across) <= halfWidth && Mathf.Abs(along) <= halfDepth) px[y * w + x] = colour;
                }
        }
    }
}
