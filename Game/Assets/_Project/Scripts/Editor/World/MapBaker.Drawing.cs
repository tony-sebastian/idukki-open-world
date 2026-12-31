using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class MapBaker
    {
        sealed class Drawing
        {
            readonly string _path;
            readonly int _w;
            readonly int _h;
            readonly Rect _area;
            readonly Func<Vector2, byte> _cover;
            readonly Func<Vector2, float> _height;
            readonly float _slopeOver;
            readonly List<Run> _roads;
            readonly List<Run> _waters;
            readonly List<BuildingFactory.Site> _sites;
            readonly Func<Run, float> _waterHalfWidth;
            readonly float _thinnest;
            readonly Vector2 _shift;
            float _mx;
            float _mz;
            Color[] _px;

            public Drawing(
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
                _path = path;
                _w = w;
                _h = h;
                _area = area;
                _cover = cover;
                _height = height;
                _slopeOver = slopeOver;
                _roads = roads;
                _waters = waters;
                _sites = sites;
                _waterHalfWidth = waterHalfWidth;
                _thinnest = thinnest;
                _shift = shift;
            }

            public Texture2D Run()
            {
                PaintLand();
                PaintLines();
                return Save();
            }

            void PaintLand()
            {
                _mx = _area.width / _w;
                _mz = _area.height / _h;
                _px = new Color[_w * _h];
                Vector3 light = new Vector3(-1f, 1.3f, 1f).normalized; // sun from the north-west, as on printed maps

                // Ground: land cover for colour, slope towards the light for relief.
                Strips.Rows(_h, y =>
                {
                    for (int x = 0; x < _w; x++)
                    {
                        var p = new Vector2(_area.x + (x + 0.5f) * _mx, _area.y + (y + 0.5f) * _mz);
                        byte cls = _cover(p);
                        Color c =
                            cls == 10 ? Forest
                            : cls == 40 ? Crop
                            : cls == 50 ? Built
                            : cls == 80 ? Water
                            : Open;
                        float dx =
                            (_height(p + new Vector2(_slopeOver, 0f)) - _height(p - new Vector2(_slopeOver, 0f))) / (2f * _slopeOver);
                        float dz =
                            (_height(p + new Vector2(0f, _slopeOver)) - _height(p - new Vector2(0f, _slopeOver))) / (2f * _slopeOver);
                        float lit = Vector3.Dot(new Vector3(-dx, 1f, -dz).normalized, light);
                        float flat = light.y;
                        c *= Mathf.Clamp(1f + (lit - flat) * 1.1f, 0.62f, 1.45f);
                        c.a = 1f;
                        _px[y * _w + x] = c;
                    }
                });
            }

            void PaintLines()
            {
                foreach (Run r in _waters)
                {
                    if (r.Way.cls == "river" || _thinnest < 4f)
                    {
                        Stroke(_px, _w, _h, _mx, _mz, At(r), Mathf.Max(_waterHalfWidth(r), _thinnest), Water);
                    }
                }
                foreach (Run r in _roads)
                {
                    Stroke(_px, _w, _h, _mx, _mz, At(r), Half(r) + _thinnest * 0.6f, RoadEdge);
                }

                foreach (Run r in _roads)
                {
                    Stroke(_px, _w, _h, _mx, _mz, At(r), Half(r), Road);
                }

                if (OffRoadTrail.Laid.Length > 1)
                {
                    var trail = new List<Vector2>();
                    for (int i = 0; i < OffRoadTrail.Laid.Length; i += 8)
                    {
                        trail.Add(OffRoadTrail.Laid[i] - _shift - _area.min);
                    }

                    for (int i = 0; i + 4 < trail.Count; i += 6)
                    {
                        Stroke(_px, _w, _h, _mx, _mz, trail.GetRange(i, 5), Mathf.Max(1.6f, _thinnest * 0.7f), Trail);
                    }
                } // the off-road track, in dashes
                foreach (BuildingFactory.Site s in _sites)
                {
                    Box(_px, _w, _h, _mx, _mz, s.P - _area.min, Mathf.Max(s.Width, 5f) * 0.5f, Mathf.Max(s.Depth, 5f) * 0.5f, s.Yaw, House);
                }
            }

            Texture2D Save()
            {
                var tex = new Texture2D(_w, _h, TextureFormat.RGB24, false);
                tex.SetPixels(_px);
                tex.Apply();
                string folder = Path.GetDirectoryName(_path).Replace('\\', '/');
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    AssetDatabase.CreateFolder(Path.GetDirectoryName(folder).Replace('\\', '/'), Path.GetFileName(folder));
                }

                File.WriteAllBytes(_path, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(_path, ImportAssetOptions.ForceUpdate);
                var importer = (TextureImporter)AssetImporter.GetAtPath(_path);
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
                var map = AssetDatabase.LoadAssetAtPath<Texture2D>(_path);
                if (!UnityEngine.Experimental.Rendering.GraphicsFormatUtility.IsCompressedFormat(map.graphicsFormat))
                {
                    Debug.LogWarning("IDUKKI_WARN minimap picture is not compressed: " + map.graphicsFormat);
                }

                return map;
            }

            // Water under roads, roads under buildings. Thin things are widened to stay readable when the map is zoomed out.
            List<Vector2> At(Run r)
            {
                if (_area.x == 0f && _area.y == 0f)
                {
                    return r.P;
                }

                var moved = new List<Vector2>(r.Count);
                foreach (Vector2 p in r.P)
                {
                    moved.Add(p - _area.min);
                }

                return moved;
            }

            float Half(Run r) =>
                Mathf.Max(r.Way.width * 0.5f, _thinnest)
                * (
                    _thinnest > 4f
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
