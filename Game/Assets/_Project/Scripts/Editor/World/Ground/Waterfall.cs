using System.Linq;
using Idukki.Planning;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    /// <summary>
    /// The waterfall: where the stream leaves the hill it drops over a wall of rock into a pool. The ground is cut to a true wall, a face of ledged rock stands
    /// before it, the water falls in
    /// torn sheets that break up on the way down, and out of the pool stand spray and mist. Where it is, the world's data say (fall: lip and pool).
    /// </summary>
    public static partial class Waterfall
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
                    ShapeAt(x, g, z, f, build, above, half);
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

        static void ShapeAt(int x, HeightField g, int z, Place f, WorldBuild build, Run above, float half)
        {
            var p = new Vector2(x * g.Cx, z * g.Cz);
            Vector2 q = f.In(p);
            if (q.x < -34f || q.x > 46f || Mathf.Abs(q.y) > 44f)
            {
                return;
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
                float whole = Mathf.Max(before, f.Top + 0.35f + Mathf.Max(0f, Mathf.Abs(q.y) - 6f) * 0.10f - Mathf.Max(0f, -q.x - 14f));
                float sides = Mathf.Lerp(1f, 0f, Mathf.InverseLerp(34f, 44f, Mathf.Abs(q.y))) * Mathf.InverseLerp(-34f, -26f, q.x);
                float channel = level - 0.45f + Mathf.Max(0f, bed - half) * 0.7f;
                g.H[z, x] = Mathf.Lerp(g.H[z, x], Mathf.Min(whole, channel), sides);
                return;
            }
            // Before the wall: the basin and what the water has washed out round it. It opens down the stream.
            float round = (p - f.Pool).magnitude;
            float floor =
                round < PoolRadius + 2.5f
                    ? f.Level - Deep * Mathf.Clamp01(1.25f - round / (PoolRadius + 1f)) + 0.1f
                    : f.Level + 0.35f + (round - PoolRadius - 2.5f) * 0.55f + Mathf.Max(0f, Mathf.Abs(q.y) - 20f) * 1.1f;
            float open = Mathf.InverseLerp(PoolRadius, PoolRadius + 18f, q.x - PoolRadius);
            g.H[z, x] = Mathf.Min(g.H[z, x], floor + open * 12f);
        }

        public static void Create(WorldBuild build)
        {
            if (Find(build) is { } f && build.Owns(f.Lip))
            {
                Stand(build, f);
            }
        }

        static void Stand(WorldBuild build, Place f) => new Fall(build, f).Run();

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
            SetTheSpray(each, life, small, large, falls, seen, p);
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
            FadeAndGrow(p);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Rivers.Sprite("M_FX_Mist", picture);
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.maxParticleSize = 1.5f;
        }

        static void FadeAndGrow(ParticleSystem p)
        {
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
        }

        static void SetTheSpray(float each, float life, float small, float large, float falls, float seen, ParticleSystem p)
        {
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
        }
    }
}
