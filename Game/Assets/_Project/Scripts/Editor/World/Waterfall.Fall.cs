using System.Collections.Generic;
using Idukki.Editor.Art;
using Idukki.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    public static partial class Waterfall
    {
        sealed class Fall
        {
            readonly WorldBuild _build;
            readonly Place _f;
            Transform _root;
            System.Random _rnd;
            int _wide;
            List<Vector3> _v;
            List<Vector2> _uv;
            List<int> _stone;
            Mesh _wall;
            float _down;
            Vector2 _strike;

            public Fall(WorldBuild build, Place f)
            {
                _build = build;
                _f = f;
            }

            public void Run()
            {
                RockFace();
                WetRock();
                FallingWater();
                PlungePool();
                SprayAndBlocks();
            }

            void RockFace()
            {
                _root = new GameObject("Waterfall").transform;
                _rnd = new System.Random(4711);
                _root.position = new Vector3(_f.Pool.x, _f.Level, _f.Pool.y);
                const float Fine = 0.9f;
                _wide = Mathf.RoundToInt(2f * WallHalf / Fine);
                int tall = Mathf.Max(8, Mathf.RoundToInt((_f.Tall + 4f) / Fine));
                _v = new List<Vector3>();
                _uv = new List<Vector2>();
                _stone = new List<int>();
                for (int j = 0; j <= tall; j++)
                {
                    for (int i = 0; i <= _wide; i++)
                    {
                        LayStone(i, j, tall);
                    }
                }

                for (int j = 0; j < tall; j++)
                {
                    for (int i = 0; i < _wide; i++)
                    {
                        int a = j * (_wide + 1) + i;
                        int b = a + 1;
                        int c = a + _wide + 1;
                        int d = c + 1;
                        _stone.AddRange(new[] { a, b, c, b, d, c });
                    }
                }

                _wall = new Mesh { indexFormat = IndexFormat.UInt32 };
                _wall.SetVertices(_v);
                _wall.SetUVs(0, _uv);
                _wall.SetTriangles(_stone, 0);
                _wall.RecalculateNormals();
                if (Vector2.Dot(new Vector2(_wall.normals[_wall.vertexCount / 2].x, _wall.normals[_wall.vertexCount / 2].z), _f.Way) < 0f)
                {
                    _stone.Reverse();
                    _wall.SetTriangles(_stone, 0);
                    _wall.RecalculateNormals();
                }
                _wall.RecalculateTangents();
                _wall.RecalculateBounds();
                Material rock = MaterialLibrary.Pbr("M_Cliff", "RockFace", 1f, new Color(1.05f, 1.02f, 0.96f));
                Part("Rock Face", _wall, rock, true);
            }

            void LayStone(int i, int j, int tall)
            {
                float side = -WallHalf + i * 2f * WallHalf / _wide;
                float up = j / (float)tall;
                float back = Bend(side);
                Vector2 behind = _f.Out(back - 5f, side);
                float crest = Mathf.Max(_f.Level, _build.Ground.Sample(behind)) + 0.05f;
                if (Mathf.Abs(side) < 3.2f)
                {
                    crest = Mathf.Min(crest, _f.Top - 0.18f);
                }

                float y = Mathf.Lerp(_f.Level - 3f, crest, up);
                float layer = y / 5.5f + N(side * 0.05f, y * 0.04f) * 1.4f;
                float step = layer - Mathf.Floor(layer);
                float ledge = Mathf.SmoothStep(1f, 0f, step * 1.15f); // every five metres or so a bed of harder rock stands out
                float bulge =
                    1.25f
                    + ledge * 1.0f
                    + N(side * 0.13f, y * 0.10f) * 3.0f
                    + N(side * 0.38f, y * 0.24f) * 1.3f
                    + N(side * 0.9f, y * 1.1f) * 0.55f
                    + Mathf.Max(0f, 6f - (y - _f.Level)) * 0.18f;
                bulge *= Mathf.SmoothStep(1f, 0.05f, Mathf.InverseLerp(0.90f, 1f, up));
                if (j == tall)
                {
                    bulge = -1.3f;
                }

                _v.Add(At(back + Mathf.Max(bulge, j == tall ? -1.4f : -0.3f), side + N(y * 0.2f, side * 0.3f) * 0.9f, y));
                _uv.Add(new Vector2(side, y) / 5f);
            }

            void WetRock()
            {
                // Dark and mossy where the water keeps it wet, running down in streaks and fading out into the dry stone: a film over the rock, not
                // another rock beside it.
                var damp = new Mesh { indexFormat = IndexFormat.UInt32 };
                var film = new List<Vector3>();
                var tint = new List<Color>();
                Vector3[] outward = _wall.normals;
                Color wet = new Color(0.36f, 0.38f, 0.35f);
                Color moss = new Color(0.62f, 0.74f, 0.52f);
                for (int k = 0; k < _v.Count; k++)
                {
                    float side = _uv[k].x * 5f;
                    float y = _uv[k].y * 5f;
                    float edge = 7f + N(side * 0.02f + 3f, y * 0.10f) * 5f + N(side * 0.9f, y * 0.06f) * 6f;
                    float much = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(edge - 3.5f, edge + 4.5f, Mathf.Abs(side)));
                    if (k > _v.Count - _wide - 2)
                    {
                        much = 0f;
                    }

                    film.Add(_v[k] + outward[k] * 0.02f);
                    tint.Add(Color.Lerp(Color.white, Color.Lerp(moss, wet, Mathf.SmoothStep(0f, 1f, much)), Mathf.Clamp01(much * 2.2f)));
                }
                damp.SetVertices(film);
                damp.SetColors(tint);
                var over = new List<int>();
                for (int k = 0; k < _stone.Count; k += 3)
                {
                    if (tint[_stone[k]] != Color.white || tint[_stone[k + 1]] != Color.white || tint[_stone[k + 2]] != Color.white)
                    {
                        over.AddRange(new[] { _stone[k], _stone[k + 1], _stone[k + 2] });
                    }
                }

                damp.SetTriangles(over, 0);
                damp.RecalculateBounds();
                Part("Wet Rock", damp, MaterialLibrary.Save(new Material(Shader.Find("Idukki/WetRock")), "M_Wet_Rock"), false);
            }

            void FallingWater()
            {
                // The water in the air: as far out as it was thrown, as low as it has fallen. Three sheets, each torn in its own way.
                var falls = new Material(Shader.Find("Idukki/Waterfall"));
                falls.SetTexture("_Patterns", MaterialLibrary.Load<Texture2D>("Assets/_Project/Art/Environment/T_Water_Patterns.png"));
                falls = MaterialLibrary.Save(falls, "M_Waterfall");
                _down = Mathf.Sqrt(2f * _f.Tall / Gravity);
                for (int sheet = 0; sheet < 3; sheet++)
                {
                    const int Across = 11;
                    const int Rows = 48;
                    var sv = new List<Vector3>();
                    var suv = new List<Vector2>();
                    var sc = new List<Color>();
                    var st = new List<int>();
                    float thrown = 0.6f + Throw * (0.80f + 0.22f * sheet);
                    float half = 2.9f + 0.45f * sheet;
                    float off =
                        sheet == 1 ? 0.5f
                        : sheet == 2 ? -0.7f
                        : 0f;
                    for (int r = 0; r <= Rows; r++)
                    {
                        float time = _down * r / Rows;
                        float fallen = 0.5f * Gravity * time * time;
                        float spread = 1f + 0.42f * fallen / _f.Tall;
                        for (int c = 0; c <= Across; c++)
                        {
                            float u = c * 2f / Across - 1f;
                            float bow = (1f - u * u) * 0.5f + N(u * 1.7f + sheet * 9f, r * 0.05f) * 1.3f;
                            sv.Add(
                                At(
                                    -0.7f + thrown * time + bow * Mathf.Clamp01(fallen / 6f) + 0.25f * sheet,
                                    off * Mathf.Clamp01(fallen / 9f) + u * half * spread,
                                    _f.Top + 0.06f - fallen
                                )
                            );
                            suv.Add(new Vector2(u * half + sheet * 7.3f, time));
                            sc.Add(new Color(fallen / _f.Tall, 1f - Mathf.Abs(u), sheet * 0.33f, 1f));
                            if (r < Rows && c < Across)
                            {
                                int a = r * (Across + 1) + c;
                                st.AddRange(new[] { a, a + 1, a + Across + 1, a + 1, a + Across + 2, a + Across + 1 });
                            }
                        }
                    }
                    var m = new Mesh();
                    m.SetVertices(sv);
                    m.SetUVs(0, suv);
                    m.SetColors(sc);
                    m.SetTriangles(st, 0);
                    m.RecalculateNormals();
                    m.RecalculateBounds();
                    Part("Falling Water", m, falls, false);
                }
            }

            void PlungePool()
            {
                // The pool: its surface runs out from where the water strikes, white there and quiet at the rim.
                var pv = new List<Vector3> { new Vector3(_f.Pool.x, _f.Level, _f.Pool.y) };
                var pc = new List<Color>();
                var pf = new List<Vector2>();
                var puv = new List<Vector2>();
                var pt = new List<int>();
                _strike = _f.Lip + _f.Way * (Throw * _down);
                const int Spokes = 40;
                const int Rings = 9;
                pv.Clear();
                for (int r = 0; r <= Rings; r++)
                {
                    for (int s = 0; s < Spokes; s++)
                    {
                        float turn = s * 2f * Mathf.PI / Spokes;
                        Vector2 p = _f.Pool + new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * ((PoolRadius + 2.2f) * r / Rings);
                        Vector2 from = p - _strike;
                        float d = from.magnitude;
                        pv.Add(new Vector3(p.x, _f.Level, p.y));
                        float deep = Mathf.Max(0f, _f.Level - _build.Ground.Sample(p));
                        pc.Add(new Color(Mathf.Clamp01(deep / 4f), Mathf.Clamp01(1.25f - d / 6.5f), 0f, 1f));
                        pf.Add(from / Mathf.Max(0.5f, d) * Mathf.Lerp(1.5f, 0.25f, Mathf.Clamp01(d / 9f)));
                        puv.Add(p);
                        if (r < Rings)
                        {
                            int a = r * Spokes + s;
                            int b = r * Spokes + (s + 1) % Spokes;
                            pt.AddRange(new[] { a, b, a + Spokes, b, b + Spokes, a + Spokes });
                        }
                    }
                }

                var pool = new Mesh();
                pool.SetVertices(pv);
                pool.SetColors(pc);
                pool.SetUVs(0, puv);
                pool.SetUVs(1, pf);
                pool.SetTriangles(pt, 0);
                pool.RecalculateNormals();
                if (pool.normals[Spokes * 4].y < 0f)
                {
                    pt.Reverse();
                    pool.SetTriangles(pt, 0);
                    pool.RecalculateNormals();
                }
                pool.RecalculateBounds();
                GameObject surface = Part("Pool", pool, Rivers.Material("M_Water_River", 6f, 0.55f, false), false);
                surface.layer = Rivers.WaterLayer;
                surface.AddComponent<WaterMap>().Configure(new[] { new Vector4(_f.Pool.x, _f.Level, _f.Pool.y, PoolRadius + 1.5f) });
            }

            void SprayAndBlocks()
            {
                // Spray thrown up where it strikes, and mist that hangs and drifts out over the pool.
                Vector3 foot = new Vector3(_strike.x, _f.Level, _strike.y);
                var away = new Vector3(_f.Way.x, 0f, _f.Way.y);
                Particles(
                    _root,
                    "Spray",
                    "T_FX_Spray",
                    foot + Vector3.up * 0.3f,
                    70f,
                    0.9f,
                    0.5f,
                    1.5f,
                    away * 1.3f + Vector3.up * 5.2f,
                    2.6f,
                    1.1f,
                    0.38f
                );
                Particles(
                    _root,
                    "Mist",
                    "T_FX_Spray",
                    foot + Vector3.up * 1.5f + away,
                    9f,
                    5.5f,
                    5f,
                    9.5f,
                    away * 1.5f + Vector3.up * 1.4f,
                    3.6f,
                    0f,
                    0.085f
                );

                // Blocks that came down off the wall, round the pool.
                var stones = new List<Boulders.Boulder>();
                for (int i = 0; i < 46; i++)
                {
                    float turn = (float)_rnd.NextDouble() * 2f * Mathf.PI;
                    float away_ = PoolRadius - 1.5f + (float)_rnd.NextDouble() * 6f;
                    Vector2 p = _f.Pool + new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * away_;
                    Vector2 q = _f.In(p);
                    if (q.x < Bend(q.y) + 0.5f || q.x > PoolRadius * 2f && Mathf.Abs(q.y) < 4f)
                    {
                        continue;
                    }

                    float size = 0.35f + 1.5f * Mathf.Pow((float)_rnd.NextDouble(), 2.2f);
                    stones.Add(Boulders.On(_build, p, size, _rnd));
                }
                Boulders.Create(_build, stones, "Waterfall Boulders");
                Debug.Log($"IDUKKI_WATERFALL {_f.Tall:0} m high at {_build.Plan.ToScene(_f.Pool + _build.Shift, _f.Level)}");
            }

            Vector3 At(float along, float side, float height)
            {
                Vector2 p = _f.Out(along, side);
                return new Vector3(p.x, height, p.y);
            }

            GameObject Part(string name, Mesh mesh, Material look, bool solid)
            {
                _build.Meshes.Add(mesh, name);
                var go = new GameObject(name) { isStatic = true };
                go.transform.SetParent(_root, true);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var draw = go.AddComponent<MeshRenderer>();
                draw.sharedMaterial = look;
                if (solid)
                {
                    go.AddComponent<MeshCollider>().sharedMesh = mesh;
                }
                else
                {
                    draw.shadowCastingMode = ShadowCastingMode.Off;
                }

                return go;
            }

            // The rock: ledges and cracks, wet and dark where the water keeps it so.
            static float N(float x, float y) => Mathf.PerlinNoise(x + 57.3f, y + 11.9f) - 0.5f;
        }
    }
}
