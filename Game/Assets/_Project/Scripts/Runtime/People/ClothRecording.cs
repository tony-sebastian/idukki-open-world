using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using Idukki.Rules.Dress;
using Unity.Collections;
using UnityEngine;

namespace Idukki.People
{
    /// <summary>
    /// A movement of a body and the cloth on it, recorded together so that the fingers stay on the edge they hold: MunduMoves.bytes, written by
    /// record.py from the cloth simulation. It holds the mundu folded up and let down, each over his skin and over his shirt.
    /// </summary>
    public sealed class ClothRecording
    {
        const int Version = 3;
        const float Reach = 1.6f; // metres that the largest number in the file stands for
        const float Unit = 1f / short.MaxValue;

        /// <summary>One corner of the cloth as the graphics card takes it.</summary>
        public struct Corner
        {
            public Vector3 Place;
            public Vector3 Normal;
            public Vector4 Tangent;
        }

        /// <summary>One movement: its pictures one after another.</summary>
        sealed class Movement
        {
            public int Pictures { get; set; }
            public short[] Turns { get; set; }
            public short[] Places { get; set; }
        }

        readonly Movement[] _movements = new Movement[4];
        readonly Vector3[] _place;

        /// <summary>Points round him, and from the waist to the hem.</summary>
        public int Columns { get; }

        public int Rows { get; }

        /// <summary>The bones that move, each after the one it hangs on.</summary>
        public string[] Bones { get; }

        public ClothRecording(byte[] file)
        {
            using var reader = new BinaryReader(new MemoryStream(file));
            if (Encoding.ASCII.GetString(reader.ReadBytes(4)) != "MUND" || reader.ReadInt32() != Version)
            {
                throw new InvalidDataException("This is not a recording of a mundu, or an old one.");
            }

            Columns = reader.ReadInt32();
            Rows = reader.ReadInt32();
            Bones = new string[reader.ReadInt32()];
            reader.ReadSingle(); // pictures a second as recorded; how long it takes in the game is the rule's (Rules/Dress/Folding)
            for (int i = 0; i < Bones.Length; i++)
            {
                Bones[i] = Encoding.ASCII.GetString(reader.ReadBytes(reader.ReadByte()));
            }

            for (int i = 0; i < _movements.Length; i++)
            {
                _movements[i] = Read(reader);
            }

            _place = new Vector3[Columns * Rows];
        }

        Movement Read(BinaryReader reader)
        {
            int pictures = reader.ReadInt32();
            var raw = new byte[reader.ReadInt32()];
            byte[] packed = reader.ReadBytes(reader.ReadInt32());
            using (var unpack = new DeflateStream(new MemoryStream(packed), CompressionMode.Decompress))
            {
                int have = 0;
                while (have < raw.Length)
                {
                    int got = unpack.Read(raw, have, raw.Length - have);
                    if (got == 0)
                    {
                        throw new InvalidDataException("The recording ends too early.");
                    }

                    have += got;
                }
            }

            var movement = new Movement
            {
                Pictures = pictures,
                Turns = new short[pictures * Bones.Length * 4],
                Places = new short[pictures * Columns * Rows * 3],
            };
            Buffer.BlockCopy(raw, 0, movement.Turns, 0, movement.Turns.Length * 2);
            Undo(raw, movement.Turns.Length * 2, movement.Places);
            return movement;
        }

        // Every number was written as its difference from the picture before, the first picture's from the point before; low bytes first, then high.
        void Undo(byte[] raw, int from, short[] places)
        {
            int numbers = places.Length;
            int picture = Columns * Rows * 3;
            for (int i = 0; i < numbers; i++)
            {
                int before =
                    i >= picture ? places[i - picture]
                    : i >= 3 ? places[i - 3]
                    : 0;
                places[i] = (short)(before + (short)(raw[from + i] | (raw[from + numbers + i] << 8)));
            }
        }

        Movement Which(bool up, bool shirt)
        {
            return _movements[(shirt ? 2 : 0) + (up ? 0 : 1)];
        }

        static int Picture(Movement movement, float part, out float share)
        {
            float at = Mathf.Clamp01(part) * (movement.Pictures - 1);
            int first = Mathf.Min((int)at, movement.Pictures - 2);
            share = at - first;
            return first;
        }

        /// <summary>How each bone is turned against the rest pose, in the figure's own space.</summary>
        public void Turns(bool up, bool shirt, float part, Quaternion[] into)
        {
            Movement movement = Which(up, shirt);
            int picture = Picture(movement, part, out float share);
            for (int i = 0; i < Bones.Length; i++)
            {
                Quaternion a = Turn(movement, picture, i);
                Quaternion b = Turn(movement, picture + 1, i);
                into[i] = Quaternion.Slerp(a, b, share);
            }
        }

        Quaternion Turn(Movement movement, int picture, int bone)
        {
            int i = (picture * Bones.Length + bone) * 4;
            short[] t = movement.Turns;
            return new Quaternion(t[i] * Unit, t[i + 1] * Unit, t[i + 2] * Unit, t[i + 3] * Unit).normalized;
        }

        /// <summary>The cloth at one moment: its outer side, and after that all points again as its inner side, so that light falls on both. <paramref
        /// name="girth"/>: how much broader than the recorded man this one is. <paramref name="covered"/>: his shirt hangs over it.</summary>
        public void Cloth(bool up, bool shirt, float part, float girth, NativeArray<Corner> into, bool covered = false)
        {
            Movement movement = Which(up, shirt);
            int picture = Picture(movement, part, out float share);
            int now = picture * Columns * Rows * 3;
            int next = now + Columns * Rows * 3;
            short[] p = movement.Places;
            float before = (1f - share) * Reach * Unit;
            float after = share * Reach * Unit;
            for (int i = 0; i < _place.Length; i++, now += 3, next += 3)
            {
                float x = (p[now] * before + p[next] * after) * girth;
                float y = p[now + 1] * before + p[next + 1] * after;
                float z = (p[now + 2] * before + p[next + 2] * after) * girth;
                if (covered)
                {
                    float from = Mathf.Sqrt(x * x + z * z);
                    float closer = 1f - UnderTheShirt.In(y, from / girth) / Mathf.Max(from, 0.01f);
                    x *= closer;
                    z *= closer;
                }

                _place[i] = new Vector3(x, y, z);
            }

            Vector3 normal = Vector3.back;
            for (int c = 0; c < Columns; c++)
            {
                int left = Mathf.Max(c - 1, 0) * Rows;
                int right = Mathf.Min(c + 1, Columns - 1) * Rows;
                for (int r = 0; r < Rows; r++)
                {
                    int i = c * Rows + r;
                    Vector3 across = _place[right + r] - _place[left + r];
                    Vector3 along = _place[c * Rows + Mathf.Max(r - 1, 0)] - _place[c * Rows + Mathf.Min(r + 1, Rows - 1)];
                    // Rolled up in the tuck a piece can be without any width: it faces the way its neighbour does, and nobody sees it.
                    Vector3 faces = Vector3.Cross(across, along).normalized;
                    if (faces != Vector3.zero)
                    {
                        normal = faces;
                    }

                    Vector3 tangent = across.normalized;
                    into[i] = new Corner
                    {
                        Place = _place[i],
                        Normal = normal,
                        Tangent = new Vector4(tangent.x, tangent.y, tangent.z, 1f),
                    };
                    into[_place.Length + i] = new Corner
                    {
                        Place = _place[i],
                        Normal = -normal,
                        Tangent = new Vector4(tangent.x, tangent.y, tangent.z, -1f),
                    };
                }
            }
        }
    }
}
