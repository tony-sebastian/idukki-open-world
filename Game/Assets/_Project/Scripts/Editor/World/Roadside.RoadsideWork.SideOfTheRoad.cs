using System.Linq;
using Idukki.Planning;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class Roadside
    {
        sealed partial class RoadsideWork
        {
            sealed class SideOfTheRoad
            {
                readonly RoadsideWork _roadsideWork;
                readonly Run _road;
                readonly int _start;
                readonly Vector2[] _side;
                readonly int _s;
                readonly float _half;
                readonly int _from;
                readonly int _to;
                readonly int _r;
                readonly bool _main;
                readonly int _n;
                readonly float[] _way;

                public SideOfTheRoad(
                    RoadsideWork roadsideWork,
                    Run road,
                    int start,
                    Vector2[] side,
                    int s,
                    float half,
                    int from,
                    int to,
                    int r,
                    bool main,
                    int n,
                    float[] way
                )
                {
                    _roadsideWork = roadsideWork;
                    _road = road;
                    _start = start;
                    _side = side;
                    _s = s;
                    _half = half;
                    _from = from;
                    _to = to;
                    _r = r;
                    _main = main;
                    _n = n;
                    _way = way;
                }

                public void Run()
                {
                    BuildWalls();
                    CoverTheDrain();
                }

                void BuildWalls()
                {
                    if (_main)
                    {
                        // The wall, where the hill rises beside the road: in stretches, as money for it was found.
                        BuildTheWall();
                        // The guard stones, where it falls.
                        SetTheStones();
                    }
                }

                void SetTheStones()
                {
                    var drops = new float[_n];
                    for (int k = 0; k < _n; k++)
                    {
                        if (
                            Up(k)
                                - Mathf.Min(_roadsideWork._build.Ground.Sample(Out(k, 3f)), _roadsideWork._build.Ground.Sample(Out(k, 5f)))
                                > 1.5f
                            && Up(k) - _roadsideWork._build.Ground.Sample(Out(k, StoneOut)) < 0.7f
                            && Free(k, 14f)
                        )
                        {
                            drops[k] = 1f;
                        }
                    }

                    foreach ((int a, int b) in Stretches(drops, _way, 7f))
                    {
                        _roadsideWork._stones += Stones(
                            _roadsideWork._build,
                            _roadsideWork._root,
                            a,
                            b,
                            _way,
                            k => Out(k, StoneOut),
                            k => _side[k] * _s,
                            Up,
                            _roadsideWork._white,
                            _roadsideWork._black
                        );
                    }
                }

                void BuildTheWall()
                {
                    var high = new float[_n];
                    for (int k = 0; k < _n; k++)
                    {
                        Vector2 world = Out(k, 0f) + _roadsideWork._build.Shift;
                        float rise = _roadsideWork._build.Ground.Sample(Out(k, 2.6f)) - Up(k);
                        if (rise > 0.75f && Mathf.PerlinNoise(world.x / 90f + 17f, world.y / 90f + 41f) > 0.46f && Free(k, 13f))
                        {
                            high[k] = Mathf.Clamp(_roadsideWork._build.Ground.Sample(Out(k, 2.1f)) - Up(k) + 0.35f, 0.7f, Tallest);
                        }
                    }
                    foreach ((int a, int b) in Stretches(high, _way, 10f))
                    {
                        _roadsideWork._walls += Wall(
                            _roadsideWork._build,
                            _roadsideWork._root,
                            a,
                            b,
                            high,
                            _way,
                            k => Out(k, 0f),
                            k => _side[k] * _s,
                            Up,
                            _roadsideWork._rubble,
                            _roadsideWork._cement,
                            _roadsideWork._hole
                        );
                    }
                }

                void CoverTheDrain()
                {
                    if (_roadsideWork._shops.Count > 0)
                    {
                        var near = new float[_n];
                        for (int k = 0; k < _n; k++)
                        {
                            Vector2 p = Out(k, 3f);
                            if (
                                _start + k - _from > 1
                                && _to - _start - k > 1
                                && _roadsideWork._build.OnOwnGround(_r, _start + k)
                                && _roadsideWork._shops.Any(q => (q - p).sqrMagnitude < 9f * 9f)
                                && !Beside(_roadsideWork._build, _r, Out(k, 0.5f), 0.4f)
                            )
                            {
                                near[k] = 1f;
                            }
                        }
                        foreach ((int a, int b) in Stretches(near, _way, 5f))
                        {
                            _roadsideWork._slabs += Slabs(
                                _roadsideWork._build,
                                _roadsideWork._root,
                                a,
                                b,
                                _way,
                                k => Out(k, 0f),
                                k => _side[k] * _s,
                                Up,
                                _roadsideWork._cement,
                                _roadsideWork._hole
                            );
                        }
                    }
                }

                Vector2 Out(int k, float off) => _road.P[_start + k] + _side[k] * (_s * (_half + off));

                float Up(int k) => _road.H[_start + k];

                bool Free(int k, float house)
                {
                    int i = _start + k;
                    Vector2 p = Out(k, 1f);
                    return i - _from > 2
                        && _to - i > 2
                        && _roadsideWork._build.OnOwnGround(_r, i)
                        && _roadsideWork._build.HouseNear.Distance(p) > house
                        && _roadsideWork._build.WaterNear.Distance(p) > 9f
                        && _roadsideWork._build.SignNear.Distance(p) > 5f
                        && !_roadsideWork._trail.Any(t => (t - p).sqrMagnitude < 26f * 26f)
                        && !Beside(_roadsideWork._build, _r, p, 1.4f);
                }
            }
        }
    }
}
