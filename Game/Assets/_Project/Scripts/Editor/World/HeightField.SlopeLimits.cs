using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Editor.World
{
    public sealed partial class HeightField
    {
        sealed class SlopeLimits
        {
            readonly HeightField _heightField;
            readonly IEnumerable<(Vector2 p, float height, float flat)> _points;
            readonly float _cutRise;
            readonly float _fillDrop;
            readonly float _reach;
            readonly System.Func<int, int, bool> _leaveAlone;
            float[,] _ceiling;
            float[,] _floor;
            float[,] _bed;
            float[,] _nearest;

            public SlopeLimits(
                HeightField heightField,
                IEnumerable<(Vector2 p, float height, float flat)> points,
                float cutRise,
                float fillDrop,
                float reach,
                System.Func<int, int, bool> leaveAlone
            )
            {
                _heightField = heightField;
                _points = points;
                _cutRise = cutRise;
                _fillDrop = fillDrop;
                _reach = reach;
                _leaveAlone = leaveAlone;
            }

            public void Run()
            {
                Measure();
                Apply();
            }

            void Measure()
            {
                _ceiling = new float[_heightField.Res, _heightField.Res];
                _floor = new float[_heightField.Res, _heightField.Res];
                _bed = new float[_heightField.Res, _heightField.Res];
                _nearest = new float[_heightField.Res, _heightField.Res];
                for (int z = 0; z < _heightField.Res; z++)
                {
                    for (int x = 0; x < _heightField.Res; x++)
                    {
                        _ceiling[z, x] = float.MaxValue;
                        _floor[z, x] = float.MinValue;
                        _nearest[z, x] = float.MaxValue;
                    }
                }

                var all = new List<(Vector2 p, float height, float flat)>(_points);
                Strips.Bands(_heightField.Res, (first, after) =>
                {
                    foreach ((Vector2 p, float height, float flat) in all)
                    {
                        float outer = flat + _reach;
                        if ((p.y + outer) / _heightField.Cz < first - 1 || (p.y - outer) / _heightField.Cz > after + 1)
                        {
                            continue;
                        }

                        int x0 = Mathf.Max(0, Mathf.FloorToInt((p.x - outer) / _heightField.Cx));
                        int x1 = Mathf.Min(_heightField.Res - 1, Mathf.CeilToInt((p.x + outer) / _heightField.Cx));
                        int z0 = Mathf.Max(first, Mathf.FloorToInt((p.y - outer) / _heightField.Cz));
                        int z1 = Mathf.Min(after - 1, Mathf.CeilToInt((p.y + outer) / _heightField.Cz));
                        for (int z = z0; z <= z1; z++)
                        {
                            for (int x = x0; x <= x1; x++)
                            {
                                float dx = x * _heightField.Cx - p.x;
                                float dz = z * _heightField.Cz - p.y;
                                float d = Mathf.Sqrt(dx * dx + dz * dz);
                                if (d >= outer)
                                {
                                    continue;
                                }

                                if (d <= flat)
                                {
                                    if (d < _nearest[z, x])
                                    {
                                        _nearest[z, x] = d;
                                        _bed[z, x] = height;
                                    }
                                    continue;
                                }
                                float beyond = d - flat;
                                _ceiling[z, x] = Mathf.Min(_ceiling[z, x], height + beyond * _cutRise);
                                _floor[z, x] = Mathf.Max(_floor[z, x], height - beyond * _fillDrop);
                            }
                        }
                    }
                });
            }

            void Apply()
            {
                Strips.Rows(_heightField.Res, z =>
                {
                    for (int x = 0; x < _heightField.Res; x++)
                    {
                        if (_leaveAlone != null && _leaveAlone(x, z))
                        {
                            continue;
                        }

                        if (_nearest[z, x] != float.MaxValue)
                        {
                            _heightField.H[z, x] = _bed[z, x];
                            continue;
                        }
                        if (_ceiling[z, x] == float.MaxValue)
                        {
                            continue;
                        }

                        // the ceiling is applied last: lower wins
                        _heightField.H[z, x] = Mathf.Min(Mathf.Max(_heightField.H[z, x], _floor[z, x]), _ceiling[z, x]);
                    }
                });
            }
        }
    }
}
