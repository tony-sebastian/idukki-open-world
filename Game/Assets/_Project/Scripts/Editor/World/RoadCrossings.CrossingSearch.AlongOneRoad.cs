using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class RoadCrossings
    {
        sealed partial class CrossingSearch
        {
            sealed class AlongOneRoad
            {
                readonly CrossingSearch _crossingSearch;
                readonly int _ri;
                Run _r;
                int _start;
                int _last;
                float _level;
                bool _river;

                public AlongOneRoad(CrossingSearch crossingSearch, int ri)
                {
                    _crossingSearch = crossingSearch;
                    _ri = ri;
                }

                public void Run()
                {
                    Walk();
                }

                void Walk()
                {
                    _r = _crossingSearch._roads[_ri];
                    _start = -1;
                    _last = -1;
                    _level = float.MinValue;
                    _river = false;
                    for (int i = 0; i < _r.Count; i++)
                    {
                        if (!_r.Inside[i])
                        {
                            continue;
                        }

                        float best,
                            bestLevel;
                        bool bestRiver;
                        NearestWater(_crossingSearch._near, _r, i, out best, out bestLevel, out bestRiver);

                        if (best == float.MaxValue)
                        {
                            continue;
                        }

                        if (_start >= 0 && i - _last > Gap)
                        {
                            Close();
                        }

                        if (_start < 0)
                        {
                            _start = i;
                        }

                        _last = i;
                        _level = Mathf.Max(_level, bestLevel);
                        _river |= bestRiver;
                    }
                    Close();
                }

                void Close()
                {
                    if (_start >= 0)
                    {
                        int a = Mathf.Max(0, _start - 1);
                        int b = Mathf.Min(_r.Count - 1, _last + 1);
                        if (b - a >= 1 && b - a <= (_river ? MaxRiverSamples : MaxStreamSamples))
                        {
                            _crossingSearch._found.Add(
                                new Crossing
                                {
                                    Run = _ri,
                                    Start = a,
                                    End = b,
                                    WaterLevel = _level,
                                    River = _river,
                                }
                            );
                        }
                    }
                    if (_start >= 0 && _river && _last - _start + 2 > MaxRiverSamples)
                    {
                        Debug.Log(
                            $"IDUKKI_WET_ROAD {_r.Way.id} {_r.Way.name} lies in a river for {_last - _start + 1} samples near {_r.P[_start]}"
                        );
                    }

                    _start = -1;
                    _level = float.MinValue;
                    _river = false;
                }
            }
        }
    }
}
