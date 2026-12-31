using Idukki.Editor.Art;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class BuildingFactory
    {
        sealed class TerraceShape
        {
            const float y0 = 0.5f;
            const float H = 3.0f;
            readonly MeshBuilder _mb;
            readonly float _w;
            readonly float _d;
            readonly System.Random _rnd;
            readonly bool _detail;
            float _hw;
            float _hd;
            float _y1;
            float _porch;
            float _side;
            float _boxW;
            float _boxX;

            public TerraceShape(MeshBuilder mb, float W, float D, System.Random rnd, bool detail)
            {
                _mb = mb;
                _w = W;
                _d = D;
                _rnd = rnd;
                _detail = detail;
            }

            public void Run()
            {
                FloorsAndRoof();
                RailsAndDoors();
            }

            void FloorsAndRoof()
            {
                _hw = _w / 2;
                _hd = _d / 2;
                _y1 = y0 + H;
                float y2 = _y1 + 0.14f + H;
                _porch = 2.4f;
                _side = _rnd.Next(2) == 0 ? 1f : -1f;
                _boxW = _w * 0.42f;
                _boxX = _side * (_hw - _boxW * 0.5f); // one bay stands forward in the second colour
                _mb.Box(Concrete, new Vector3(0, y0 - 0.9f, _porch * 0.5f), new Vector3(_w + 0.5f, 1.8f, _d + 0.5f + _porch));
                if (_detail)
                {
                    _mb.Box(Concrete, new Vector3(-_side * _w * 0.22f, y0 - 1.1f, _hd + _porch + 0.35f), new Vector3(1.8f, 1.4f, 0.6f));
                }

                foreach ((float low, float high) in new[] { (y0, _y1), (_y1 + 0.14f, y2) })
                {
                    float h = high - low;
                    Wall(_mb, Plaster, new Vector3(_hw, low, _hd), new Vector3(-_hw, low, _hd), h);
                    Wall(_mb, Plaster, new Vector3(-_hw, low, -_hd), new Vector3(_hw, low, -_hd), h);
                    Wall(_mb, Plaster, new Vector3(_hw, low, -_hd), new Vector3(_hw, low, _hd), h);
                    Wall(_mb, Plaster, new Vector3(-_hw, low, _hd), new Vector3(-_hw, low, -_hd), h);
                }
                _mb.Box(Trim, new Vector3(_boxX, (y0 + y2) * 0.5f + 0.25f, _hd + 0.45f), new Vector3(_boxW, y2 - y0 + 0.5f, 0.9f)); // the bay
                _mb.Box(Concrete, new Vector3(0, _y1 + 0.07f, _porch * 0.5f), new Vector3(_w + 0.7f, 0.14f, _d + 0.7f + _porch));
                _mb.Box(Concrete, new Vector3(0, y2 + 0.07f, 0.3f), new Vector3(_w + 1.0f, 0.14f, _d + 1.6f)); // floor and roof slabs
                foreach (
                    (Vector3 c, Vector3 size) in new[]
                    {
                        (new Vector3(0, y2 + 0.42f, _hd + 0.95f), new Vector3(_w + 0.8f, 0.56f, 0.12f)),
                        (new Vector3(0, y2 + 0.42f, -_hd - 0.35f), new Vector3(_w + 0.8f, 0.56f, 0.12f)),
                        (new Vector3(_hw + 0.36f, y2 + 0.42f, 0.3f), new Vector3(0.12f, 0.56f, _d + 1.4f)),
                        (new Vector3(-_hw - 0.36f, y2 + 0.42f, 0.3f), new Vector3(0.12f, 0.56f, _d + 1.4f)),
                    }
                )
                {
                    _mb.Box(Plaster, c, size);
                }

                TiledRoof(y2); // the head of the stairs, and the black water tank
            }

            void TiledRoof(float y2)
            {
                if (_rnd.Next(2) == 0)
                {
                    float e = _hd + 1.5f;
                    float rise = 1.5f;
                    float ry = y2 + 0.62f;
                    Vector3 a = new(_hw + 0.7f, ry - 0.5f, e);
                    Vector3 b = new(-_hw - 0.7f, ry - 0.5f, e);
                    Vector3 c = new(-_hw - 0.7f, ry + rise, 0f);
                    Vector3 d = new(_hw + 0.7f, ry + rise, 0f);
                    Vector3 a2 = new(-_hw - 0.7f, ry - 0.5f, -e + 0.6f);
                    Vector3 b2 = new(_hw + 0.7f, ry - 0.5f, -e + 0.6f);
                    Vector3 dn = Vector3.down * 0.08f;
                    _mb.Quad(Roof, a, b, c, d);
                    _mb.Quad(Roof, a2, b2, d, c);
                    _mb.Quad(Iron, b + dn, a + dn, d + dn, c + dn);
                    _mb.Quad(Iron, b2 + dn, a2 + dn, c + dn, d + dn);
                } // many put a tiled roof over the terrace
                else if (_detail)
                {
                    _mb.Box(Plaster, new Vector3(-_side * _w * 0.28f, y2 + 1.2f, -_hd * 0.4f), new Vector3(2.2f, 2.1f, 2.6f));
                    _mb.Box(Glass, new Vector3(_side * _w * 0.2f, y2 + 0.75f, -_hd * 0.3f), new Vector3(1.2f, 1.2f, 1.2f));
                }
            }

            void RailsAndDoors()
            {
                if (!_detail)
                {
                    return;
                }

                float clear = _w - _boxW;
                for (int i = 0; i < 2; i++)
                {
                    float x = -_side * _hw + _side * (0.2f + i * (clear - 0.4f));
                    _mb.Box(Trim, new Vector3(x, (y0 + _y1) * 0.5f, _hd + _porch - 0.15f), new Vector3(0.3f, H, 0.3f));
                } // porch pillars
                float railX = -_side * (_hw - clear * 0.5f);
                float railZ = _hd + _porch + 0.1f;
                _mb.Box(Trim, new Vector3(railX, _y1 + 1.12f, railZ), new Vector3(clear, 0.1f, 0.12f));
                _mb.Box(Plaster, new Vector3(railX, _y1 + 0.3f, railZ), new Vector3(clear, 0.32f, 0.1f));
                for (int i = 0; i <= 8; i++)
                {
                    _mb.Box(Trim, new Vector3(railX - clear * 0.5f + clear * i / 8f, _y1 + 0.7f, railZ), new Vector3(0.07f, 0.8f, 0.07f));
                }

                _mb.Box(Trim, new Vector3(-_side * _hw, _y1 + 1.12f, _hd + _porch * 0.5f), new Vector3(0.12f, 0.1f, _porch));
                _mb.Box(Plaster, new Vector3(-_side * _hw, _y1 + 0.45f, _hd + _porch * 0.5f), new Vector3(0.1f, 0.62f, _porch));
                float doorX = -_side * (_hw - clear * 0.35f);
                foreach (float low in new[] { y0, _y1 + 0.14f })
                {
                    _mb.Box(Wood, new Vector3(doorX, low + 1.05f, _hd + 0.03f), new Vector3(1.05f, 2.1f, 0.07f));
                    Window(new Vector3(doorX + _side * 1.7f, low + 1.55f, _hd), Vector3.forward, 1.2f);
                    Window(new Vector3(_boxX, low + 1.55f, _hd + 0.9f), Vector3.forward, Mathf.Min(1.7f, _boxW - 0.7f));
                    foreach (float s in new[] { -1f, 1f })
                    {
                        Window(new Vector3(s * _hw, low + 1.55f, -_hd * 0.3f), Vector3.right * s, 1.2f);
                    }

                    Window(new Vector3(-_w * 0.2f, low + 1.55f, -_hd), Vector3.back, 1.2f);
                }
            }

            void Window(Vector3 at, Vector3 out_, float w)
            {
                bool x = Mathf.Abs(out_.x) > 0.5f;
                Vector3 S(float along, float up, float deep) => x ? new Vector3(deep, up, along) : new Vector3(along, up, deep);
                _mb.Box(Trim, at + out_ * 0.02f, S(w + 0.24f, 1.5f, 0.06f));
                _mb.Box(Glass, at + out_ * 0.04f, S(w, 1.26f, 0.06f));
                _mb.Box(Concrete, at + out_ * 0.28f + Vector3.up * 0.86f, S(w + 0.6f, 0.08f, 0.56f));
                for (int k = 1; k < 3; k++)
                {
                    Vector3 bar = (x ? Vector3.forward : Vector3.right) * (w * (k / 3f - 0.5f));
                    _mb.Box(Wood, at + out_ * 0.055f + bar, S(0.05f, 1.26f, 0.06f));
                }
            }
        }
    }
}
