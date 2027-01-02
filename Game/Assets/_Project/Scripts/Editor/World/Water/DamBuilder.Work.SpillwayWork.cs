using System;
using System.Collections.Generic;
using OpenWorld.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    public static partial class DamBuilder
    {
        sealed partial class Work
        {
            sealed class SpillwayWork
            {
                const float Knee = 21f;
                readonly Work _work;
                readonly Func<string, Shape, Material, bool, bool, GameObject> _part;
                readonly Shape _body;
                readonly Shape _trim;
                readonly Material _steel;
                readonly Material _water;
                readonly float _left;
                readonly float _right;
                readonly float _sill;
                float _width;
                float _lip;
                int _bays;
                float _drop;
                float _steep;
                float _end;
                float _last;
                float _high;

                public SpillwayWork(
                    Work work,
                    Func<string, Shape, Material, bool, bool, GameObject> part,
                    Shape body,
                    Shape trim,
                    Material steel,
                    Material water,
                    float left,
                    float right,
                    float sill
                )
                {
                    _work = work;
                    _part = part;
                    _body = body;
                    _trim = trim;
                    _steel = steel;
                    _water = water;
                    _left = left;
                    _right = right;
                    _sill = sill;
                }

                public void Run()
                {
                    Ogee();
                    PiersAndRoad();
                    Gates();
                }

                void Ogee()
                {
                    _width = _work._dam.gateWidth;
                    float foot = _work.Foot((_left + _right) * 0.5f, out _);
                    _lip = foot + 4.5f;
                    _bays = _work._dam.gates;
                    _drop = 0.052f * Mathf.Pow(Knee, 1.85f);
                    _steep = 0.052f * 1.85f * Mathf.Pow(Knee, 0.85f); // a falling jet's own curve, then straight down the face
                    _end = -4f;
                    while (_end < _work._dam.toe && Over(_end) > _lip + 0.01f)
                    {
                        _end += 0.5f;
                    }
                    _last = _end + 5.5f;
                    var line = new List<float>();
                    for (float d = -4f; d < _last; d += 1.5f)
                    {
                        line.Add(d);
                    }

                    line.Add(_last);
                    for (int i = 0; i + 1 < line.Count; i++)
                    {
                        LayOgee(line, i, foot);
                    }
                    _body.Quad(
                        _work.At(_left - Pier, _last, Bucket(_last)),
                        _work.At(_right + Pier, _last, Bucket(_last)),
                        _work.At(_right + Pier, _last, foot),
                        _work.At(_left - Pier, _last, foot)
                    );
                    _body.Quad(
                        _work.At(_right + Pier, -4f, Bucket(-4f)),
                        _work.At(_left - Pier, -4f, Bucket(-4f)),
                        _work.At(_left - Pier, -4f, foot),
                        _work.At(_right + Pier, -4f, foot)
                    );
                }

                void LayOgee(List<float> line, int i, float foot)
                {
                    float d0 = line[i];
                    float d1 = line[i + 1];
                    _body.Quad(
                        _work.At(_left - Pier, d0, Bucket(d0)),
                        _work.At(_right + Pier, d0, Bucket(d0)),
                        _work.At(_right + Pier, d1, Bucket(d1)),
                        _work.At(_left - Pier, d1, Bucket(d1))
                    );
                    // training walls down both sides
                    foreach (float s in new[] { _left - Pier * 0.5f, _right + Pier * 0.5f })
                    {
                        float h0 = Bucket(d0) + 3.4f;
                        float h1 = Bucket(d1) + 3.4f;
                        float w = Pier * 0.5f;
                        float g0 = Bucket(d0) - 6f;
                        float g1 = Bucket(d1) - 6f;
                        _body.Quad(_work.At(s - w, d0, h0), _work.At(s + w, d0, h0), _work.At(s + w, d1, h1), _work.At(s - w, d1, h1));
                        _body.Quad(_work.At(s + w, d0, h0), _work.At(s + w, d0, g0), _work.At(s + w, d1, g1), _work.At(s + w, d1, h1));
                        _body.Quad(_work.At(s - w, d1, h1), _work.At(s - w, d1, g1), _work.At(s - w, d0, g0), _work.At(s - w, d0, h0));
                        if (i + 2 == line.Count)
                        {
                            _body.Quad(
                                _work.At(s - w, d1, h1),
                                _work.At(s + w, d1, h1),
                                _work.At(s + w, d1, foot),
                                _work.At(s - w, d1, foot)
                            );
                        }
                    }
                }

                void PiersAndRoad()
                {
                    // Piers with round noses, the road over them, the hoists above.
                    _high = _work._crest + 5.2f;
                    for (int k = 0; k <= _bays; k++)
                    {
                        float s = _left - Pier * 0.5f + k * (_width + Pier);
                        const float Front = -7.5f;
                        const float Rear = 8.5f;
                        Vector2 way = _work._dam.Way(s, out _);
                        Vector3 x = new Vector3(way.x, 0f, way.y) * (Pier * 0.5f);
                        Vector3 z = new Vector3(way.y, 0f, -way.x);
                        float low = _sill - 5f;
                        _body.Block(
                            _work.At(s, (Front + Rear) * 0.5f, (low + _work._crest) * 0.5f - 0.5f),
                            x,
                            Vector3.up * ((_work._crest - low) * 0.5f - 0.5f),
                            z * ((Rear - Front) * 0.5f)
                        );
                        for (int a = 0; a < 6; a++)
                        {
                            float t0 = Mathf.PI * a / 6f;
                            float t1 = Mathf.PI * (a + 1) / 6f;
                            Vector3 c = _work.At(s, Front, 0f);
                            Vector3 p0 = c - x * Mathf.Cos(t0) - z * (Mathf.Sin(t0) * Pier * 0.5f);
                            Vector3 p1 = c - x * Mathf.Cos(t1) - z * (Mathf.Sin(t1) * Pier * 0.5f);
                            Vector3 up = Vector3.up * (_work._crest - 1f);
                            Vector3 down = Vector3.up * low;
                            _body.Quad(p1 + up, p0 + up, p0 + down, p1 + down);
                        }
                        foreach (float d in new[] { -_work.Half - 0.6f, -_work.Half - 3.4f })
                        {
                            _trim.Block(
                                _work.At(s, d, (_work._crest + _high) * 0.5f - 0.5f),
                                x * 0.35f,
                                Vector3.up * ((_high - _work._crest) * 0.5f + 0.5f),
                                z * 0.3f
                            );
                        }
                    }
                    for (float s = _left - Pier; s < _right + Pier - 0.1f; s += _width + Pier)
                    {
                        float to = Mathf.Min(s + _width + Pier, _right + Pier);
                        Vector3 p = _work.At(s, 0f, _work._crest - 0.5f);
                        Vector3 q = _work.At(to, 0f, _work._crest - 0.5f);
                        Vector2 way = _work._dam.Way((s + to) * 0.5f, out _);
                        var z = new Vector3(way.y, 0f, -way.x);
                        _body.Block((p + q) * 0.5f, (q - p) * 0.5f, Vector3.up * 0.5f, z * _work.Half);
                        _trim.Block(
                            (p + q) * 0.5f + Vector3.up * (_high - _work._crest + 0.6f) - z * (_work.Half + 2f),
                            (q - p) * 0.5f,
                            Vector3.up * 0.18f,
                            z * 2f
                        );
                    }
                }

                void Gates()
                {
                    for (int k = 0; k < _bays; k++)
                    {
                        HangGate(k);
                    }
                }

                void HangGate(int k)
                {
                    float s = _left + _width * 0.5f + k * (_width + Pier);
                    Vector2 way = _work._dam.Way(s, out _);
                    Vector3 x = new Vector3(way.x, 0f, way.y);
                    Vector3 z = new Vector3(way.y, 0f, -way.x);
                    Vector3 up = Vector3.up;
                    float radius = _work._dam.gateHeight * 1.12f;
                    float axis = _sill + _work._dam.gateHeight * 0.55f;
                    float plate = -1.2f;
                    Vector3 pin = _work.At(s, plate + radius, axis);
                    Shape g = GateShape(x, z, up, radius, axis);
                    GameObject gate = _part($"Gate {k + 1}", g, _steel, true, false);
                    gate.transform.position = pin;
                    gate.isStatic = false;
                    _trim.Block(_work.At(s, -_work.Half - 2f, _high + 1.4f), x * 1.1f, up * 0.65f, z * 0.8f); // its winch
                    int turn = Mathf.Abs(k - _bays / 2) * 2 - (k > _bays / 2 ? 1 : 0); // the middle one first, then outwards (DamGate)
                    Shape run = FallingWater(s, x, z, plate);
                    GameObject sheet = _part(turn == 0 ? "Spill" : $"Spill {k + 1}", run, _water, false, false);
                    sheet.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                    sheet.isStatic = false;
                    gate.AddComponent<DamGate>().Configure(turn, x, sheet);
                }

                Shape FallingWater(float s, Vector3 x, Vector3 z, float plate)
                {
                    var run = new Shape();
                    var course = new List<float>();
                    for (float d = plate + 0.3f; d < _last; d += 1.2f)
                    {
                        course.Add(d);
                    }

                    course.Add(_last);
                    float fall = 0f;
                    Vector3 before = Vector3.zero;
                    const int Across = 7;
                    // Past the lip it flies on and falls into the river.
                    float vy = 3f;
                    float vx = 9f;
                    float lipY = Bucket(_last);
                    for (float t = 0.12f; t < 3f; t += 0.14f)
                    {
                        float y = lipY + vy * t - 4.9f * t * t;
                        course.Add(_last + vx * t);
                        if (y < _work.Ground(s, _last + vx * t) - 0.5f)
                        {
                            break;
                        }
                    }
                    for (int i = 0; i < course.Count; i++)
                    {
                        float d = course[i];
                        float t = Mathf.Max(0f, (d - _last) / vx);
                        float y =
                            d <= _last
                                ? Bucket(d) + Mathf.Lerp(0.75f, 0.32f, Mathf.InverseLerp(plate, 20f, d))
                                : lipY + 0.32f + vy * t - 4.9f * t * t;
                        float spread = 1f + t * 0.16f;
                        Vector3 c = _work.At(s, d, y);
                        if (i > 0)
                        {
                            fall += Vector3.Distance(c, before);
                        }

                        before = c;
                        float speed = Mathf.Min(14f, 4f + fall * 0.35f);
                        for (int j = 0; j < Across; j++)
                        {
                            float o = (j / (Across - 1f) - 0.5f) * _width * spread;
                            run.V.Add(c + x * o);
                            run.UV.Add(new Vector2(o, fall));
                            run.C.Add(new Color(0.12f, Mathf.Clamp01(0.6f + fall * 0.04f), 0f, 1f));
                            run.Flow.Add(new Vector2(z.x, z.z) * speed);
                            if (i + 1 < course.Count && j + 1 < Across)
                            {
                                int v = i * Across + j;
                                run.T.AddRange(new[] { v, v + 1, v + Across, v + 1, v + Across + 1, v + Across });
                            }
                        }
                    }

                    return run;
                }

                Shape GateShape(Vector3 x, Vector3 z, Vector3 up, float radius, float axis)
                {
                    var g = new Shape();
                    float lowest = Mathf.Asin((_sill - axis) / radius);
                    float top = Mathf.Asin(Mathf.Min(0.98f, (_work._full + 0.35f - axis) / radius));
                    const int Curve = 12;
                    float w = _width * 0.5f - 0.05f;
                    Vector3 On(float a, float r) => -z * (Mathf.Cos(a) * r) + up * (Mathf.Sin(a) * r);
                    for (int a = 0; a < Curve; a++)
                    {
                        float t0 = Mathf.Lerp(lowest, top, (float)a / Curve);
                        float t1 = Mathf.Lerp(lowest, top, (a + 1f) / Curve);
                        g.Quad(On(t1, radius) + x * w, On(t1, radius) - x * w, On(t0, radius) - x * w, On(t0, radius) + x * w);
                        g.Quad(
                            On(t1, radius - 0.1f) - x * w,
                            On(t1, radius - 0.1f) + x * w,
                            On(t0, radius - 0.1f) + x * w,
                            On(t0, radius - 0.1f) - x * w
                        );
                        if (a % 3 == 1)
                        {
                            Vector3 rib = On(t0, radius - 0.35f);
                            g.Block(rib, x * w, On(t0, 1f) * 0.25f, Vector3.Cross(x, On(t0, 1f)) * 0.08f);
                        }
                    }
                    foreach (float side in new[] { -0.72f, 0.72f })
                    {
                        foreach (float a in new[] { Mathf.Lerp(lowest, top, 0.22f), Mathf.Lerp(lowest, top, 0.78f) })
                        {
                            Vector3 far = On(a, radius - 0.3f) + x * (w * side);
                            Vector3 near = x * (w * side * 1.25f);
                            Vector3 dir = far - near;
                            Vector3 across = Vector3.Cross(dir.normalized, x).normalized;
                            g.Block((far + near) * 0.5f, dir * 0.5f, across * 0.2f, x * 0.16f);
                        }
                    }

                    foreach (float side in new[] { -0.8f, 0.8f })
                    {
                        Vector3 rope = On(lowest + 0.25f, radius + 0.06f) + x * (w * side);
                        g.Block(rope + up * ((_high - axis) * 0.5f), x * 0.03f, up * ((_high - axis) * 0.5f), z * 0.03f);
                    }

                    return g;
                }

                float Over(float d)
                {
                    float x = d + 1.5f;
                    float y =
                        x < 0f ? _sill - 0.07f * x * x
                        : x < Knee ? _sill - 0.052f * Mathf.Pow(x, 1.85f)
                        : _sill - _drop - (x - Knee) * _steep;
                    return Mathf.Max(_lip, y);
                }

                float Bucket(float d) => d <= _end ? Over(d) : _lip + 0.09f * (d - _end) * (d - _end);
            }
        }
    }
}
