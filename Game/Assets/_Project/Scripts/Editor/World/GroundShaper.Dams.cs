using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class GroundShaper
    {
        // The ten-metre heights round a dam's wall are a smear between the lake's bed and the valley. The wall is put on clean ground: the valley
        // floor runs level up to its foot, the lake is deep before it, and nothing grows or is built where it stands.
        static void StandDamsClear(WorldBuild build)
        {
            WorldRegion world = build.Plan.Region;
            if (world.dams == null)
            {
                return;
            }

            HeightField ground = build.Ground;
            foreach (Dam dam in world.dams)
            {
                StandClear(dam, build, ground, world);
            }
        }

        static void StandClear(Dam dam, WorldBuild build, HeightField ground, WorldRegion world)
        {
            float length = dam.Length;
            float reach = length * 0.5f + dam.toe + 60f;
            Vector2 mid = build.Local(dam.Point(length * 0.5f, 0f));
            if (mid.x < -reach || mid.y < -reach || mid.x > ground.SizeX + reach || mid.y > ground.SizeZ + reach)
            {
                return;
            }

            var floor = new float[Mathf.CeilToInt(length / 4f) + 1];
            LowestAlong(dam, world, length, floor);
            Vector2 lake = dam.Point(length * 0.5f, -30f);
            float belly = dam.kind == "arch" ? -23f : 0f;
            float level = world.Lakes.Level(lake.x, lake.y) ?? dam.full - world.minHeight;
            for (int z = 0; z < ground.Res; z++)
            {
                for (int x = 0; x < ground.Res; x++)
                {
                    var here = new Vector2(x * ground.Cx, z * ground.Cz);
                    if (Mathf.Abs(here.x - mid.x) > reach || Mathf.Abs(here.y - mid.y) > reach)
                    {
                        continue;
                    }

                    dam.Place(here + build.Shift, out float s, out float d);
                    if (s < 0f || s > length)
                    {
                        continue;
                    }

                    float side = Mathf.Min(s, length - s);
                    if (d >= belly && d <= dam.toe)
                    {
                        float at = s / 4f;
                        int i = Mathf.Min((int)at, floor.Length - 2);
                        ground.H[z, x] = Mathf.Min(ground.H[z, x], Mathf.Lerp(floor[i], floor[i + 1], at - i) + (dam.toe - d) * 0.03f);
                    }
                    else if (d < belly && d > -34f)
                    {
                        ground.H[z, x] = Mathf.Min(ground.H[z, x], level - Mathf.Min(15f, side * 0.45f) * Mathf.Clamp01((d + 34f) / 14f));
                    }
                }
            }

            for (float s = -4f; s <= length + 4f; s += 6f)
            {
                for (float d = -6f; d < (dam.kind == "arch" ? 26f : dam.toe * 0.8f); d += 8f)
                {
                    build.WaterNear.Stamp(build.Local(dam.Point(s, d)), 24f, 8f);
                }
            }
        }

        static void LowestAlong(Dam dam, WorldRegion world, float length, float[] floor)
        {
            for (int i = 0; i < floor.Length; i++)
            {
                floor[i] = float.MaxValue;
                for (int k = 0; k < 3; k++)
                {
                    Vector2 p = dam.Point(Mathf.Min(length, i * 4f), dam.toe + k * 12f);
                    floor[i] = Mathf.Min(floor[i], world.Smooth(p.x, p.y));
                }
            }
        }
    }
}
