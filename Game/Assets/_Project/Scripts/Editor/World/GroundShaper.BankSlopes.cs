using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class GroundShaper
    {
        sealed class BankSlopes
        {
            const float Reach = 26f;
            const float RiverBank = 0.95f;
            const float StreamBank = 1.15f;
            readonly WorldBuild _build;
            HeightField _ground;
            float[,] _most;

            public BankSlopes(WorldBuild build)
            {
                _build = build;
            }

            public void Run()
            {
                MeasureSlopes();
                Lower();
            }

            void MeasureSlopes()
            {
                _ground = _build.Ground;
                _most = new float[_ground.Res, _ground.Res];
            }

            void Lower()
            {
                for (int z = 0; z < _ground.Res; z++)
                {
                    for (int x = 0; x < _ground.Res; x++)
                    {
                        _most[z, x] = float.MaxValue;
                    }
                }

                foreach (Run water in _build.Waters)
                {
                    RiseFromTheBank(water);
                }
                for (int z = 0; z < _ground.Res; z++)
                {
                    for (int x = 0; x < _ground.Res; x++)
                    {
                        if (
                            _ground.H[z, x] <= _most[z, x]
                            || OnRoadBed(x, z)
                            || _build.Pad.Reaches(z, x) && _build.Pad.Distance[z, x] <= _build.Pad.Flat[z, x] + 0.6f
                        )
                        {
                            continue;
                        }

                        _ground.H[z, x] = _most[z, x];
                    }
                }
            }

            void RiseFromTheBank(World.Run water)
            {
                float least = water.Way.cls == "river" ? RiverBank : StreamBank;
                var rise = new float[water.Count];
                // As steep as it takes to come up to a road that runs close above, up to 65 degrees.
                for (int i = 0; i < water.Count; i++)
                {
                    rise[i] = least;
                    if (!water.Inside[i])
                    {
                        continue;
                    }

                    Cells(
                        i,
                        (x, z, off) =>
                        {
                            if (off > 2f && OnRoadBed(x, z))
                            {
                                rise[i] = Mathf.Max(rise[i], Mathf.Min(2.1f, (_ground.H[z, x] - water.H[i] - 0.3f) / (off - 1f)));
                            }
                        },
                        water
                    );
                }
                var even = new float[water.Count];
                for (int i = 0; i < water.Count; i++)
                {
                    float high = 0f;
                    for (int k = Mathf.Max(0, i - 3); k <= Mathf.Min(water.Count - 1, i + 3); k++)
                    {
                        high = Mathf.Max(high, rise[k]);
                    }

                    even[i] = high;
                }
                for (int i = 0; i < water.Count; i++)
                {
                    if (water.Inside[i])
                    {
                        Cells(
                            i,
                            (x, z, off) => _most[z, x] = Mathf.Min(_most[z, x], water.H[i] + 0.3f + Mathf.Max(0f, off) * even[i]),
                            water
                        );
                    }
                }
            }

            void Cells(int i, System.Action<int, int, float> each, Run water)
            {
                Vector2 p = water.P[i];
                float edge = Edge(i, water);
                float outer = edge + Reach;
                int x0 = Mathf.Max(0, Mathf.CeilToInt((p.x - outer) / _ground.Cx));
                int x1 = Mathf.Min(_ground.Res - 1, Mathf.FloorToInt((p.x + outer) / _ground.Cx));
                int z0 = Mathf.Max(0, Mathf.CeilToInt((p.y - outer) / _ground.Cz));
                int z1 = Mathf.Min(_ground.Res - 1, Mathf.FloorToInt((p.y + outer) / _ground.Cz));
                for (int z = z0; z <= z1; z++)
                {
                    for (int x = x0; x <= x1; x++)
                    {
                        float dx = x * _ground.Cx - p.x;
                        float dz = z * _ground.Cz - p.y;
                        float d = Mathf.Sqrt(dx * dx + dz * dz);
                        if (d < outer)
                        {
                            each(x, z, d - edge);
                        }
                    }
                }
            }

            static float Edge(int i, Run water) => WorldBuild.BedHalf(water, i) + WorldBuild.BankReach(water) * 0.6f;

            bool OnRoadBed(int x, int z) => _build.Road.Reaches(z, x) && _build.Road.Distance[z, x] <= _build.Road.Flat[z, x] + 0.6f;
        }
    }
}
