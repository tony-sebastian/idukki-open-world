using System.Collections.Generic;
using Idukki.Editor.Art;
using Idukki.Planning;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class RoadSigns
    {
        sealed class SignBoards
        {
            const float A = 0.30f;
            const float P = 0.035f;
            readonly WorldBuild _build;
            Dictionary<string, Rect> _where;
            List<Vector3> _v;
            List<Vector3> _n;
            List<Vector2> _uv;
            List<int> _t;
            Transform _root;
            int _stood;

            public SignBoards(WorldBuild build)
            {
                _build = build;
            }

            public void Run()
            {
                GetReady();
                Stand();
                MakeMesh();
            }

            void GetReady()
            {
                Atlas atlas = ReadAtlas();
                _where = new Dictionary<string, Rect>();
                float px = 1f / atlas.size;
                foreach (Entry e in atlas.entries)
                {
                    _where[e.name] = new Rect(e.x * px, 1f - (e.y + e.h) * px, e.w * px, e.h * px);
                }

                _v = new List<Vector3>();
                _n = new List<Vector3>();
                _uv = new List<Vector2>();
                _t = new List<int>();
                _root = new GameObject("Road Signs").transform;
                _stood = 0;
            }

            void Stand()
            {
                foreach (Sign sign in _build.Plan.Signs)
                {
                    StandOne(sign);
                }
            }

            void StandOne(Sign sign)
            {
                Vector2 at = _build.Local(sign.At);
                if (!_build.Owns(at))
                {
                    return;
                }

                int cx = Mathf.RoundToInt(at.x / _build.Ground.Cx);
                int cz = Mathf.RoundToInt(at.y / _build.Ground.Cz);
                if (_build.Road.Covers(cz, cx, -0.9f) || _build.WaterNear.Distance(at) < 3f || _build.HouseNear.Distance(at) < 5f)
                {
                    return; // never on another road, in a stream or in a wall
                }

                for (float back = 0f; back < 36f; back += 3f)
                {
                    _build.SignNear.Stamp(at - sign.Way * back, 12f);
                }

                float ground = _build.Ground.Sample(at);
                var facing = new Vector3(-sign.Way.x, 0f, -sign.Way.y);
                Vector3 right = Vector3.Cross(facing, Vector3.up);
                Vector3 foot = new Vector3(at.x, ground, at.y); // right: as the driver sees the board
                float width = 0f;
                foreach (Row row in sign.Rows)
                {
                    width = Mathf.Max(width, Needs(row, _where));
                }

                width += 2f * Border + 0.1f;
                float height = sign.Rows.Count * RowHeight + 2f * Border;
                Vector3 low = foot + Vector3.up * Underside - right * (width * 0.5f);
                Plate(0f, 0f, width, height, 0.030f, _where["#white"], low, right, facing);
                Plate(
                    Border * 0.6f,
                    Border * 0.6f,
                    width - Border * 1.2f,
                    height - Border * 1.2f,
                    0.034f,
                    _where["#green"],
                    low,
                    right,
                    facing
                );
                Quad(low + facing * 0.012f, right * width, Vector3.up * height, _where["#grey"], -facing);
                for (int i = 0; i < sign.Rows.Count; i++)
                {
                    WriteRow(sign, i, height, low, right, facing, width);
                }
                foreach (float side in new[] { -0.32f, 0.32f })
                {
                    StandPost(foot, right, width, side, height, facing);
                }
                _stood++;
            }

            void WriteRow(Sign sign, int i, float height, Vector3 low, Vector3 right, Vector3 facing, float width)
            {
                Row row = sign.Rows[i];
                float y = height - Border - (i + 1) * RowHeight;
                float x = Border + 0.05f;
                Rect arrow = _where["#" + row.Turn.ToString().ToLowerInvariant()];
                Rect name = _where[row.Name];
                float tall = RowHeight * 0.86f;
                float wide = tall * name.width / name.height;
                float dy = (RowHeight - tall) * 0.5f;
                if (row.Turn != Turn.Right)
                {
                    Plate(x, y + (RowHeight - A) * 0.5f, A, A, 0.038f, arrow, low, right, facing);
                    x += A + 0.07f;
                }
                Plate(x, y + dy, wide, tall, 0.038f, name, low, right, facing);
                float end = width - Border - 0.05f;
                if (row.Turn == Turn.Right)
                {
                    end -= A;
                    Plate(end, y + (RowHeight - A) * 0.5f, A, A, 0.038f, arrow, low, right, facing);
                    end -= 0.07f;
                }
                string far = Kilometres(row.Metres);
                for (int k = far.Length - 1; k >= 0; k--)
                {
                    Rect f = _where["#" + far[k]];
                    float fh = 0.27f;
                    float fw = fh * f.width / f.height;
                    end -= fw;
                    Plate(end, y + (RowHeight - fh) * 0.5f, fw, fh, 0.038f, f, low, right, facing);
                }
            }

            void Plate(float x, float y, float w, float h, float front, Rect r, Vector3 low, Vector3 right, Vector3 facing) =>
                Quad(low + right * x + Vector3.up * y + facing * front, right * w, Vector3.up * h, r, facing);

            void StandPost(Vector3 foot, Vector3 right, float width, float side, float height, Vector3 facing)
            {
                Vector3 post = foot + right * (width * side);
                post.y = _build.Ground.Sample(new Vector2(post.x, post.z)) - 0.4f;
                float top = foot.y + Underside + height - post.y;
                foreach ((Vector3 face, Vector3 along) in new[] { (facing, right), (-facing, right), (right, facing), (-right, facing) })
                {
                    Quad(post + face * (face == facing ? 0.01f : P) - along * P, along * (2f * P), Vector3.up * top, _where["#grey"], face);
                }

                var solid = new GameObject("Sign Post") { isStatic = true };
                solid.transform.SetParent(_root, false);
                solid.transform.position = post + Vector3.up * (top * 0.5f);
                solid.AddComponent<BoxCollider>().size = new Vector3(0.09f, top, 0.09f);
            }

            void Quad(Vector3 corner, Vector3 along, Vector3 up, Rect r, Vector3 normal)
            {
                int o = _v.Count;
                _v.Add(corner);
                _v.Add(corner + up);
                _v.Add(corner + up + along);
                _v.Add(corner + along);
                _uv.Add(new Vector2(r.xMin, r.yMin));
                _uv.Add(new Vector2(r.xMin, r.yMax));
                _uv.Add(new Vector2(r.xMax, r.yMax));
                _uv.Add(new Vector2(r.xMax, r.yMin));
                for (int k = 0; k < 4; k++)
                {
                    _n.Add(normal);
                }

                _t.AddRange(
                    Vector3.Dot(Vector3.Cross(up, along), normal) > 0f
                        ? new[] { o, o + 1, o + 2, o, o + 2, o + 3 }
                        : new[] { o, o + 2, o + 1, o, o + 3, o + 2 }
                );
            }

            void MakeMesh()
            {
                if (_stood == 0)
                {
                    return;
                }

                var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.SetVertices(_v);
                mesh.SetNormals(_n);
                mesh.SetUVs(0, _uv);
                mesh.SetTriangles(_t, 0);
                mesh.RecalculateBounds();
                _build.Meshes.Add(mesh, "Signs");
                var go = new GameObject("Boards") { isStatic = true };
                go.transform.SetParent(_root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = MaterialLibrary.Plain(
                    "M_Road_Sign",
                    MaterialLibrary.Load<Texture2D>(Folder + "T_Sign_Names.png"),
                    0.42f,
                    0.35f
                );
            }
        }
    }
}
