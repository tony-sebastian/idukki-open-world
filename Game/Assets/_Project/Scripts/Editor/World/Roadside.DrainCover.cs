using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class Roadside
    {
        sealed class DrainCover
        {
            readonly WorldBuild _build;
            readonly Transform _root;
            readonly int _a;
            readonly int _b;
            readonly float[] _way;
            readonly System.Func<int, Vector2> _edge;
            readonly System.Func<int, Vector2> _outward;
            readonly System.Func<int, float> _up;
            readonly Material _cement;
            readonly Material _hole;
            Shape _shape;

            public DrainCover(
                WorldBuild build,
                Transform root,
                int a,
                int b,
                float[] way,
                System.Func<int, Vector2> edge,
                System.Func<int, Vector2> outward,
                System.Func<int, float> up,
                Material cement,
                Material hole
            )
            {
                _build = build;
                _root = root;
                _a = a;
                _b = b;
                _way = way;
                _edge = edge;
                _outward = outward;
                _up = up;
                _cement = cement;
                _hole = hole;
            }

            public float Run()
            {
                LaySlabs();
                return Finish();
            }

            void LaySlabs()
            {
                _shape = new Shape();
                for (float s = _way[_a]; s + 1f < _way[_b]; s += 1f)
                {
                    var rnd = new System.Random(
                        unchecked(
                            Mathf.RoundToInt((At(s, 0f, 0f).x + _build.Shift.x) * 31f) * 92821
                            ^ Mathf.RoundToInt((At(s, 0f, 0f).z + _build.Shift.y) * 31f)
                        )
                    );
                    float l0 = 0.022f + 0.010f * (float)rnd.NextDouble();
                    float l1 = 0.022f + 0.010f * (float)rnd.NextDouble();
                    float u = (float)rnd.NextDouble() * 3f;
                    const float Gap = 0.018f;
                    _shape.Facing(
                        0,
                        Vector3.up,
                        At(s + Gap, SlabFrom, l0),
                        At(s + Gap, SlabTo, l0),
                        At(s + 1f - Gap, SlabTo, l1),
                        At(s + 1f - Gap, SlabFrom, l1),
                        new Vector2(u, 0f),
                        new Vector2(u, 0.4f),
                        new Vector2(u + 0.6f, 0.4f),
                        new Vector2(u + 0.6f, 0f)
                    );
                    _shape.Facing(
                        1,
                        Vector3.up,
                        At(s, SlabFrom - 0.02f, 0.012f),
                        At(s, SlabTo + 0.02f, 0.012f),
                        At(s + 1f, SlabTo + 0.02f, 0.012f),
                        At(s + 1f, SlabFrom - 0.02f, 0.012f),
                        Vector2.zero,
                        Vector2.up,
                        Vector2.one,
                        Vector2.right
                    );
                }
            }

            float Finish()
            {
                Put(_build, _root, "Covered Drain", _shape, false, _cement, _hole);
                return _way[_b] - _way[_a];
            }

            Vector3 At(float s, float off, float lift)
            {
                int k = _a;
                while (k + 1 < _b && _way[k + 1] < s)
                {
                    k++;
                }

                float t = Mathf.InverseLerp(_way[k], _way[k + 1], s);
                Vector2 p = Vector2.Lerp(_edge(k) + _outward(k) * off, _edge(k + 1) + _outward(k + 1) * off, t);
                return new Vector3(p.x, Mathf.Lerp(_up(k), _up(k + 1), t) + lift, p.y);
            }
        }
    }
}
