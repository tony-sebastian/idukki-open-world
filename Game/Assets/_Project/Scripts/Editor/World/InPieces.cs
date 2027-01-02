using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    /// <summary>
    /// A long strip (road, shoulder, paint, river) is drawn in pieces: in one it is drawn from end to end of its square as soon as one bend of it is in sight
    /// (the owner, 2027-01-02: "road is a long object, always drawn"). It is made whole and then cut, so that light and picture run on over every cut; what one
    /// walks and drives on stays whole.
    /// </summary>
    public static class InPieces
    {
        /// <summary>No piece is longer than about this, in metres. Shorter ones leave out little more and each is a draw.</summary>
        public const float Longest = 130f;

        /// <summary>The pieces of a strip whose triangles lie row after row along it; itself alone if it is short. Its points stay in their order.</summary>
        /// <param name="row">How many triangles lie side by side across it: it is cut only between two rows.</param>
        public static List<Mesh> Of(Mesh whole, int row = 2)
        {
            var pieces = new List<Mesh>();
            if (whole.subMeshCount != 1 || Long(whole.bounds) <= Longest)
            {
                pieces.Add(whole);
                return pieces;
            }

            var source = new Source(whole);
            int[] all = whole.triangles;
            int from = 0;
            Bounds room = source.Room(all, 0, row * 3);
            for (int i = row * 3; i < all.Length; i += row * 3)
            {
                Bounds next = source.Room(all, i, row * 3);
                Bounds with = room;
                with.Encapsulate(next);
                if (Long(with) > Longest)
                {
                    pieces.Add(source.Cut(all, from, i));
                    from = i;
                    with = next;
                }

                room = with;
            }

            pieces.Add(source.Cut(all, from, all.Length));
            return pieces;
        }

        static float Long(Bounds room) => Mathf.Max(room.size.x, room.size.z);

        sealed class Source
        {
            readonly Vector3[] _normals;
            readonly Vector4[] _tangents;
            readonly Color[] _colours;
            readonly List<Vector4>[] _pictures = new List<Vector4>[4];
            readonly int[] _sizes = new int[4];

            public Source(Mesh whole)
            {
                Points = whole.vertices;
                _normals = whole.normals;
                _tangents = whole.tangents;
                _colours = whole.colors;
                for (int set = 0; set < _pictures.Length; set++)
                {
                    _sizes[set] = whole.GetVertexAttributeDimension(VertexAttribute.TexCoord0 + set);
                    whole.GetUVs(set, _pictures[set] = new List<Vector4>());
                }
            }

            public Vector3[] Points { get; }

            public Bounds Room(int[] all, int from, int count)
            {
                var room = new Bounds(Points[all[from]], Vector3.zero);
                for (int i = from; i < Mathf.Min(from + count, all.Length); i++)
                {
                    room.Encapsulate(Points[all[i]]);
                }

                return room;
            }

            public Mesh Cut(int[] all, int from, int to)
            {
                var used = new List<int>(new SortedSet<int>(new System.ArraySegment<int>(all, from, to - from)));
                var numbers = new Dictionary<int, int>();
                for (int i = 0; i < used.Count; i++)
                {
                    numbers[used[i]] = i;
                }

                var triangles = new int[to - from];
                for (int i = from; i < to; i++)
                {
                    triangles[i - from] = numbers[all[i]];
                }

                var piece = new Mesh { indexFormat = used.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                piece.SetVertices(Only(Points, used));
                piece.SetNormals(Only(_normals, used));
                piece.SetTangents(Only(_tangents, used));
                piece.SetColors(Only(_colours, used));
                for (int set = 0; set < _pictures.Length; set++)
                {
                    SetPicture(piece, set, Only(_pictures[set], used));
                }

                piece.SetTriangles(triangles, 0);
                piece.RecalculateBounds();
                return piece;
            }

            void SetPicture(Mesh piece, int set, List<Vector4> at)
            {
                switch (_sizes[set])
                {
                    case 2:
                        piece.SetUVs(set, at.ConvertAll(v => (Vector2)v));
                        break;
                    case 3:
                        piece.SetUVs(set, at.ConvertAll(v => (Vector3)v));
                        break;
                    case 4:
                        piece.SetUVs(set, at);
                        break;
                }
            }

            static List<T> Only<T>(IList<T> of, List<int> used) => of.Count == 0 ? new List<T>() : used.ConvertAll(i => of[i]);
        }
    }
}
