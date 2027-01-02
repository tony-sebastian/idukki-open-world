using System;
using System.Collections.Generic;
using System.Numerics;

namespace OpenWorld.Rules.World
{
    /// <summary>The lowest height of the land in each small piece of a square: what lies under it, nobody sees through it.</summary>
    public sealed class LowestLand
    {
        readonly float[] _lowest;
        readonly int _across;
        readonly float _side;

        /// <param name="lowest">Row after row from the square's corner, heights in the world.</param>
        /// <param name="square">Metres along a side of the square.</param>
        public LowestLand(float[] lowest, float east, float north, float square)
        {
            _lowest = lowest;
            _across = (int)Math.Round(Math.Sqrt(lowest.Length));
            _side = square / _across;
            East = east;
            North = north;
        }

        public float East { get; }

        public float North { get; }

        /// <summary>The lowest land about a place; false where it lies in another square.</summary>
        public bool TryAt(float east, float north, out float height)
        {
            int column = (int)MathF.Floor((east - East) / _side);
            int row = (int)MathF.Floor((north - North) / _side);
            bool here = column >= 0 && row >= 0 && column < _across && row < _across;
            height = here ? _lowest[row * _across + column] : float.MinValue;
            return here;
        }
    }

    /// <summary>
    /// What stands behind a hill. Asked with care: the eye is taken higher than it is, and the land as low as it is anywhere near; where no land is known,
    /// nothing hides.
    /// </summary>
    public sealed class BehindLand
    {
        /// <summary>So much higher than he is, his eye is taken, in metres: he goes on while it is being asked.</summary>
        public const float EyeHigher = 4f;

        const float Step = 24f;
        const float Begins = 40f; // what stands nearer hides nothing: it is too fine for the sheet
        const int Points = 3; // along each side of the top

        readonly List<LowestLand> _squares = new List<LowestLand>();
        int _last;

        public void Add(LowestLand square) => _squares.Add(square);

        public void Remove(LowestLand square) => _squares.Remove(square);

        /// <summary>Whether all of a box is hidden: its whole top, and so all below.</summary>
        public bool Hides(Vector3 eye, Vector3 least, Vector3 most)
        {
            eye.Y += EyeHigher;
            for (int i = 0; i < Points * Points; i++)
            {
                float x = least.X + (most.X - least.X) * (i % Points) / (Points - 1);
                float z = least.Z + (most.Z - least.Z) * (i / Points) / (Points - 1);
                if (!Hides(eye, new Vector3(x, most.Y, z)))
                {
                    return false;
                }
            }

            return true;
        }

        bool Hides(Vector3 eye, Vector3 point)
        {
            Vector3 way = point - eye;
            float far = MathF.Sqrt(way.X * way.X + way.Z * way.Z);
            for (float at = Begins; at < far; at += Step)
            {
                // The sight line is taken at its highest within the step.
                float higher = Math.Max(way.Y * (at - Step) / far, way.Y * (at + Step) / far);
                if (LowestAt(eye.X + way.X * at / far, eye.Z + way.Z * at / far) > eye.Y + higher)
                {
                    return true;
                }
            }

            return false;
        }

        // Nearly always the square that was asked last.
        float LowestAt(float east, float north)
        {
            for (int i = 0; i < _squares.Count; i++)
            {
                int square = (_last + i) % _squares.Count;
                if (_squares[square].TryAt(east, north, out float height))
                {
                    _last = square;
                    return height;
                }
            }

            return float.MinValue;
        }
    }
}
