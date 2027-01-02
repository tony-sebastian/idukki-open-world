using System;
using System.Numerics;

namespace OpenWorld.Rules.Water
{
    /// <summary>
    /// A vehicle's tub in the water. It is lifted by the water it pushes aside (Archimedes), in eight parts each for itself, so that it tips and settles as
    /// it should; it is slowed by the square of its speed against the water; and it fills through its doors and floor.
    /// </summary>
    public sealed class Hull
    {
        /// <summary>The tub is worked out in so many parts: two layers of four corners.</summary>
        public const int Parts = 8;

        const float Density = 1000f;

        /// <summary>Steel, tyres and tank push aside this many cubic metres even when it is full of water.</summary>
        const float Solid = 0.24f;
        const float RunsOutIn = 5f;
        const float CornerAt = 0.34f;

        /// <summary>So much of the tub may be under as it drives through a ford. Deeper, the water comes in over floor and sills in one rush: these are open
        /// vehicles, and one that drifted on a river for a minute was nothing like it (the owner, 2027-01-02).</summary>
        const float WadesTo = 0.18f;

        readonly Vector3 _size;
        readonly Vector3 _middle;
        readonly float _fillsIn;

        /// <param name="size">The tub that holds air: width, height, length.</param>
        /// <param name="middle">Its middle, from the vehicle's own.</param>
        /// <param name="fillsIn">Seconds to fill, wholly under.</param>
        public Hull(Vector3 size, Vector3 middle, float fillsIn)
        {
            _size = size;
            _middle = middle;
            _fillsIn = fillsIn;
        }

        /// <summary>How full of water it is, 0 to 1.</summary>
        public float Flooded { get; private set; }

        /// <summary>The lowest point under its middle.</summary>
        public Vector3 Keel => _middle - Vector3.UnitY * _size.Y * 0.5f;

        float Layer => _size.Y * 0.5f;

        /// <summary>The middle of one of its parts, from the vehicle's own.</summary>
        public Vector3 Part(int part)
        {
            float x = part % 2 == 0 ? -1f : 1f;
            float z = part % 4 < 2 ? -1f : 1f;
            float up = part < 4 ? -0.5f : 0.5f;
            return _middle + new Vector3(x * _size.X * CornerAt, up * Layer, z * _size.Z * CornerAt);
        }

        /// <summary>How much of a part is under, 0 to 1, for the height of the water over its middle.</summary>
        public float Under(float waterOverIt) => Maths.Clamp(waterOverIt / Layer + 0.5f, 0f, 1f);

        /// <summary>The force up at a part, in newtons.</summary>
        public float Lift(float under, float gravity)
        {
            float air = _size.X * _size.Y * _size.Z * (1f - Flooded) + Solid;
            return Density * gravity * air / Parts * under;
        }

        /// <summary>
        /// The force that holds a part back, as the vehicle itself sees it. Broadside on it is far more than nose on; and never more than would stop this part
        /// against the water within a step or two.
        /// </summary>
        /// <param name="speed">The part's speed against the water, sideways, up and ahead.</param>
        public Vector3 Drag(Vector3 speed, float under, float mass, float dt)
        {
            var area = new Vector3(_size.Y * _size.Z * 1.1f, _size.X * _size.Z * 1.2f, _size.X * _size.Y * 0.75f);
            Vector3 drag = (speed * Vector3.Abs(speed) * area * (0.5f * Density) + speed * (mass * 0.35f)) * (under / Parts);
            float most = mass / Parts * speed.Length() / dt * 0.22f;
            float much = drag.Length();
            return -(much > most ? drag * (most / much) : drag);
        }

        /// <param name="submerged">The share of it that is under water; as good as none and it runs dry.</param>
        public void Fill(float submerged, float dt)
        {
            if (submerged < 0.05f)
            {
                Flooded = MathF.Max(0f, Flooded - dt / RunsOutIn);
            }

            if (submerged > 0f)
            {
                Flooded = MathF.Min(1f, Flooded + dt / _fillsIn * Maths.Clamp((submerged - WadesTo) * 6f, 0f, 1f));
            }
        }
    }
}
