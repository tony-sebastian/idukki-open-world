using System;
using System.Collections.Generic;

namespace OpenWorld.Rules.World
{
    /// <summary>
    /// The squares the world is cut into, and which of them are to be there: those near him come, the nearest first, and one that lies
    /// well behind goes; one thing at a time. A square goes only further off than it came, or it would come and go at one line.
    /// </summary>
    public sealed class Squares
    {
        const float GoesThisMuchFurther = 260f;

        // Metres to a square's edge at which it comes, by graphics level, lowest first.
        static readonly float[] Reach = { 380f, 520f, 700f, 900f, 1100f };

        readonly float _cornerX;
        readonly float _cornerZ;
        readonly float _size;
        readonly int _across;
        readonly int _along;
        readonly bool[] _exists;
        readonly HashSet<int> _here = new HashSet<int>();

        public Squares(float cornerX, float cornerZ, float size, int across, int along, bool[] exists)
        {
            _cornerX = cornerX;
            _cornerZ = cornerZ;
            _size = size;
            _across = across;
            _along = along;
            _exists = (bool[])exists.Clone();
        }

        /// <summary>How far off a square is wanted on a graphics level (0 lowest).</summary>
        public static float ReachOf(int graphicsLevel) => Reach[(int)Maths.Clamp(graphicsLevel, 0, Reach.Length - 1)];

        /// <summary>The number of a square by its column and row; -1 outside the world.</summary>
        public int Number(int x, int z)
        {
            bool inside = x >= 0 && z >= 0 && x < _across && z < _along;
            return inside ? z * _across + x : -1;
        }

        /// <summary>The number of the square a place lies in; -1 outside the world.</summary>
        public int At(float x, float z)
        {
            return Number((int)MathF.Floor((x - _cornerX) / _size), (int)MathF.Floor((z - _cornerZ) / _size));
        }

        public (int X, int Z) PlaceOf(int number) => (number % _across, number / _across);

        /// <summary>Whether a place lies in a square that was built.</summary>
        public bool Exists(float x, float z)
        {
            int number = At(x, z);
            return number >= 0 && _exists[number];
        }

        /// <summary>Whether the ground of a place is there, or there is none to come.</summary>
        public bool IsHere(float x, float z)
        {
            int number = At(x, z);
            return number < 0 || !_exists[number] || _here.Contains(number);
        }

        public void Came(int number) => _here.Add(number);

        public void Went(int number) => _here.Remove(number);

        /// <summary>It was to come, and there is no such square after all.</summary>
        public void IsMissing(int number) => _exists[number] = false;

        /// <summary>The nearest square within <paramref name="reach"/> that is not here yet, or -1.</summary>
        public int NextToCome(float x, float z, float reach)
        {
            int next = -1;
            float nearest = reach;
            for (int i = 0; i < _exists.Length; i++)
            {
                if (!_exists[i] || _here.Contains(i))
                {
                    continue;
                }

                float away = Away(i, x, z);
                if (away > nearest)
                {
                    continue;
                }

                nearest = away;
                next = i;
            }

            return next;
        }

        /// <summary>The furthest square that is here and lies well beyond <paramref name="reach"/>, or -1.</summary>
        public int NextToGo(float x, float z, float reach)
        {
            int gone = -1;
            float furthest = reach + GoesThisMuchFurther;
            foreach (int i in _here)
            {
                float away = Away(i, x, z);
                if (away <= furthest)
                {
                    continue;
                }

                furthest = away;
                gone = i;
            }

            return gone;
        }

        // From a place to the nearest edge of a square, 0 inside it.
        float Away(int number, float x, float z)
        {
            (int column, int row) = PlaceOf(number);
            float dx = Beyond(x, _cornerX + column * _size);
            float dz = Beyond(z, _cornerZ + row * _size);
            return MathF.Sqrt(dx * dx + dz * dz);
        }

        float Beyond(float value, float from) => MathF.Max(0f, MathF.Max(from - value, value - from - _size));
    }
}
