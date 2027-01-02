using Idukki.Editor.Art;
using Idukki.Planning;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class BuildingFactory
    {
        sealed class ShopShape
        {
            const float y0 = ShopFloor;
            const float wallH = 3.2f;
            const float upperH = 2.9f;
            readonly MeshBuilder _mb;
            readonly Site _site;
            readonly int _storeys;
            readonly System.Random _rnd;
            readonly bool _detail;
            float _w;
            float _d;
            float _hw;
            float _hd;
            float _y1;
            int _bays;
            float _bw;
            float _ya;
            float _za;
            float _by;
            float _bz;

            int _sides;

            public ShopShape(MeshBuilder mb, Site site, int storeys, System.Random rnd, bool detail)
            {
                _mb = mb;
                _site = site;
                _storeys = storeys;
                _rnd = rnd;
                _detail = detail;
            }

            public void Run()
            {
                GroundFloor();
                Boards();
                UpperFloors();
                Awning();
            }

            void GroundFloor()
            {
                _w = _site.Width;
                _d = _site.Depth;
                _hw = _w / 2;
                _hd = _d / 2;
                _y1 = y0 + wallH;
                _mb.Box(Concrete, new Vector3(0, y0 - 0.9f, 0.6f), new Vector3(_w + 0.4f, 1.8f, _d + 1.6f));
                // Paint costs money: the front has it, the sides and the back are the bare cement of the day it was built, but for one row in four.
                _sides = _site.Seed % 4 == 0 ? Plaster : Concrete;
                Wall(_mb, _sides, new Vector3(-_hw, y0, -_hd), new Vector3(_hw, y0, -_hd), wallH);
                Wall(_mb, _sides, new Vector3(_hw, y0, -_hd), new Vector3(_hw, y0, _hd), wallH);
                Wall(_mb, _sides, new Vector3(-_hw, y0, _hd), new Vector3(-_hw, y0, -_hd), wallH);
                _mb.Box(Concrete, new Vector3(0, _y1 + 0.09f, 0), new Vector3(_w + 0.5f, 0.18f, _d + 0.5f));
                _mb.Box(Trim, new Vector3(0, _y1 - 0.28f, _hd + 0.04f), new Vector3(_w, 0.56f, 0.1f));
                // The same walls seen from inside, and steps up from the road: the floor is level and the road beside it is not.
                Wall(_mb, Plaster, new Vector3(_hw - 0.03f, y0, _hd), new Vector3(_hw - 0.03f, y0, -_hd), wallH);
                Wall(_mb, Plaster, new Vector3(-_hw + 0.03f, y0, -_hd), new Vector3(-_hw + 0.03f, y0, _hd), wallH);
                for (int k = 1; k <= 3; k++)
                {
                    _mb.Box(
                        Concrete,
                        new Vector3(0f, y0 - 0.18f * k - 0.5f, _hd + 1.4f + 0.13f * k),
                        new Vector3(_w + 0.4f, 1f, 0.26f * k)
                    );
                }

                _bays = _site.Trades.Length;
                _bw = _w / _bays;
                for (int i = 0; i < _bays; i++)
                {
                    LayBay(i);
                }
                // Boards over the awning, where they are read from the road: one for each shop.
                _ya = _y1 - 0.62f;
                _za = _hd + 2.1f;
                _by = _y1 + 0.16f;
                _bz = _hd + 0.36f;
            }

            void LayBay(int i)
            {
                bool open = (_site.Open >> i & 1) != 0;
                float xc = -_hw + (i + 0.5f) * _bw;
                float sh = open ? 0.24f : 2.64f;
                float half = _bw * 0.5f - 0.05f;
                float back = _hd - 3.55f;
                _mb.Box(Iron, new Vector3(xc, _y1 - 0.56f - sh / 2, _hd - 0.06f), new Vector3(_bw - 0.3f, sh, 0.05f));
                if (i > 0)
                {
                    _mb.Box(Plaster, new Vector3(-_hw + i * _bw, y0 + wallH * 0.5f, 0f), new Vector3(0.1f, wallH, _d - 0.1f));
                }

                if (!open)
                {
                    return;
                }
                // An open shop: the room is put in by Bazaar.Fit. From far off its goods are a picture on the wall.
                _mb.Quad(
                    Plaster,
                    new Vector3(xc + half, y0, back),
                    new Vector3(xc - half, y0, back),
                    new Vector3(xc - half, _y1, back),
                    new Vector3(xc + half, _y1, back)
                );
                if (!_detail)
                {
                    _mb.Picture(
                        Goods,
                        new Vector3(xc + 1.2f, y0 + 0.4f, back + 0.3f),
                        new Vector3(xc - 1.2f, y0 + 0.4f, back + 0.3f),
                        new Vector3(xc - 1.2f, y0 + 2.3f, back + 0.3f),
                        new Vector3(xc + 1.2f, y0 + 2.3f, back + 0.3f),
                        new Rect(0f, 0f, 1f, 1f)
                    );
                }
            }

            void Boards()
            {
                int boards = _bays;
                float full = _w / boards - 0.3f;
                float tall = Mathf.Min(1.05f, full / 4f);
                float wide = tall * 4f;
                for (int k = 0; k < boards; k++)
                {
                    int t = _site.Trades[k];
                    float x = (k + 0.5f - boards * 0.5f) * _w / boards;
                    _mb.Picture(
                        Board,
                        new Vector3(x + wide * 0.5f, _by, _bz),
                        new Vector3(x - wide * 0.5f, _by, _bz),
                        new Vector3(x - wide * 0.5f, _by + tall, _bz),
                        new Vector3(x + wide * 0.5f, _by + tall, _bz),
                        new Rect(t % 4 * 0.25f, 1f - (t / 4 + 1) * 0.125f, 0.25f, 0.125f)
                    );
                    if (_detail)
                    {
                        _mb.Box(Wood, new Vector3(x, _by + tall * 0.5f, _bz - 0.045f), new Vector3(wide + 0.06f, tall + 0.06f, 0.07f));
                    }
                }
            }

            void UpperFloors()
            {
                for (int f = 1; f < _storeys; f++)
                {
                    float low = _y1 + 0.18f + (f - 1) * (upperH + 0.18f);
                    float high = low + upperH;
                    float back = f == 1 ? 0f : 0f;
                    Wall(_mb, Plaster, new Vector3(_hw, low, _hd - back), new Vector3(-_hw, low, _hd - back), upperH);
                    Wall(_mb, _sides, new Vector3(-_hw, low, -_hd), new Vector3(_hw, low, -_hd), upperH);
                    Wall(_mb, _sides, new Vector3(_hw, low, -_hd), new Vector3(_hw, low, _hd), upperH);
                    Wall(_mb, _sides, new Vector3(-_hw, low, _hd), new Vector3(-_hw, low, -_hd), upperH);
                    _mb.Box(Concrete, new Vector3(0, high + 0.09f, 0.1f), new Vector3(_w + 0.6f, 0.18f, _d + 0.8f));
                    if (!_detail)
                    {
                        continue;
                    }

                    for (int i = 0; i < _bays; i++)
                    {
                        float xc = -_hw + (i + 0.5f) * _bw;
                        float wy = low + (f == 1 ? 1.95f : 1.5f);
                        float wh = f == 1 ? 1.1f : 1.3f;
                        _mb.Box(Trim, new Vector3(xc, wy, _hd + 0.02f), new Vector3(1.5f, wh + 0.2f, 0.06f));
                        _mb.Box(Glass, new Vector3(xc, wy, _hd + 0.04f), new Vector3(1.28f, wh, 0.06f));
                        _mb.Box(Concrete, new Vector3(xc, wy + wh * 0.5f + 0.2f, _hd + 0.28f), new Vector3(1.9f, 0.08f, 0.5f));
                    }
                    foreach (float x in new[] { -_hw + 0.12f, _hw - 0.12f })
                    {
                        _mb.Box(Trim, new Vector3(x, (low + high) * 0.5f, _hd + 0.05f), new Vector3(0.26f, upperH, 0.12f));
                    }
                }
                if (_storeys > 1 || _rnd.Next(3) == 0)
                {
                    float top = _storeys > 1 ? _y1 + 0.18f + (_storeys - 1) * (upperH + 0.18f) : _y1 + 0.18f;
                    if (_storeys > 1)
                    {
                        foreach (
                            (Vector3 c, Vector3 size) in new[]
                            {
                                (new Vector3(0, top + 0.35f, _hd + 0.4f), new Vector3(_w + 0.5f, 0.7f, 0.12f)),
                                (new Vector3(_hw + 0.2f, top + 0.35f, 0), new Vector3(0.12f, 0.7f, _d + 0.7f)),
                                (new Vector3(-_hw - 0.2f, top + 0.35f, 0), new Vector3(0.12f, 0.7f, _d + 0.7f)),
                            }
                        )
                        {
                            _mb.Box(Trim, c, size);
                        }
                    }
                }
            }

            void Awning()
            {
                Vector3 a = new(_hw + 0.2f, _ya - 0.5f, _za);
                Vector3 b = new(-_hw - 0.2f, _ya - 0.5f, _za);
                Vector3 c0 = new(-_hw - 0.2f, _ya, _hd);
                Vector3 d = new(_hw + 0.2f, _ya, _hd);
                Vector3 dn = Vector3.down * 0.03f;
                _mb.Quad(Iron, a, b, c0, d);
                if (!_detail)
                {
                    return;
                }

                _mb.Quad(Iron, b + dn, a + dn, d + dn, c0 + dn);
                for (int i = 0; i <= _bays; i++)
                {
                    _mb.Box(Trim, new Vector3(-_hw + i * _bw, y0 + wallH / 2, _hd - 0.05f), new Vector3(0.3f, wallH, 0.3f));
                }

                for (int i = 0; i <= _bays; i++)
                {
                    _mb.Box(
                        Iron,
                        new Vector3(-_hw + i * _bw, (y0 + _ya - 0.5f) / 2 - 0.3f, _za - 0.12f),
                        new Vector3(0.07f, _ya - 0.5f - y0 + 0.6f, 0.07f)
                    );
                }
            }
        }
    }
}
