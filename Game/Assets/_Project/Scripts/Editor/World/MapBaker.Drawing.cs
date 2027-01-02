using System;
using System.Collections.Generic;
using System.IO;
using Idukki.Planning;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class MapBaker
    {
        /// <summary>A picture of a piece of the world from above.</summary>
        sealed class Drawing
        {
            public string PictureFile { get; set; }
            public int Across { get; set; }
            public int Down { get; set; }
            public Rect Area { get; set; }
            public Func<Vector2, byte> Cover { get; set; }
            public Func<Vector2, float> Height { get; set; }
            public float SlopeOver { get; set; }
            public List<Run> Roads { get; set; }
            public List<Run> Waters { get; set; }
            public List<Site> Sites { get; set; }
            public Func<Run, float> WaterHalfWidth { get; set; }
            public float Thinnest { get; set; }
            public Vector2 Shift { get; set; }
            public Vector2[] Track { get; set; }
            float _mx;
            float _mz;
            Color[] _px;

            public Texture2D Run()
            {
                PaintLand();
                PaintLines();
                return Save();
            }

            void PaintLand()
            {
                _mx = Area.width / Across;
                _mz = Area.height / Down;
                _px = new Color[Across * Down];
                Vector3 light = new Vector3(-1f, 1.3f, 1f).normalized; // sun from the north-west, as on printed maps

                // Ground: land cover for colour, slope towards the light for relief.
                Strips.Rows(Down, y =>
                {
                    for (int x = 0; x < Across; x++)
                    {
                        var p = new Vector2(Area.x + (x + 0.5f) * _mx, Area.y + (y + 0.5f) * _mz);
                        byte cls = Cover(p);
                        Color c =
                            cls == 10 ? Forest
                            : cls == 40 ? Crop
                            : cls == 50 ? Built
                            : cls == 80 ? Water
                            : Open;
                        float dx = (Height(p + new Vector2(SlopeOver, 0f)) - Height(p - new Vector2(SlopeOver, 0f))) / (2f * SlopeOver);
                        float dz = (Height(p + new Vector2(0f, SlopeOver)) - Height(p - new Vector2(0f, SlopeOver))) / (2f * SlopeOver);
                        float lit = Vector3.Dot(new Vector3(-dx, 1f, -dz).normalized, light);
                        float flat = light.y;
                        c *= Mathf.Clamp(1f + (lit - flat) * 1.1f, 0.62f, 1.45f);
                        c.a = 1f;
                        _px[y * Across + x] = c;
                    }
                });
            }

            void PaintLines()
            {
                foreach (Run r in Waters)
                {
                    if (r.Way.cls == "river" || Thinnest < 4f)
                    {
                        Stroke(_px, Across, Down, _mx, _mz, At(r), Mathf.Max(WaterHalfWidth(r), Thinnest), Water);
                    }
                }
                foreach (Run r in Roads)
                {
                    Stroke(_px, Across, Down, _mx, _mz, At(r), Half(r) + Thinnest * 0.6f, RoadEdge);
                }

                foreach (Run r in Roads)
                {
                    Stroke(_px, Across, Down, _mx, _mz, At(r), Half(r), Road);
                }

                if (Track.Length > 1)
                {
                    var trail = new List<Vector2>();
                    for (int i = 0; i < Track.Length; i += 8)
                    {
                        trail.Add(Track[i] - Shift - Area.min);
                    }

                    for (int i = 0; i + 4 < trail.Count; i += 6)
                    {
                        Stroke(_px, Across, Down, _mx, _mz, trail.GetRange(i, 5), Mathf.Max(1.6f, Thinnest * 0.7f), Trail);
                    }
                } // the off-road track, in dashes
                foreach (Site s in Sites)
                {
                    Box(
                        _px,
                        Across,
                        Down,
                        _mx,
                        _mz,
                        s.P - Area.min,
                        Mathf.Max(s.Width, 5f) * 0.5f,
                        Mathf.Max(s.Depth, 5f) * 0.5f,
                        s.Yaw,
                        House
                    );
                }
            }

            Texture2D Save()
            {
                var tex = new Texture2D(Across, Down, TextureFormat.RGB24, false);
                tex.SetPixels(_px);
                tex.Apply();
                string folder = Path.GetDirectoryName(PictureFile).Replace('\\', '/');
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    AssetDatabase.CreateFolder(Path.GetDirectoryName(folder).Replace('\\', '/'), Path.GetFileName(folder));
                }

                File.WriteAllBytes(PictureFile, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(PictureFile, ImportAssetOptions.ForceUpdate);
                var importer = (TextureImporter)AssetImporter.GetAtPath(PictureFile);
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
                var map = AssetDatabase.LoadAssetAtPath<Texture2D>(PictureFile);
                if (!UnityEngine.Experimental.Rendering.GraphicsFormatUtility.IsCompressedFormat(map.graphicsFormat))
                {
                    Debug.LogWarning("IDUKKI_WARN minimap picture is not compressed: " + map.graphicsFormat);
                }

                return map;
            }

            // Water under roads, roads under buildings. Thin things are widened to stay readable when the map is zoomed out.
            List<Vector2> At(Run r)
            {
                if (Area.x == 0f && Area.y == 0f)
                {
                    return r.P;
                }

                var moved = new List<Vector2>(r.Count);
                foreach (Vector2 p in r.P)
                {
                    moved.Add(p - Area.min);
                }

                return moved;
            }

            float Half(Run r) =>
                Mathf.Max(r.Way.width * 0.5f, Thinnest)
                * (
                    Thinnest > 4f
                        ? r.Way.width >= 6f
                            ? 2.4f
                            : r.Way.width >= 5f
                                ? 1.6f
                                : 0.8f
                        : 1f
                ); // on the large sheet the main roads stand out
        }
    }
}
