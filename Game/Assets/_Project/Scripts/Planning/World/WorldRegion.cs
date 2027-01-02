using System;
using System.IO;
using UnityEngine;

namespace Idukki.Planning
{
    /// <summary>
    /// The data of the whole playable world, written by Tools/geo/make_small_world.py: heights and land cover on a ten-metre grid that reaches a margin
    /// past the edge, and every road, waterway, building and place in metres from the south-west corner. The world is cut into square tiles.
    /// </summary>
    [Serializable]
    public sealed class WorldRegion
    {
        public string region;
        public double south;
        public double west;
        public float tile;
        public float margin;
        public float spacing;
        public float around;
        public float minHeight;
        public float maxHeight;
        public int tilesX;
        public int tilesZ;
        public int nx;
        public int nz;
        public int coverNx;
        public int coverNz;
        public int farRes;

        /// <summary>The village where the game begins.</summary>
        public string start;

        /// <summary>The end of the world, once round it (x, z, x, z ...); the off-road track from the road to its end; the waterfall: lip x, z, height, pool x,
        /// z, height.</summary>
        public float[] edge;
        public float[] track;
        public float[] fall;

        /// <summary>Fields that are planted: a cardamom estate, a pepper garden.</summary>
        public Field[] fields;
        public Way[] roads;
        public Way[] waterways;
        public Building[] buildings;
        public Place[] places;
        public Dam[] dams;
        public int[] squares;

        [NonSerialized]
        public float[] Heights;

        [NonSerialized]
        public Lakes Lakes;

        [NonSerialized]
        byte[] _cover;

        [NonSerialized]
        string _dir;

        /// <summary>Whether a square belongs to the playable world; the others are only seen as far hills.</summary>
        public bool Has(int tx, int tz) => squares == null || squares.Length == 0 || Array.IndexOf(squares, tz * tilesX + tx) >= 0;

        /// <summary>On the dry side of a dam, close under it.</summary>
        public bool BelowADam(double x, double z)
        {
            if (dams != null)
            {
                foreach (Dam d in dams)
                {
                    Vector2 a = d.P(0);
                    if (Math.Abs(a.x - x) < 900 && Math.Abs(a.y - z) < 900 && d.Below(new Vector2((float)x, (float)z)))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>The points of a list of numbers.</summary>
        public static Vector2[] Points(float[] flat)
        {
            var p = new Vector2[(flat?.Length ?? 0) / 2];
            for (int i = 0; i < p.Length; i++)
            {
                p[i] = new Vector2(flat[i * 2], flat[i * 2 + 1]);
            }

            return p;
        }

        public bool HasFall => fall != null && fall.Length == 6;

        public float SizeX => tile * tilesX;
        public float SizeZ => tile * tilesZ;

        public static WorldRegion Load(string region)
        {
            string dir = Path.Combine(WorldData.RepoRoot, "WorldData", region);
            var w = JsonUtility.FromJson<WorldRegion>(File.ReadAllText(Path.Combine(dir, "world.json")));
            w._dir = dir;
            w.Lay(w.Read("heights_r16.raw", w.nx * w.nz), File.ReadAllBytes(Path.Combine(dir, "landcover_u8.raw")));
            return w;
        }

        /// <summary>Gives the world its ground: a height for each point of its grid, and what covers the land, row by row from the south-west.</summary>
        public void Lay(float[] heights, byte[] cover)
        {
            Heights = heights;
            _cover = cover;
            Lakes = new Lakes(this, cover);
        }

        /// <summary>Names a traveller would use: towns down to junctions and places worth seeing, but no businesses (their names are theirs) and none of the
        /// housing colonies the map names by caste.</summary>
        public static bool IsPlaceName(Place p)
        {
            string n = p.name.ToLowerInvariant();
            if (n.Contains("colony") || n.Contains("harijan") || n.Contains("caste"))
            {
                return false;
            }

            return p.kind is "town" or "village" or "hamlet" or "suburb" or "locality" or "neighbourhood"
                || (p.kind == "attraction" && !n.Contains("resort"))
                || (
                    p.kind == "poi" && (n.EndsWith(" junction", StringComparison.Ordinal) || n.EndsWith("kavala", StringComparison.Ordinal))
                );
        }

        float[] Read(string file, int count)
        {
            byte[] raw = File.ReadAllBytes(Path.Combine(_dir, file));
            if (raw.Length != count * 2)
            {
                throw new InvalidDataException($"{file}: {raw.Length} bytes, expected {count * 2}");
            }

            var h = new float[count];
            float range = maxHeight - minHeight;
            for (int i = 0; i < count; i++)
            {
                h[i] = (raw[i * 2] | (raw[i * 2 + 1] << 8)) / 65535f * range;
            }

            return h;
        }

        /// <summary>The coarse sheet that reaches <see cref="around"/> metres past the world: heights and land cover, [z, x].</summary>
        public (float[,] heights, byte[,] cover) ReadFar()
        {
            float[] h = Read("far_r16.raw", farRes * farRes);
            byte[] c = File.ReadAllBytes(Path.Combine(_dir, "far_u8.raw"));
            var heights = new float[farRes, farRes];
            var cover = new byte[farRes, farRes];
            for (int z = 0; z < farRes; z++)
            {
                for (int x = 0; x < farRes; x++)
                {
                    heights[z, x] = h[z * farRes + x];
                    cover[z, x] = c[z * farRes + x];
                }
            }

            return (heights, cover);
        }

        // Heights between the grid's points: a smooth curve through four in each direction (Catmull-Rom), so a hillside has no facets.
        static float Curve(float a, float b, float c, float d, float t) =>
            b + 0.5f * t * (c - a + t * (2f * a - 5f * b + 4f * c - d + t * (3f * (b - c) + d - a)));

        public float Smooth(double x, double z)
        {
            double fx = Math.Clamp((x + margin) / spacing, 1.0, nx - 3.0);
            double fz = Math.Clamp((z + margin) / spacing, 1.0, nz - 3.0);
            int ix = (int)fx;
            int iz = (int)fz;
            float tx = (float)(fx - ix);
            float tz = (float)(fz - iz);
            float Row(int r)
            {
                int o = r * nx + ix;
                return Curve(Heights[o - 1], Heights[o], Heights[o + 1], Heights[o + 2], tx);
            }
            return Curve(Row(iz - 1), Row(iz), Row(iz + 1), Row(iz + 2), tz);
        }

        public float SlopeDegrees(double x, double z)
        {
            const float d = 6f;
            float dx = (Smooth(x + d, z) - Smooth(x - d, z)) / (2f * d);
            float dz = (Smooth(x, z + d) - Smooth(x, z - d)) / (2f * d);
            return Mathf.Atan(Mathf.Sqrt(dx * dx + dz * dz)) * Mathf.Rad2Deg;
        }

        /// <summary>The ground before anything is built on it: the satellite's thirty-metre heights with the fine relief real hillsides have, stronger on steep
        /// ground. The same everywhere it is asked for, so tiles agree.</summary>
        public float Ground(double x, double z)
        {
            float wx = (float)(x % 65536.0) + 700f;
            float wz = (float)(z % 65536.0) + 700f;
            float relief =
                (Noise.At(wx / 90f + 13.1f, wz / 90f + 7.7f) - 0.5f) * 2f
                + (Noise.At(wx / 37f + 3.3f, wz / 37f + 51.2f) - 0.5f)
                + (Noise.At(wx / 15f + 81.4f, wz / 15f + 2.9f) - 0.5f) * 0.5f
                + (Noise.At(wx / 6f + 9.5f, wz / 6f + 33.8f) - 0.5f) * 0.22f;
            return Smooth(x, z) + relief * Mathf.Lerp(0.22f, 2.0f, Mathf.InverseLerp(8f, 40f, SlopeDegrees(x, z)));
        }

        public byte Cover(double x, double z) =>
            _cover[
                Math.Clamp((int)((z + margin) / 10.0), 0, coverNz - 1) * coverNx + Math.Clamp((int)((x + margin) / 10.0), 0, coverNx - 1)
            ];
    }
}
