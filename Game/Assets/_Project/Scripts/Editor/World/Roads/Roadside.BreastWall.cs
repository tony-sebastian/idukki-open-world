using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class Roadside
    {
        sealed class BreastWall
        {
            const float back = WallOut + 1.0f;

            // The coping: a lip towards the road, and back over the earth behind.
            const float lip = WallOut + 0.08f;
            readonly WorldBuild _build;
            readonly Transform _root;
            readonly int _a;
            readonly int _b;
            readonly float[] _high;
            readonly float[] _way;
            readonly System.Func<int, Vector2> _edge;
            readonly System.Func<int, Vector2> _outward;
            readonly System.Func<int, float> _up;
            readonly Material _rubble;
            readonly Material _cement;
            readonly Material _hole;
            Shape _shape;

            public BreastWall(
                WorldBuild build,
                Transform root,
                int a,
                int b,
                float[] high,
                float[] way,
                System.Func<int, Vector2> edge,
                System.Func<int, Vector2> outward,
                System.Func<int, float> up,
                Material rubble,
                Material cement,
                Material hole
            )
            {
                _build = build;
                _root = root;
                _a = a;
                _b = b;
                _high = high;
                _way = way;
                _edge = edge;
                _outward = outward;
                _up = up;
                _rubble = rubble;
                _cement = cement;
                _hole = hole;
            }

            public float Run()
            {
                LayFaces();
                CloseEnds();
                return WeepHoles();
            }

            void LayFaces()
            {
                _shape = new Shape();
                for (int k = _a; k < _b; k++)
                {
                    LayFace(k);
                }
            }

            void LayFace(int k)
            {
                int m = k + 1;
                float t0 = Top(k);
                float t1 = Top(m);
                float f0 = _up(k) - Foot;
                float f1 = _up(m) - Foot;
                float u0 = _way[k] / Tile;
                float u1 = _way[m] / Tile;
                Vector3 to = Back(k);
                _shape.Facing(
                    0,
                    to,
                    At(k, WallOut, f0),
                    At(k, WallOut + 0.14f, t0),
                    At(m, WallOut + 0.14f, t1),
                    At(m, WallOut, f1),
                    new Vector2(u0, 0f),
                    new Vector2(u0, (t0 - f0) / Tile),
                    new Vector2(u1, (t1 - f1) / Tile),
                    new Vector2(u1, 0f)
                );
                LayCoping(k, m, t0, t1, to);
                _shape.Facing(
                    1,
                    Vector3.up,
                    At(k, lip, t0 + 0.09f),
                    At(k, back, t0 + 0.07f),
                    At(m, back, t1 + 0.07f),
                    At(m, lip, t1 + 0.09f),
                    new Vector2(_way[k], 0f),
                    new Vector2(_way[k], 0.9f),
                    new Vector2(_way[m], 0.9f),
                    new Vector2(_way[m], 0f)
                );
                _shape.Facing(
                    1,
                    -to,
                    At(k, back, t0 + 0.07f),
                    At(k, back, t0 - 0.7f),
                    At(m, back, t1 - 0.7f),
                    At(m, back, t1 + 0.07f),
                    new Vector2(_way[k], 0f),
                    new Vector2(_way[k], 0.7f),
                    new Vector2(_way[m], 0.7f),
                    new Vector2(_way[m], 0f)
                );
            }

            void LayCoping(int k, int m, float t0, float t1, Vector3 to)
            {
                _shape.Facing(
                    1,
                    to,
                    At(k, lip, t0 - 0.02f),
                    At(k, lip, t0 + 0.09f),
                    At(m, lip, t1 + 0.09f),
                    At(m, lip, t1 - 0.02f),
                    new Vector2(_way[k], 0f),
                    new Vector2(_way[k], 0.11f),
                    new Vector2(_way[m], 0.11f),
                    new Vector2(_way[m], 0f)
                );
            }

            void CloseEnds()
            {
                foreach (int k in new[] { _a, _b })
                {
                    Vector2 o = _outward(k);
                    Vector2 d = new Vector2(o.y, -o.x);
                    int next = k == _a ? _a + 1 : _b - 1;
                    Vector2 off = _edge(k) - _edge(next);
                    if (Vector2.Dot(d, off) < 0f)
                    {
                        d = -d;
                    }

                    _shape.Facing(
                        0,
                        new Vector3(d.x, 0f, d.y),
                        At(k, WallOut, _up(k) - Foot),
                        At(k, WallOut + 0.14f, Top(k) + 0.09f),
                        At(k, WallOut + 1.0f, Top(k) + 0.07f),
                        At(k, WallOut + 1.0f, _up(k) - Foot),
                        Vector2.zero,
                        new Vector2(0f, 0.5f),
                        new Vector2(0.45f, 0.5f),
                        new Vector2(0.45f, 0f)
                    );
                }
            }

            float WeepHoles()
            {
                // Weep holes: short pipes in two rows, every couple of metres.
                float next_ = _way[_a] + 1.2f;
                int row = 0;
                for (int k = _a; k < _b; k++)
                {
                    while (next_ < _way[k + 1])
                    {
                        float t = Mathf.InverseLerp(_way[k], _way[k + 1], next_);
                        float y = Mathf.Lerp(_up(k), _up(k + 1), t) + (row++ % 2 == 0 ? 0.38f : 0.95f);
                        float top = Mathf.Lerp(Top(k), Top(k + 1), t);
                        next_ += 1.15f;
                        if (y > top - 0.25f)
                        {
                            continue;
                        }

                        float lean = Mathf.InverseLerp(_up(k) - Foot, top, y) * 0.14f - 0.006f;
                        Vector3 c = Vector3.Lerp(At(k, WallOut + lean, 0f), At(k + 1, WallOut + lean, 0f), t);
                        c.y = y;
                        Vector3 along = (At(k + 1, 0f, 0f) - At(k, 0f, 0f)).normalized * 0.04f;
                        Vector3 h = Vector3.up * 0.04f;
                        _shape.Facing(
                            2,
                            Back(k),
                            c - along - h,
                            c - along + h,
                            c + along + h,
                            c + along - h,
                            Vector2.zero,
                            Vector2.up,
                            Vector2.one,
                            Vector2.right
                        );
                    }
                }

                Put(_build, _root, "Breast Wall", _shape, true, _rubble, _cement, _hole);
                return _way[_b] - _way[_a];
            }

            Vector3 At(int k, float off, float y)
            {
                Vector2 p = _edge(k) + _outward(k) * off;
                return new Vector3(p.x, y, p.y);
            }

            Vector3 Back(int k)
            {
                Vector2 o = _outward(k);
                return new Vector3(-o.x, 0f, -o.y);
            }

            // As high as the lowest of its neighbours nearly, so that the coping runs in long lines; low at both ends.
            float Top(int k)
            {
                float h = 0f;
                int c = 0;
                for (int i = Mathf.Max(_a, k - 3); i <= Mathf.Min(_b, k + 3); i++)
                {
                    h += _high[i];
                    c++;
                }
                h /= Mathf.Max(1, c);
                return _up(k) + Mathf.Lerp(0.35f, h, Mathf.Clamp01(Mathf.Min(_way[k] - _way[_a], _way[_b] - _way[k]) / 3.5f + 0.15f));
            }
        }
    }
}
