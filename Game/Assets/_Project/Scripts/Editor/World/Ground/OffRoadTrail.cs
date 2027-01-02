using System.Collections.Generic;
using Idukki.Editor.Art;
using Idukki.Planning;
using OpenWorld.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Builds the off-road track as <see cref="Track"/> has it. The ground is a mesh of its own, a point every quarter of a metre, because the terrain's two
    /// metres cannot hold a rut.
    /// </summary>
    public sealed class OffRoadTrail
    {
        const float Chunk = 40f;
        readonly Track _track;

        public OffRoadTrail(Track track) => _track = track;

        public void Create(WorldBuild build)
        {
            Transform root = new GameObject("Off-road Track").transform;
            var skin = new Material(Shader.Find("OpenWorld/Trail"));
            Set("_Earth", "Laterite", skin);
            Set("_Mud", "MudSeedlings", skin);
            Set("_Rock", "RockFace", skin);
            Set("_Gravel", "DirtRoad", skin);
            Set("_Grass", "LeafLitter", skin);
            skin = MaterialLibrary.Save(skin, "M_Trail");
            Material water = Rivers.Material("M_Water_Puddle", 2.5f, 0.12f, true);
            int per = Mathf.RoundToInt(Chunk / Track.Along);
            int number = 0;
            int to;
            for (int from = 0; from < _track.P.Count - 1; from = to)
            {
                to = Mathf.Min(_track.P.Count - 1, from + per);
                if (_track.P.Count - 1 - to < per / 3)
                {
                    to = _track.P.Count - 1;
                }

                number = LayTrack(build, root, skin, number, to, from);
            }
            // Water stands in the holes of the mud.
            foreach (var (s, u, r) in _track.Pools)
            {
                FillPuddle(s, u, r, build, root, water);
            }
            ScatterStones(build);
            Board(build, root);
            NameThePlace(root);
        }

        int LayTrack(WorldBuild build, Transform root, Material skin, int number, int to, int from)
        {
            Vector2 mid = _track.P[(from + to) / 2];
            var origin = new Vector3(mid.x, _track.H[(from + to) / 2], mid.y);
            var go = new GameObject($"Track {++number}") { isStatic = true };
            go.transform.SetParent(root, false);
            go.transform.position = origin;
            var lods = new List<LOD>();
            foreach ((int step, int across, float until) in new[] { (1, 30, 0.10f), (4, 10, 0.012f) })
            {
                Mesh mesh = Piece(build, from, to, step, across, origin);
                build.Meshes.Add(mesh, "Track");
                var part = new GameObject("LOD" + lods.Count) { isStatic = true };
                part.transform.SetParent(go.transform, false);
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                var draw = part.AddComponent<MeshRenderer>();
                draw.sharedMaterial = skin;
                draw.shadowCastingMode = ShadowCastingMode.Off;
                lods.Add(new LOD(until, new Renderer[] { draw }));
                if (lods.Count == 1)
                {
                    go.AddComponent<MeshCollider>().sharedMesh = mesh;
                }
            }
            var group = go.AddComponent<LODGroup>();
            group.SetLODs(lods.ToArray());
            group.RecalculateBounds();
            var line = new List<Vector3>();
            var grip = new List<float>();
            var soft = new List<float>();
            var wet = new List<float>();
            for (int i = from; i <= to; i += 2)
            {
                (float g, float q, float m) = _track.Holds(_track.S[i]);
                line.Add(new Vector3(_track.P[i].x, _track.H[i], _track.P[i].y) - origin);
                grip.Add(g);
                soft.Add(q);
                wet.Add(m);
            }
            go.AddComponent<TrailSurface>().Configure(line.ToArray(), grip.ToArray(), soft.ToArray(), wet.ToArray());
            return number;
        }

        void NameThePlace(Transform root)
        {
            var place = new GameObject("Off-road Track Start");
            place.transform.SetParent(root, false);
            place.transform.position = new Vector3(_track.P[0].x, _track.H[0], _track.P[0].y);
            var name = place.AddComponent<WorldPlace>();
            name.DisplayName = "Off-road Track";
            name.Kind = "attraction";
        }

        void ScatterStones(WorldBuild build)
        {
            var stones = new List<Boulders.Boulder>();
            var rnd = new System.Random(Track.Seed);
            for (float s = 14f; s < _track.Length - 14f; s += 1.6f)
            {
                int i = _track.Index(s);
                Track.Stretch t = _track.Stretches.Find(q => s >= q.From && s < q.To);
                bool rocky = t != null && t.What is Track.Kind.Rocks or Track.Kind.Ledges or Track.Kind.Loose or Track.Kind.Ford;
                for (int k = 0; k < (rocky ? 4 : 2); k++)
                {
                    stones.Add(
                        Boulders.On(
                            build,
                            _track.P[i] + _track.Side(i) * ((float)rnd.NextDouble() * 2f - 1f) * (Track.Half + 1.4f),
                            0.07f + 0.13f * (float)rnd.NextDouble(),
                            rnd
                        )
                    );
                }

                if (rnd.NextDouble() > (rocky ? 0.75 : 0.22))
                {
                    continue;
                }

                float size = 0.25f + 1.3f * Mathf.Pow((float)rnd.NextDouble(), 2.4f);
                float off = (Track.Half + 0.25f + size * 0.5f + 1.6f * (float)rnd.NextDouble()) * (rnd.NextDouble() < 0.5 ? -1f : 1f);
                stones.Add(Boulders.On(build, _track.P[i] + _track.Side(i) * off, size, rnd));
            }
            Boulders.Create(build, stones, "Track Boulders");
        }

        void FillPuddle(float s, float u, float r, WorldBuild build, Transform root, Material water)
        {
            int i = _track.Index(s);
            Vector2 side = _track.Side(i);
            Vector2 c = _track.P[i] + side * u;
            float slope = Mathf.Abs(_track.H[_track.Index(s + 2f)] - _track.H[_track.Index(s - 2f)]) / 4f;
            if (slope > 0.07f)
            {
                return;
            }

            float level = _track.H[i] - 0.17f;
            var v = new List<Vector3> { new Vector3(c.x, level, c.y) };
            var t = new List<int>();
            const int Seg = 18;
            for (int k = 0; k < Seg; k++)
            {
                float a = k * 2f * Mathf.PI / Seg;
                v.Add(new Vector3(c.x + Mathf.Cos(a) * r * 1.25f, level, c.y + Mathf.Sin(a) * r * 1.25f));
                t.AddRange(new[] { 0, 1 + (k + 1) % Seg, 1 + k });
            }
            var m = new Mesh();
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            build.Meshes.Add(m, "Puddle");
            var go = new GameObject("Puddle") { isStatic = true };
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var draw = go.AddComponent<MeshRenderer>();
            draw.sharedMaterial = water;
            draw.shadowCastingMode = ShadowCastingMode.Off;
        }

        static void Set(string slot, string set, Material skin)
        {
            string b = MaterialLibrary.PolyHaven + set + "/T_" + set;
            skin.SetTexture(slot, MaterialLibrary.Load<Texture2D>(b + "_Albedo.jpg"));
            skin.SetTexture(slot + "N", MaterialLibrary.Load<Texture2D>(b + "_Normal.jpg"));
        }

        Mesh Piece(WorldBuild build, int from, int to, int step, int across, Vector3 origin)
        {
            var rows = new List<int>();
            for (int i = from; i < to; i += step)
            {
                rows.Add(i);
            }

            rows.Add(to);
            int w = across + 1;
            var v = new Vector3[rows.Count * w];
            var uv = new Vector2[v.Length];
            var c = new Color[v.Length];
            var green = new Vector2[v.Length];
            var t = new List<int>();
            for (int r = 0; r < rows.Count; r++)
            {
                LayRow(rows, r, w, across, build, v, origin, uv, green, c, t);
            }
            var m = new Mesh
            {
                indexFormat = v.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16,
                vertices = v,
                uv = uv,
                uv2 = green,
                colors = c,
            };
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            if (m.normals[m.normals.Length / 2].y < 0f)
            {
                t.Reverse();
                m.SetTriangles(t, 0);
                m.RecalculateNormals();
            }
            m.RecalculateBounds();
            return m;
        }

        void LayRow(
            List<int> rows,
            int r,
            int w,
            int across,
            WorldBuild build,
            Vector3[] v,
            Vector3 origin,
            Vector2[] uv,
            Vector2[] green,
            Color[] c,
            List<int> t
        )
        {
            int i = rows[r];
            Vector2 side = _track.Side(i);
            for (int k = 0; k < w; k++)
            {
                float q = k * 2f / across - 1f;
                float u = q * Track.Edge;
                Vector2 p = _track.P[i] + side * u;
                Track.Bit b = _track.Look(_track.S[i], u);
                float out_ = Mathf.SmoothStep(0f, 1f, (Mathf.Abs(u) - Track.Ragged(_track.S[i], u)) / (Track.Edge - Track.Half));
                float end = Mathf.Clamp01((Mathf.Min(_track.S[i], _track.Length - _track.S[i]) - 3f) / 5f);
                float ground = build.Ground.Sample(p) - 0.07f;
                if (end < 1f)
                {
                    ground = Mathf.Lerp(_track.H[i] - 0.10f, ground, end);
                }

                float h = Mathf.Lerp(_track.H[i] + b.H, ground, out_);
                if (_track.S[i] < 3f || _track.Length - _track.S[i] < 3f)
                {
                    h = _track.H[i] - 0.05f;
                }

                if (Mathf.Min(_track.S[i], _track.Length - _track.S[i]) < 14f)
                {
                    h = Mathf.Min(h, UnderTheTar(build, p));
                }

                int o = r * w + k;
                v[o] = new Vector3(p.x, h, p.y) - origin;
                uv[o] = p;
                {
                    Track.Stretch here = _track.Stretches.Find(z => _track.S[i] >= z.From && _track.S[i] < z.To);
                    green[o] = new Vector2(Track.Green(here?.What ?? Track.Kind.Earth, _track.S[i], u) * end, 0f);
                }
                c[o] = new Color(b.Mud * (1f - out_), b.Rock * (1f - out_ * 0.6f), Mathf.Lerp(b.Gravel, 0.15f, out_), b.Wet * (1f - out_));
                if (r + 1 < rows.Count && k + 1 < w)
                {
                    t.AddRange(new[] { o, o + 1, o + w, o + 1, o + w + 1, o + w });
                }
            }
        }

        // Where the track leaves a road the tar lies on top of it: under the tar it dives away, and beside it the earth comes up to the edge and no higher.
        static float UnderTheTar(WorldBuild build, Vector2 p)
        {
            float most = float.MaxValue;
            foreach (Run r in build.Roads)
            {
                for (int i = 0; i + 1 < r.Count; i++)
                {
                    if ((r.P[i] - p).sqrMagnitude > 64f)
                    {
                        continue;
                    }

                    Vector2 ab = r.P[i + 1] - r.P[i];
                    float t = Mathf.Clamp01(Vector2.Dot(p - r.P[i], ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                    float off = (r.P[i] + ab * t - p).magnitude - r.Way.width * 0.5f;
                    float top = Mathf.Lerp(r.H[i], r.H[i + 1], t);
                    if (off < 1.5f)
                    {
                        most = Mathf.Min(most, off < 0.1f ? top - 0.12f : top - 0.03f + (off - 0.1f) * 0.2f);
                    }
                }
            }

            return most;
        }

        // The board where it begins, facing the road, on two posts.
        void Board(WorldBuild build, Transform root)
        {
            int i = _track.Index(9f);
            Vector2 side = _track.Side(i);
            Vector2 at = _track.P[i] + side * (Track.Edge + 0.9f);
            Vector2 way = new Vector2(side.y, -side.x);
            var foot = new Vector3(at.x, build.Ground.Sample(at), at.y);
            var face = -new Vector3(way.x, 0f, way.y);
            if (Vector2.Dot(_track.P[0] - _track.P[i], new Vector2(face.x, face.z)) < 0f)
            {
                face = -face;
            }

            var go = new GameObject("Off-road Track Board") { isStatic = true };
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(foot, Quaternion.LookRotation(-face));
            var wood = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            wood.SetTexture("_BaseMap", MaterialLibrary.Load<Texture2D>("Assets/_Project/Art/Signs/T_Trail_Sign.png"));
            wood.SetFloat("_Smoothness", 0.2f);
            wood = MaterialLibrary.Save(wood, "M_Trail_Sign");
            var m = new Mesh
            {
                vertices = new[]
                {
                    new Vector3(-0.8f, 1.1f, 0f),
                    new Vector3(-0.8f, 2.1f, 0f),
                    new Vector3(0.8f, 2.1f, 0f),
                    new Vector3(0.8f, 1.1f, 0f),
                },
                uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) },
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
            };
            m.RecalculateNormals();
            m.RecalculateTangents();
            build.Meshes.Add(m, "Board");
            go.AddComponent<MeshFilter>().sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterial = wood;
            Material bark = MaterialLibrary.Plain("M_Trail_Post", new Color(0.23f, 0.15f, 0.09f), 0.15f);
            void Post(Vector3 p, Vector3 s)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.isStatic = true;
                g.name = "Post";
                g.transform.SetParent(go.transform, false);
                g.transform.localPosition = p;
                g.transform.localScale = s;
                g.GetComponent<MeshRenderer>().sharedMaterial = bark;
            }
            Post(new Vector3(-0.7f, 0.9f, 0.07f), new Vector3(0.11f, 2.6f, 0.11f));
            Post(new Vector3(0.7f, 0.9f, 0.07f), new Vector3(0.11f, 2.6f, 0.11f));
            Post(new Vector3(0f, 1.6f, 0.025f), new Vector3(1.62f, 1.02f, 0.03f));
        }
    }
}
