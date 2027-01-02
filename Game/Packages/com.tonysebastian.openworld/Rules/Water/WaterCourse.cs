using System;
using System.Collections.Generic;
using System.Numerics;

namespace OpenWorld.Rules.Water
{
    /// <summary>
    /// A river, a stream or a lake as a line of points along its middle, one every two metres or so: where the water is, how high its
    /// surface lies and how fast it runs. Asked many times in every picture, so a question throws nothing away.
    /// </summary>
    public sealed class WaterCourse
    {
        const float Cell = 16f;
        const int CellsRound = 2; // the widest water is found from its middle, two cells off
        const float Joined = 5f; // points further apart than this are not of one water
        const float SlowerAtTheBank = 0.75f;
        const float Fastest = 3.2f;
        const float Roughness = 0.05f;

        readonly Vector4[] _points;
        readonly Dictionary<(int, int), List<int>> _grid = new Dictionary<(int, int), List<int>>();

        /// <param name="points">x, height of the surface, z, half the width of the water.</param>
        public WaterCourse(Vector4[] points)
        {
            _points = points;
            for (int i = 0; i < points.Length; i++)
            {
                (int, int) key = (Column(points[i].X), Column(points[i].Z));
                if (!_grid.TryGetValue(key, out List<int> here))
                {
                    _grid[key] = here = new List<int>();
                }

                here.Add(i);
            }
        }

        /// <summary>
        /// How fast a stream runs, from how steeply it falls and how wide it is (Manning's rule for a stony bed): a wide river on a slope of 1 in
        /// 500 runs at about 1.3 m/s, a brook on 1 in 10 at about 3. Still water does not run at all.
        /// </summary>
        public static float Speed(float fall, float halfWidth)
        {
            if (fall < 1e-4f)
            {
                return 0f;
            }

            float deep = Maths.Lerp(0.35f, 1.6f, Maths.InverseLerp(1f, 12f, halfWidth));
            return MathF.Min(Fastest, MathF.Pow(deep, 0.667f) / Roughness * MathF.Sqrt(fall));
        }

        /// <summary>The water at a place on the map; none where it is dry. The bed may still be above it: compare with the ground.</summary>
        public WaterHere? At(float x, float z)
        {
            int nearest = Nearest(x, z, out float away);
            if (nearest < 0)
            {
                return null;
            }

            float height = _points[nearest].Y;
            float fall = 0f;
            Vector2 run = Vector2.Zero;
            var at = new Vector2(x, z);
            Join(nearest, nearest - 1, at, ref height, ref fall, ref run);
            Join(nearest, nearest + 1, at, ref height, ref fall, ref run);
            float half = _points[nearest].W;
            if (run.LengthSquared() <= 0.01f)
            {
                return new WaterHere(height, run, half);
            }

            float speed = Speed(FallAround(nearest, 4, 4f, 22f) ?? fall, half) * (1f - SlowerAtTheBank * away / half);
            return new WaterHere(height, Vector2.Normalize(run) * speed, half);
        }

        /// <summary>Every point within so many metres, by its number.</summary>
        public void Around(float x, float z, float within, Action<int> found)
        {
            int cells = (int)MathF.Ceiling(within / Cell);
            for (int dx = -cells; dx <= cells; dx++)
            {
                for (int dz = -cells; dz <= cells; dz++)
                {
                    if (!_grid.TryGetValue((Column(x) + dx, Column(z) + dz), out List<int> near))
                    {
                        continue;
                    }

                    foreach (int i in near)
                    {
                        found(i);
                    }
                }
            }
        }

        /// <summary>How steeply it falls round one of its points, in metres per metre.</summary>
        public float Slope(int point) => FallAround(point, 2, 1f, 14f) ?? 0f;

        static int Column(float metres) => (int)MathF.Floor(metres / Cell);

        static Vector2 Flat(Vector4 point) => new Vector2(point.X, point.Z);

        // The nearest point whose water reaches so far.
        int Nearest(float x, float z, out float away)
        {
            float best = float.MaxValue;
            int nearest = -1;
            for (int dx = -CellsRound; dx <= CellsRound; dx++)
            {
                for (int dz = -CellsRound; dz <= CellsRound; dz++)
                {
                    if (!_grid.TryGetValue((Column(x) + dx, Column(z) + dz), out List<int> near))
                    {
                        continue;
                    }

                    foreach (int i in near)
                    {
                        Vector4 p = _points[i];
                        float square = (p.X - x) * (p.X - x) + (p.Z - z) * (p.Z - z);
                        if (square >= p.W * p.W || square >= best)
                        {
                            continue;
                        }

                        best = square;
                        nearest = i;
                    }
                }
            }

            away = MathF.Sqrt(best);
            return nearest;
        }

        // Between two points the surface is the line that joins them, and the water runs along it, in the order of the points.
        void Join(int nearest, int next, Vector2 at, ref float height, ref float fall, ref Vector2 run)
        {
            if (next < 0 || next >= _points.Length)
            {
                return;
            }

            Vector4 a = _points[nearest];
            Vector4 b = _points[next];
            Vector2 between = Flat(b) - Flat(a);
            float length = between.Length();
            if (length < 0.05f || length > Joined)
            {
                return;
            }

            float share = Vector2.Dot(at - Flat(a), between) / (length * length);
            if (share > 0f)
            {
                height = Maths.Lerp(a.Y, b.Y, share);
            }

            run += (next > nearest ? between : -between) / length;
            fall = MathF.Max(fall, MathF.Abs(b.Y - a.Y) / length);
        }

        // Over a few points to either side; nothing where the line is broken there.
        float? FallAround(int point, int reach, float shortest, float longest)
        {
            Vector4 a = _points[Math.Max(0, point - reach)];
            Vector4 b = _points[Math.Min(_points.Length - 1, point + reach)];
            float far = Vector2.Distance(Flat(a), Flat(b));
            if (far <= shortest || far >= longest)
            {
                return null;
            }

            return MathF.Abs(a.Y - b.Y) / far;
        }
    }

    /// <summary>The water at one place.</summary>
    public readonly struct WaterHere
    {
        public readonly float Surface;

        /// <summary>Which way it runs and how fast, in metres a second: x and z.</summary>
        public readonly Vector2 Flow;
        public readonly float HalfWidth;

        public WaterHere(float surface, Vector2 flow, float halfWidth)
        {
            Surface = surface;
            Flow = flow;
            HalfWidth = halfWidth;
        }
    }
}
