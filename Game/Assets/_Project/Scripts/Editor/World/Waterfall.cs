using System.Collections.Generic;
using System.Linq;
using Idukki.Editor.Art;
using Idukki.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    /// <summary>
    /// The waterfall: where the stream leaves the hill it drops over a wall of rock into a pool. The ground is cut to a true wall, a face of ledged rock stands
    /// before it, the water falls in
    /// torn sheets that break up on the way down, and out of the pool stand spray and mist. Where it is, the world's data say (fall: lip and pool).
    /// </summary>
    public static class Waterfall
    {
        const float PoolRadius = 10.5f;
        const float Deep = 3.2f;
        const float WallHalf = 38f;
        const float Throw = 1.7f;
        const float Gravity = 9.81f; // Throw: metres a second at the lip

        /// <summary>The fall in the window's own metres: its lip, the way it faces, the pool's middle and both waters' levels.</summary>
        readonly struct Place
        {
            public readonly Vector2 Lip;
            public readonly Vector2 Way;
            public readonly Vector2 Pool;
            public readonly float Top;
            public readonly float Level;
            public Vector2 Side => new Vector2(-Way.y, Way.x);
            public float Tall => Top - Level;

            public Place(Vector2 lip, Vector2 way, Vector2 pool, float top, float level)
            {
                Lip = lip;
                Way = way;
                Pool = pool;
                Top = top;
                Level = level;
            }

            /// <summary>Along the fall's way from the lip, and to the side.</summary>
            public Vector2 In(Vector2 p)
            {
                Vector2 d = p - Lip;
                return new Vector2(Vector2.Dot(d, Way), Vector2.Dot(d, Side));
            }

            public Vector2 Out(float along, float side) => Lip + Way * along + Side * side;
        }

        static Place? Find(WorldBuild build)
        {
            WorldRegion world = build.Plan.Region;
            if (!world.HasFall)
            {
                return null;
            }

            Vector2 lip = build.Local(new Vector2(world.fall[0], world.fall[1]));
            Vector2 foot = build.Local(new Vector2(world.fall[3], world.fall[4]));
            float size = build.Ground.SizeX;
            if (lip.x < 50f || lip.y < 50f || lip.x > size - 50f || lip.y > size - 50f)
            {
                return null;
            }

            Vector2 way = (foot - lip).normalized;
            Vector2 middle = lip + way * (PoolRadius + 2.5f);
            float Nearest(Vector2 p, float otherwise, float reach)
            {
                float best = reach;
                float h = otherwise;
                foreach (Run w in build.Waters)
                {
                    for (int i = 0; i < w.Count; i++)
                    {
                        float d = (w.P[i] - p).magnitude;
                        if (d < best && Mathf.Abs(w.H[i] - otherwise) < 20f)
                        {
                            best = d;
                            h = w.H[i];
                        }
                    }
                }

                return h;
            }
            float top = Nearest(lip, world.fall[2], 6f);
            float level = Nearest(middle, world.fall[5], PoolRadius + 8f);
            return new Place(lip, way, middle, top, level);
        }

        /// <summary>Whether a water begins in the pool, and so has its full width from the start.</summary>
        public static bool Feeds(WorldBuild build, Vector2 start) => Find(build) is { } f && (start - f.Pool).magnitude < PoolRadius + 7f;

        // The wall bends round the pool: how far from the lip's line it stands, so far to the side.
        static float Bend(float side)
        {
            float q = Mathf.Abs(side) / 20f;
            return 1.2f + 9f * q * q;
        }

        /// <summary>The last word on the ground here: the hill whole up to the lip, a wall, and a basin for the pool.</summary>
        public static void Shape(WorldBuild build)
        {
            if (Find(build) is not { } f)
            {
                return;
            }

            HeightField g = build.Ground;
            Run above = build.Waters.OrderBy(w => w.P.Min(p => (p - f.Lip).sqrMagnitude)).First();
            float half = WorldBuild.BedHalf(above) + 1.2f;
            for (int z = 0; z < g.Res; z++)
            {
                for (int x = 0; x < g.Res; x++)
                {
                    var p = new Vector2(x * g.Cx, z * g.Cz);
                    Vector2 q = f.In(p);
                    if (q.x < -34f || q.x > 46f || Mathf.Abs(q.y) > 44f)
                    {
                        continue;
                    }

                    float wall = Bend(q.y) - 2.2f;
                    float before = build.Plan.Region.Ground(p.x + build.Shift.x, p.y + build.Shift.y);
                    if (q.x <= wall) // the hill: not worn down towards the pool, only the stream's bed in it
                    {
                        float bed = float.MaxValue;
                        float level = f.Top;
                        for (int i = 0; i < above.Count; i++)
                        {
                            float d = (above.P[i] - p).magnitude;
                            if (d < bed)
                            {
                                bed = d;
                                level = above.H[i];
                            }
                        }
                        float whole = Mathf.Max(
                            before,
                            f.Top + 0.35f + Mathf.Max(0f, Mathf.Abs(q.y) - 6f) * 0.10f - Mathf.Max(0f, -q.x - 14f)
                        );
                        float sides = Mathf.Lerp(1f, 0f, Mathf.InverseLerp(34f, 44f, Mathf.Abs(q.y))) * Mathf.InverseLerp(-34f, -26f, q.x);
                        float channel = level - 0.45f + Mathf.Max(0f, bed - half) * 0.7f;
                        g.H[z, x] = Mathf.Lerp(g.H[z, x], Mathf.Min(whole, channel), sides);
                        continue;
                    }
                    // Before the wall: the basin and what the water has washed out round it. It opens down the stream.
                    float round = (p - f.Pool).magnitude,
                        floor = round < PoolRadius + 2.5f
                            ? f.Level - Deep * Mathf.Clamp01(1.25f - round / (PoolRadius + 1f)) + 0.1f
                            : f.Level + 0.35f + (round - PoolRadius - 2.5f) * 0.55f + Mathf.Max(0f, Mathf.Abs(q.y) - 20f) * 1.1f;
                    float open = Mathf.InverseLerp(PoolRadius, PoolRadius + 18f, q.x - PoolRadius);
                    g.H[z, x] = Mathf.Min(g.H[z, x], floor + open * 12f);
                }
            }

            build.WaterNear.Stamp(f.Pool, 60f, PoolRadius + 6f);
            // nothing planted in the pool, in the spray or on the wall, and one sees the fall from down the stream
            build.SignNear.Stamp(f.Pool, PoolRadius + 8f);
            for (float s = PoolRadius * 2f; s < 58f; s += 6f)
            {
                build.SignNear.Stamp(f.Out(s, 0f), 12f);
            }

            for (float s = -WallHalf; s <= WallHalf; s += 5f)
            {
                build.HouseNear.Stamp(f.Out(Bend(s), s), 9f, -4f);
            }
        }

        public static void Create(WorldBuild build)
        {
            if (Find(build) is not { } f || !build.Owns(f.Lip))
            {
                return;
            }

            Transform root = new GameObject("Waterfall").transform;
            var rnd = new System.Random(4711);
            root.position = new Vector3(f.Pool.x, f.Level, f.Pool.y);
            Vector3 At(float along, float side, float height)
            {
                Vector2 p = f.Out(along, side);
                return new Vector3(p.x, height, p.y);
            }
            GameObject Part(string name, Mesh mesh, Material look, bool solid)
            {
                build.Meshes.Add(mesh, name);
                var go = new GameObject(name) { isStatic = true };
                go.transform.SetParent(root, true);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var draw = go.AddComponent<MeshRenderer>();
                draw.sharedMaterial = look;
                if (solid)
                {
                    go.AddComponent<MeshCollider>().sharedMesh = mesh;
                }
                else
                {
                    draw.shadowCastingMode = ShadowCastingMode.Off;
                }

                return go;
            }

            // The rock: ledges and cracks, wet and dark where the water keeps it so.
            float N(float x, float y) => Mathf.PerlinNoise(x + 57.3f, y + 11.9f) - 0.5f;
            const float Fine = 0.9f;
            int wide = Mathf.RoundToInt(2f * WallHalf / Fine);
            int tall = Mathf.Max(8, Mathf.RoundToInt((f.Tall + 4f) / Fine));
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var stone = new List<int>();
            for (int j = 0; j <= tall; j++)
            {
                for (int i = 0; i <= wide; i++)
                {
                    float side = -WallHalf + i * 2f * WallHalf / wide;
                    float up = j / (float)tall;
                    float back = Bend(side);
                    Vector2 behind = f.Out(back - 5f, side);
                    float crest = Mathf.Max(f.Level, build.Ground.Sample(behind)) + 0.05f;
                    if (Mathf.Abs(side) < 3.2f)
                    {
                        crest = Mathf.Min(crest, f.Top - 0.18f);
                    }

                    float y = Mathf.Lerp(f.Level - 3f, crest, up);
                    float layer = y / 5.5f + N(side * 0.05f, y * 0.04f) * 1.4f;
                    float step = layer - Mathf.Floor(layer);
                    float ledge = Mathf.SmoothStep(1f, 0f, step * 1.15f); // every five metres or so a bed of harder rock stands out
                    float bulge =
                        1.25f
                        + ledge * 1.0f
                        + N(side * 0.13f, y * 0.10f) * 3.0f
                        + N(side * 0.38f, y * 0.24f) * 1.3f
                        + N(side * 0.9f, y * 1.1f) * 0.55f
                        + Mathf.Max(0f, 6f - (y - f.Level)) * 0.18f;
                    bulge *= Mathf.SmoothStep(1f, 0.05f, Mathf.InverseLerp(0.90f, 1f, up));
                    if (j == tall)
                    {
                        bulge = -1.3f;
                    }

                    v.Add(At(back + Mathf.Max(bulge, j == tall ? -1.4f : -0.3f), side + N(y * 0.2f, side * 0.3f) * 0.9f, y));
                    uv.Add(new Vector2(side, y) / 5f);
                }
            }

            for (int j = 0; j < tall; j++)
            {
                for (int i = 0; i < wide; i++)
                {
                    int a = j * (wide + 1) + i;
                    int b = a + 1;
                    int c = a + wide + 1;
                    int d = c + 1;
                    stone.AddRange(new[] { a, b, c, b, d, c });
                }
            }

            var wall = new Mesh { indexFormat = IndexFormat.UInt32 };
            wall.SetVertices(v);
            wall.SetUVs(0, uv);
            wall.SetTriangles(stone, 0);
            wall.RecalculateNormals();
            if (Vector2.Dot(new Vector2(wall.normals[wall.vertexCount / 2].x, wall.normals[wall.vertexCount / 2].z), f.Way) < 0f)
            {
                stone.Reverse();
                wall.SetTriangles(stone, 0);
                wall.RecalculateNormals();
            }
            wall.RecalculateTangents();
            wall.RecalculateBounds();
            Material rock = MaterialLibrary.Pbr("M_Cliff", "RockFace", 1f, new Color(1.05f, 1.02f, 0.96f));
            Part("Rock Face", wall, rock, true);
            // Dark and mossy where the water keeps it wet, running down in streaks and fading out into the dry stone: a film over the rock, not another rock
            // beside it.
            var damp = new Mesh { indexFormat = IndexFormat.UInt32 };
            var film = new List<Vector3>();
            var tint = new List<Color>();
            Vector3[] outward = wall.normals;
            Color wet = new Color(0.36f, 0.38f, 0.35f);
            Color moss = new Color(0.62f, 0.74f, 0.52f);
            for (int k = 0; k < v.Count; k++)
            {
                float side = uv[k].x * 5f;
                float y = uv[k].y * 5f;
                float edge = 7f + N(side * 0.02f + 3f, y * 0.10f) * 5f + N(side * 0.9f, y * 0.06f) * 6f;
                float much = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(edge - 3.5f, edge + 4.5f, Mathf.Abs(side)));
                if (k > v.Count - wide - 2)
                {
                    much = 0f;
                }

                film.Add(v[k] + outward[k] * 0.02f);
                tint.Add(Color.Lerp(Color.white, Color.Lerp(moss, wet, Mathf.SmoothStep(0f, 1f, much)), Mathf.Clamp01(much * 2.2f)));
            }
            damp.SetVertices(film);
            damp.SetColors(tint);
            var over = new List<int>();
            for (int k = 0; k < stone.Count; k += 3)
            {
                if (tint[stone[k]] != Color.white || tint[stone[k + 1]] != Color.white || tint[stone[k + 2]] != Color.white)
                {
                    over.AddRange(new[] { stone[k], stone[k + 1], stone[k + 2] });
                }
            }

            damp.SetTriangles(over, 0);
            damp.RecalculateBounds();
            Part("Wet Rock", damp, MaterialLibrary.Save(new Material(Shader.Find("Idukki/WetRock")), "M_Wet_Rock"), false);

            // The water in the air: as far out as it was thrown, as low as it has fallen. Three sheets, each torn in its own way.
            var falls = new Material(Shader.Find("Idukki/Waterfall"));
            falls.SetTexture("_Patterns", MaterialLibrary.Load<Texture2D>("Assets/_Project/Art/Environment/T_Water_Patterns.png"));
            falls = MaterialLibrary.Save(falls, "M_Waterfall");
            float down = Mathf.Sqrt(2f * f.Tall / Gravity);
            for (int sheet = 0; sheet < 3; sheet++)
            {
                const int Across = 11;
                const int Rows = 48;
                var sv = new List<Vector3>();
                var suv = new List<Vector2>();
                var sc = new List<Color>();
                var st = new List<int>();
                float thrown = 0.6f + Throw * (0.80f + 0.22f * sheet);
                float half = 2.9f + 0.45f * sheet;
                float off =
                    sheet == 1 ? 0.5f
                    : sheet == 2 ? -0.7f
                    : 0f;
                for (int r = 0; r <= Rows; r++)
                {
                    float time = down * r / Rows;
                    float fallen = 0.5f * Gravity * time * time;
                    float spread = 1f + 0.42f * fallen / f.Tall;
                    for (int c = 0; c <= Across; c++)
                    {
                        float u = c * 2f / Across - 1f;
                        float bow = (1f - u * u) * 0.5f + N(u * 1.7f + sheet * 9f, r * 0.05f) * 1.3f;
                        sv.Add(
                            At(
                                -0.7f + thrown * time + bow * Mathf.Clamp01(fallen / 6f) + 0.25f * sheet,
                                off * Mathf.Clamp01(fallen / 9f) + u * half * spread,
                                f.Top + 0.06f - fallen
                            )
                        );
                        suv.Add(new Vector2(u * half + sheet * 7.3f, time));
                        sc.Add(new Color(fallen / f.Tall, 1f - Mathf.Abs(u), sheet * 0.33f, 1f));
                        if (r < Rows && c < Across)
                        {
                            int a = r * (Across + 1) + c;
                            st.AddRange(new[] { a, a + 1, a + Across + 1, a + 1, a + Across + 2, a + Across + 1 });
                        }
                    }
                }
                var m = new Mesh();
                m.SetVertices(sv);
                m.SetUVs(0, suv);
                m.SetColors(sc);
                m.SetTriangles(st, 0);
                m.RecalculateNormals();
                m.RecalculateBounds();
                Part("Falling Water", m, falls, false);
            }

            // The pool: its surface runs out from where the water strikes, white there and quiet at the rim.
            var pv = new List<Vector3> { new Vector3(f.Pool.x, f.Level, f.Pool.y) };
            var pc = new List<Color>();
            var pf = new List<Vector2>();
            var puv = new List<Vector2>();
            var pt = new List<int>();
            Vector2 strike = f.Lip + f.Way * (Throw * down);
            const int Spokes = 40;
            const int Rings = 9;
            pv.Clear();
            for (int r = 0; r <= Rings; r++)
            {
                for (int s = 0; s < Spokes; s++)
                {
                    float turn = s * 2f * Mathf.PI / Spokes;
                    Vector2 p = f.Pool + new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * ((PoolRadius + 2.2f) * r / Rings);
                    Vector2 from = p - strike;
                    float d = from.magnitude;
                    pv.Add(new Vector3(p.x, f.Level, p.y));
                    float deep = Mathf.Max(0f, f.Level - build.Ground.Sample(p));
                    pc.Add(new Color(Mathf.Clamp01(deep / 4f), Mathf.Clamp01(1.25f - d / 6.5f), 0f, 1f));
                    pf.Add(from / Mathf.Max(0.5f, d) * Mathf.Lerp(1.5f, 0.25f, Mathf.Clamp01(d / 9f)));
                    puv.Add(p);
                    if (r < Rings)
                    {
                        int a = r * Spokes + s;
                        int b = r * Spokes + (s + 1) % Spokes;
                        pt.AddRange(new[] { a, b, a + Spokes, b, b + Spokes, a + Spokes });
                    }
                }
            }

            var pool = new Mesh();
            pool.SetVertices(pv);
            pool.SetColors(pc);
            pool.SetUVs(0, puv);
            pool.SetUVs(1, pf);
            pool.SetTriangles(pt, 0);
            pool.RecalculateNormals();
            if (pool.normals[Spokes * 4].y < 0f)
            {
                pt.Reverse();
                pool.SetTriangles(pt, 0);
                pool.RecalculateNormals();
            }
            pool.RecalculateBounds();
            GameObject surface = Part("Pool", pool, Rivers.Material("M_Water_River", 6f, 0.55f, false), false);
            surface.layer = Rivers.WaterLayer;
            surface.AddComponent<WaterMap>().Configure(new[] { new Vector4(f.Pool.x, f.Level, f.Pool.y, PoolRadius + 1.5f) });

            // Spray thrown up where it strikes, and mist that hangs and drifts out over the pool.
            Vector3 foot = new Vector3(strike.x, f.Level, strike.y);
            var away = new Vector3(f.Way.x, 0f, f.Way.y);
            Particles(
                root,
                "Spray",
                "T_FX_Spray",
                foot + Vector3.up * 0.3f,
                70f,
                0.9f,
                0.5f,
                1.5f,
                away * 1.3f + Vector3.up * 5.2f,
                2.6f,
                1.1f,
                0.38f
            );
            Particles(
                root,
                "Mist",
                "T_FX_Spray",
                foot + Vector3.up * 1.5f + away,
                9f,
                5.5f,
                5f,
                9.5f,
                away * 1.5f + Vector3.up * 1.4f,
                3.6f,
                0f,
                0.085f
            );

            // Blocks that came down off the wall, round the pool.
            var stones = new List<Boulders.Boulder>();
            for (int i = 0; i < 46; i++)
            {
                float turn = (float)rnd.NextDouble() * 2f * Mathf.PI;
                float away_ = PoolRadius - 1.5f + (float)rnd.NextDouble() * 6f;
                Vector2 p = f.Pool + new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * away_;
                Vector2 q = f.In(p);
                if (q.x < Bend(q.y) + 0.5f || q.x > PoolRadius * 2f && Mathf.Abs(q.y) < 4f)
                {
                    continue;
                }

                float size = 0.35f + 1.5f * Mathf.Pow((float)rnd.NextDouble(), 2.2f);
                stones.Add(Boulders.On(build, p, size, rnd));
            }
            Boulders.Create(build, stones, "Waterfall Boulders");
            Debug.Log($"IDUKKI_WATERFALL {f.Tall:0} m high at {build.Plan.ToScene(f.Pool + build.Shift, f.Level)}");
        }

        static void Particles(
            Transform root,
            string name,
            string picture,
            Vector3 at,
            float each,
            float life,
            float small,
            float large,
            Vector3 speed,
            float wide,
            float falls,
            float seen
        )
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, true);
            go.transform.position = at;
            var p = go.AddComponent<ParticleSystem>();
            p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule m = p.main;
            m.loop = true;
            m.playOnAwake = true;
            m.prewarm = true;
            m.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life * 1.3f);
            m.startSize = new ParticleSystem.MinMaxCurve(small, large);
            m.startSpeed = 0f;
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            m.gravityModifier = falls;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.maxParticles = Mathf.CeilToInt(each * life * 1.5f);
            m.startColor = new Color(1f, 1f, 1f, seen);
            ParticleSystem.EmissionModule e = p.emission;
            e.rateOverTime = each;
            ParticleSystem.ShapeModule s = p.shape;
            s.enabled = true;
            s.shapeType = ParticleSystemShapeType.Sphere;
            s.radius = wide;
            s.radiusThickness = 1f;
            ParticleSystem.VelocityOverLifetimeModule go_ = p.velocityOverLifetime;
            go_.enabled = true;
            go_.space = ParticleSystemSimulationSpace.World;
            ParticleSystem.MinMaxCurve Between(float q) => new ParticleSystem.MinMaxCurve(q * 0.5f - 0.35f, q * 1.25f + 0.35f);
            go_.x = Between(speed.x);
            go_.y = Between(speed.y);
            go_.z = Between(speed.z);
            ParticleSystem.ColorOverLifetimeModule c = p.colorOverLifetime;
            c.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) }
            );
            c.color = g;
            ParticleSystem.SizeOverLifetimeModule z = p.sizeOverLifetime;
            z.enabled = true;
            z.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 1.7f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Rivers.Sprite("M_FX_Mist", picture);
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.maxParticleSize = 1.5f;
        }
    }
}
