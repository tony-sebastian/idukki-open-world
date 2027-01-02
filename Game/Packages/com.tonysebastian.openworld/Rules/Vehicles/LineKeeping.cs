using System;
using System.Collections.Generic;

namespace OpenWorld.Rules.Vehicles
{
    /// <summary>
    /// How well a driver keeps to the line he means to drive. He remembers the last points he has passed: in the middle of a turning
    /// the piece still to come already points down the new road, and he is not off his line for that.
    /// </summary>
    public sealed class LineKeeping
    {
        const int Remembered = 10;

        readonly List<(float X, float Z)> _line = new List<(float X, float Z)>();

        /// <summary>He has passed these points of his line.</summary>
        public void Pass(IEnumerable<(float X, float Z)> points)
        {
            _line.AddRange(points);
            if (_line.Count > Remembered)
            {
                _line.RemoveRange(0, _line.Count - Remembered);
            }
        }

        /// <summary>He starts somewhere else.</summary>
        public void Forget() => _line.Clear();

        /// <summary>How far he is, seen from above, from the nearest piece of the line behind him and ahead.</summary>
        public float Off(IEnumerable<(float X, float Z)> ahead, float x, float z)
        {
            var all = new List<(float X, float Z)>(_line);
            all.AddRange(ahead);
            if (all.Count < 2)
            {
                return 0f;
            }

            float least = float.MaxValue;
            for (int i = 0; i + 1 < all.Count; i++)
            {
                least = MathF.Min(least, Away(all[i], all[i + 1], x, z));
            }

            return least;
        }

        static float Away((float X, float Z) from, (float X, float Z) to, float x, float z)
        {
            float alongX = to.X - from.X;
            float alongZ = to.Z - from.Z;
            float length = alongX * alongX + alongZ * alongZ;
            float share = length < 1e-6f ? 0f : ((x - from.X) * alongX + (z - from.Z) * alongZ) / length;
            share = Maths.Clamp(share, 0f, 1f);
            float awayX = x - from.X - alongX * share;
            float awayZ = z - from.Z - alongZ * share;
            return MathF.Sqrt(awayX * awayX + awayZ * awayZ);
        }
    }
}
