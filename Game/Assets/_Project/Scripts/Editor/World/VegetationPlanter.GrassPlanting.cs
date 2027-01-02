using Idukki.Planning;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class VegetationPlanter
    {
        sealed class GrassPlanting
        {
            // grass grows in patches; a lone tuft on bare ground looks planted
            const float Sheer = 68f; // degrees: on steeper ground nothing holds
            const float Thinnest = 0.20f;
            const int Cells = 1024;
            readonly WorldBuild _build;

            public GrassPlanting(WorldBuild build)
            {
                _build = build;
            }

            public void Run()
            {
                Plant();
            }

            void Plant()
            {
                const int Seed = 977;
                TerrainData terrain = _build.Terrain;
                DescribeGrass(terrain, Cells);
                HeightField ground = _build.Ground;
                var random = new System.Random(Seed);
                var grown = new int[GrassKinds.Length][,];
                for (int k = 0; k < grown.Length; k++)
                {
                    grown[k] = new int[Cells, Cells];
                }

                for (int z = 0; z < Cells; z++)
                {
                    for (int x = 0; x < Cells; x++)
                    {
                        GrowAt(x, z, ground, random, grown);
                    }
                }

                for (int k = 0; k < grown.Length; k++)
                {
                    terrain.SetDetailLayer(0, 0, k, grown[k]);
                }

                EditorUtility.SetDirty(terrain);
            }

            void GrowAt(int x, int z, HeightField ground, System.Random random, int[][,] grown)
            {
                float wx = _build.Core.x + (x + 0.5f) * _build.Core.width / Cells;
                float wz = _build.Core.y + (z + 0.5f) * _build.Core.height / Cells;
                float nx = wx + _build.Shift.x + 700f;
                float nz = wz + _build.Shift.y + 700f;
                int hx = Mathf.Min(ground.Res - 1, (int)(wx / ground.Cx + 0.5f));
                int hz = Mathf.Min(ground.Res - 1, (int)(wz / ground.Cz + 0.5f));
                if (
                    _build.Road.Covers(hz, hx, 0.9f)
                    || _build.Pad.Covers(hz, hx, 1.2f)
                    || _build.Water.Covers(hz, hx, 3.6f)
                    || _build.Plan.Region.Lakes.Inside(wx + _build.Shift.x, wz + _build.Shift.y) > 0
                )
                {
                    return;
                }

                float slope = ground.SlopeDegrees(hx, hz);
                if (slope > Sheer)
                {
                    return;
                }

                float verge = VergeAt(hx, hz);
                float open = WorldBuild.Openness(_build.CoverAt(new Vector2(wx, wz)));
                float patches = Mathf.SmoothStep(0.48f, 0.68f, TerrainBuilder.Noise(nx, nz, 31f, 5f)) * 0.8f;
                float thickness = ThicknessAt(nx, nz, verge, open, patches) * Mathf.InverseLerp(Sheer, 46f, slope);
                float chance = (float)random.NextDouble();
                float other = (float)random.NextDouble();

                // Ferns want shade and damp: under trees, more on banks and near the water.
                float fern = FernsAt(wx, wz, nx, nz, slope, open);
                if (other < fern)
                {
                    Grow(3, 1.5f + Mathf.InverseLerp(38f, 52f, slope), grown, z, x, chance);
                }

                if (thickness < Thinnest)
                {
                    return; // Tall, thick grass in stands: on open slopes, back from the road on its verges, and along the water.
                }

                float bank = Mathf.InverseLerp(20f, 6f, _build.WaterNear.Distance(new Vector2(wx, wz)));
                float tall =
                    Mathf.SmoothStep(0.50f, 0.64f, TerrainBuilder.Noise(nx, nz, 23f, 29f))
                    * Mathf.Max(open, Mathf.Max(verge * 0.75f, bank * 0.9f));
                TallAndShort(x, z, grown, nx, nz, thickness, chance, bank, tall);
            }

            static void TallAndShort(
                int x,
                int z,
                int[][,] grown,
                float nx,
                float nz,
                float thickness,
                float chance,
                float bank,
                float tall
            )
            {
                if (tall > 0.25f)
                {
                    Grow(2, Mathf.Max(thickness, bank * 0.8f) * tall * 7f, grown, z, x, chance);
                }

                if (TerrainBuilder.Noise(nx, nz, 12f, 47f) > 0.52f)
                {
                    Grow(1, thickness * 8.5f * (1f - 0.7f * tall), grown, z, x, chance);
                }
                else
                {
                    Grow(0, thickness * 10f * (1f - 0.7f * tall), grown, z, x, chance);
                }
            }

            static void Grow(int kind, float clumps, int[][,] grown, int z, int x, float chance)
            {
                int whole = (int)clumps;
                grown[kind][z, x] = Mathf.Min(14, whole + (chance < clumps - whole ? 1 : 0));
            }

            static float ThicknessAt(float nx, float nz, float verge, float open, float patches)
            {
                return Mathf.Clamp01(Mathf.Max(open * 0.85f, verge * 0.9f) + patches)
                    * Mathf.Lerp(0.55f, 1f, TerrainBuilder.Noise(nx, nz, 3.1f, 88f));
            }

            float FernsAt(float wx, float wz, float nx, float nz, float slope, float open)
            {
                float damp = Mathf.Max(
                    Mathf.InverseLerp(26f, 5f, _build.WaterNear.Distance(new Vector2(wx, wz))),
                    Mathf.InverseLerp(20f, 52f, slope) * 1.4f // in the rain hills a cut bank is green within a year, ferns first
                );
                float fern = (1f - open) * Mathf.SmoothStep(0.50f, 0.72f, TerrainBuilder.Noise(nx, nz, 17f, 61f)) * 0.5f + damp * 0.35f;
                return fern;
            }

            float VergeAt(int hx, int hz)
            {
                float verge = 0f;
                if (_build.Road.Reaches(hz, hx))
                {
                    float flat = _build.Road.Flat[hz, hx];
                    verge = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(flat + 2f, flat + 10f, _build.Road.Distance[hz, hx]));
                }

                return verge;
            }
        }
    }
}
