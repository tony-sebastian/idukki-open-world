using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class FarTreeBaker
    {
        sealed class OneView
        {
            readonly int _view;
            readonly int _large;
            readonly Color32[] _c;
            readonly Color32[] _f;
            readonly Color32[] _c1;
            readonly Color32[] _f1;
            int _x0;
            int _y0;
            int _steps;
            float[][] _level;

            public OneView(int view, int large, Color32[] c, Color32[] f, Color32[] c1, Color32[] f1)
            {
                _view = view;
                _large = large;
                _c = c;
                _f = f;
                _c1 = c1;
                _f1 = f1;
            }

            public void Run()
            {
                AddUp();
                Write();
            }

            void AddUp()
            {
                _x0 = _view % Views * Cell;
                _y0 = _view / Views * Cell;
                _steps = 0;
                while (1 << _steps < Cell)
                {
                    _steps++;
                }

                _level = new float[_steps + 1][]; // each point: red, green, blue, facing x y z, depth, cover
                _level[0] = new float[Cell * Cell * 8];
                for (int y = 0; y < Cell; y++)
                {
                    for (int x = 0; x < Cell; x++)
                    {
                        int at = (y * Cell + x) * 8;
                        float[] sum = _level[0];
                        for (int k = 0; k < Finer * Finer; k++)
                        {
                            int from = ((_y0 + y) * Finer + k / Finer) * _large + (_x0 + x) * Finer + k % Finer;
                            Color32 p = _c[from];
                            if (p.a < 128)
                            {
                                continue;
                            }

                            Color32 q = _f[from];
                            sum[at] += p.r;
                            sum[at + 1] += p.g;
                            sum[at + 2] += p.b;
                            sum[at + 3] += q.r;
                            sum[at + 4] += q.g;
                            sum[at + 5] += q.b;
                            sum[at + 6] += q.a;
                            sum[at + 7] += 1f;
                        }
                    }
                }

                for (int s = 1; s <= _steps; s++)
                {
                    int n = Cell >> s;
                    _level[s] = new float[n * n * 8];
                    for (int y = 0; y < n * 2; y++)
                    {
                        for (int x = 0; x < n * 2; x++)
                        {
                            for (int k = 0; k < 8; k++)
                            {
                                _level[s][((y >> 1) * n + (x >> 1)) * 8 + k] += _level[s - 1][(y * n * 2 + x) * 8 + k];
                            }
                        }
                    }
                }
            }

            void Write()
            {
                var mean = new float[7];
                for (int y = 0; y < Cell; y++)
                {
                    for (int x = 0; x < Cell; x++)
                    {
                        WritePoint(y, x, mean);
                    }
                }
            }

            void WritePoint(int y, int x, float[] mean)
            {
                int at = (y * Cell + x) * 8;
                float cover = _level[0][at + 7];
                float shade;
                if (cover > 0f)
                {
                    for (int k = 0; k < 7; k++)
                    {
                        mean[k] = _level[0][at + k] / cover;
                    }

                    float leaf = About(2, x, y, 6) - mean[6];
                    float near = About(4, x, y, 6) - mean[6];
                    float wider = About(5, x, y, 6) - mean[6];
                    float deep = Mathf.Max(near, wider * 0.8f) / 255f;
                    shade = 1.05f - 0.36f * Mathf.Clamp01(deep * 9f) - 0.30f * Mathf.Clamp01(leaf / 255f * 16f);
                }
                else
                {
                    int s = 1;
                    while (s < _steps && About(s, x, y, 0) < 0f)
                    {
                        s++;
                    }

                    for (int k = 0; k < 7; k++)
                    {
                        mean[k] = Mathf.Max(0f, About(s, x, y, k));
                    }

                    shade = 0.85f;
                }
                _c1[(_y0 + y) * Whole + _x0 + x] = new Color32(
                    (byte)Mathf.Min(255f, mean[0] * shade),
                    (byte)Mathf.Min(255f, mean[1] * shade),
                    (byte)Mathf.Min(255f, mean[2] * shade),
                    (byte)(cover * 255f / (Finer * Finer))
                );
                if ((x & 1) == 0 && (y & 1) == 0)
                {
                    if (_level[1][((y >> 1) * (Cell / 2) + (x >> 1)) * 8 + 7] > 0f)
                    {
                        for (int k = 3; k < 7; k++)
                        {
                            int l1 = ((y >> 1) * (Cell / 2) + (x >> 1)) * 8;
                            mean[k] = _level[1][l1 + k] / _level[1][l1 + 7];
                        }
                    }

                    _f1[(_y0 + y) / 2 * (Whole / 2) + (_x0 + x) / 2] = new Color32(
                        (byte)mean[3],
                        (byte)mean[4],
                        (byte)mean[5],
                        (byte)mean[6]
                    );
                }
            }

            float About(int s, float x, float y, int k) // the mean of what is there, smoothly between the points of a coarser step
            {
                int n = Cell >> s;
                float u = Mathf.Clamp((x + 0.5f) / (1 << s) - 0.5f, 0f, n - 1f);
                float v = Mathf.Clamp((y + 0.5f) / (1 << s) - 0.5f, 0f, n - 1f);
                int i = (int)u;
                int j = (int)v;
                int i1 = Mathf.Min(i + 1, n - 1);
                int j1 = Mathf.Min(j + 1, n - 1);
                u -= i;
                v -= j;
                float[] l = _level[s];
                float Mix(int q) =>
                    Mathf.Lerp(
                        Mathf.Lerp(l[(j * n + i) * 8 + q], l[(j * n + i1) * 8 + q], u),
                        Mathf.Lerp(l[(j1 * n + i) * 8 + q], l[(j1 * n + i1) * 8 + q], u),
                        v
                    );
                float cover = Mix(7);
                return cover > 0f ? Mix(k) / cover : -1f;
            }
        }
    }
}
