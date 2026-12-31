using Idukki.Editor.Art;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class BuildingFactory
    {
        sealed class HouseShape
        {
            const float y0 = 0.5f;
            const float vd = 2.3f;
            readonly MeshBuilder _mb;
            readonly float _w;
            readonly float _d;
            readonly System.Random _rnd;
            readonly bool _detail;
            float _y1;
            float _hw;
            float _hd;
            float _ex;
            Vector3 _dn;
            float _vh;
            float _vl;
            float _vz;

            public HouseShape(MeshBuilder mb, float W, float D, System.Random rnd, bool detail)
            {
                _mb = mb;
                _w = W;
                _d = D;
                _rnd = rnd;
                _detail = detail;
            }

            public void Run()
            {
                WallsAndRoof();
                TrimAndVerandah();
                PillarsAndDoor();
            }

            void WallsAndRoof()
            {
                const float wallH = 3.0f;
                const float over = 0.65f;
                _y1 = y0 + wallH;
                _hw = _w / 2;
                _hd = _d / 2;
                float pitch = Mathf.Tan(27f * Mathf.Deg2Rad);
                _mb.Box(Concrete, new Vector3(0, y0 - 0.9f, 0), new Vector3(_w + 0.5f, 1.8f, _d + 0.5f));
                _mb.Box(Concrete, new Vector3(0, y0 - 0.9f, _hd + vd / 2), new Vector3(_w + 0.5f, 1.8f, vd));
                _mb.Box(Concrete, new Vector3(0, y0 - 1.1f, _hd + vd + 0.35f), new Vector3(1.6f, 1.4f, 0.5f)); // front step
                Wall(_mb, Plaster, new Vector3(_hw, y0, _hd), new Vector3(-_hw, y0, _hd), wallH);
                Wall(_mb, Plaster, new Vector3(-_hw, y0, -_hd), new Vector3(_hw, y0, -_hd), wallH);
                Wall(_mb, Plaster, new Vector3(_hw, y0, -_hd), new Vector3(_hw, y0, _hd), wallH);
                Wall(_mb, Plaster, new Vector3(-_hw, y0, _hd), new Vector3(-_hw, y0, -_hd), wallH);
                float eave = _y1 - over * pitch;
                float ridge = _y1 + _hd * pitch;
                _ex = _hw + 0.45f;
                float ez = _hd + over;
                Vector3 fa = new(_ex, eave, ez);
                Vector3 fb = new(-_ex, eave, ez);
                Vector3 fc = new(-_ex, ridge, 0);
                Vector3 fd = new(_ex, ridge, 0);
                Vector3 ba = new(-_ex, eave, -ez);
                Vector3 bb = new(_ex, eave, -ez);
                _mb.Quad(Roof, fa, fb, fc, fd);
                _mb.Quad(Roof, ba, bb, fd, fc);
                _dn = Vector3.down * 0.09f;
                _mb.Quad(Wood, fb + _dn, fa + _dn, fd + _dn, fc + _dn);
                _mb.Quad(Wood, bb + _dn, ba + _dn, fc + _dn, fd + _dn);
                _mb.Tri(Plaster, new Vector3(_hw, _y1, -_hd), new Vector3(_hw, _y1, _hd), new Vector3(_hw, ridge - 0.05f, 0));
                _mb.Tri(Plaster, new Vector3(-_hw, _y1, _hd), new Vector3(-_hw, _y1, -_hd), new Vector3(-_hw, ridge - 0.05f, 0));
            }

            void TrimAndVerandah()
            {
                if (_detail)
                {
                    foreach (float z in new[] { _hd + 0.012f, -_hd - 0.012f })
                    {
                        _mb.Box(Trim, new Vector3(0, y0 + 0.32f, z), new Vector3(_w + 0.02f, 0.64f, 0.03f));
                    }
                }

                if (_detail)
                {
                    foreach (float x in new[] { _hw + 0.012f, -_hw - 0.012f })
                    {
                        // the dark band at the foot of the walls, against splashing rain
                        _mb.Box(Trim, new Vector3(x, y0 + 0.32f, 0), new Vector3(0.03f, 0.64f, _d));
                    }
                }
                // verandah: lean-to roof on square pillars
                _vh = _y1 - 0.25f;
                _vl = _vh - 0.80f;
                _vz = _hd + vd + 0.45f;
                Vector3 va = new(_ex, _vl, _vz);
                Vector3 vb = new(-_ex, _vl, _vz);
                Vector3 vc = new(-_ex, _vh, _hd);
                Vector3 vdd = new(_ex, _vh, _hd);
                _mb.Quad(Roof, va, vb, vc, vdd);
                _mb.Quad(Wood, vb + _dn, va + _dn, vdd + _dn, vc + _dn);
            }

            void PillarsAndDoor()
            {
                if (!_detail)
                {
                    return;
                }

                int pillars = _w > 9f ? 4 : 3;
                float pz = _hd + vd - 0.2f;
                float ptop = Mathf.Lerp(_vh, _vl, (pz - _hd) / (_vz - _hd)) - 0.08f;
                for (int i = 0; i < pillars; i++)
                {
                    float x = Mathf.Lerp(-_hw + 0.25f, _hw - 0.25f, i / (float)(pillars - 1));
                    _mb.Box(Trim, new Vector3(x, (y0 + ptop) / 2, pz), new Vector3(0.26f, ptop - y0, 0.26f));
                    if (i > 0 && i != pillars / 2)
                    {
                        _mb.Box(
                            Plaster,
                            new Vector3(x - (_w - 0.5f) / (pillars - 1) * 0.5f, y0 + 0.3f, pz),
                            new Vector3((_w - 0.5f) / (pillars - 1) - 0.26f, 0.6f, 0.14f)
                        );
                    }
                } // the low wall people sit on, open where the step is
                float doorX = (_rnd.Next(3) - 1) * _w * 0.12f;
                _mb.Box(Wood, new Vector3(doorX, y0 + 1.05f, _hd + 0.03f), new Vector3(1.0f, 2.1f, 0.07f));
                foreach (float s in new[] { -1f, 1f })
                {
                    float wx = s * _w * 0.31f;
                    _mb.Box(Wood, new Vector3(wx, y0 + 1.6f, _hd + 0.03f), new Vector3(1.25f, 1.3f, 0.07f));
                    _mb.Box(Glass, new Vector3(wx, y0 + 1.6f, _hd + 0.05f), new Vector3(1.03f, 1.08f, 0.06f));
                    _mb.Box(Wood, new Vector3(s * (_hw + 0.03f), y0 + 1.6f, 0), new Vector3(0.07f, 1.3f, 1.25f));
                    _mb.Box(Glass, new Vector3(s * (_hw + 0.05f), y0 + 1.6f, 0), new Vector3(0.06f, 1.08f, 1.03f));
                }
            }
        }
    }
}
